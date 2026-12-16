/// <summary>
/// The control for one argument of a command's form, chosen by its kind: a player picker (the picked player's avatar
/// beside the name; a pasted Steam id or profile link counts too), a duration with presets, a number with its range
/// as the placeholder, a toggle, a dropdown of the choices, or a text field. Its <see cref="Typed"/> is the text the
/// command line takes (a picked player's Steam id); <see cref="Keep"/> and <see cref="Restore"/> carry what was typed
/// while the admin looks at other commands.
/// </summary>
public sealed class SuperuserCommandField : Sandbox.UI.Panel
{
	const int MostLength = 256;
	const int MostSuggested = 8;

	SuperuserArgumentDescriptor _argument;
	SuperuserTextField _text;
	SuperuserUserPicker _picker;
	SuperuserAvatar _avatar;
	SuperuserSegmented _presets;
	SuperuserToggle _toggle;
	SuperuserDropdown _choice;
	string _pickedId = "";
	string _pickedName = "";
	string _seen = "";

	public SuperuserCommandField( SuperuserArgumentDescriptor argument )
	{
		_argument = argument;
		AddClass( "command-field" );
		var kind = argument.Kind;
		if ( kind == SuperuserArgumentKind.Player ) MakePicker();
		else if ( kind == SuperuserArgumentKind.Boolean ) MakeToggle();
		else if ( kind == SuperuserArgumentKind.Choice ) MakeChoice();
		else MakeText();
	}

	/// <summary>The argument it is for.</summary>
	public SuperuserArgumentDescriptor Argument => _argument;

	void MakePicker()
	{
		AddClass( "player" );
		_avatar = AddChild( new SuperuserAvatar() );
		_avatar.AddClass( "hidden" );
		_picker = AddChild( new SuperuserUserPicker( _argument.IsOptional ? SuperuserLocale.Text( "Optional" ) + ": " + SuperuserLocale.Text( "Name or Steam ID" ) : SuperuserLocale.Text( "Name or Steam ID" ) ) );
		System.Action<string> asked = Suggest;
		_picker.Asked = asked;
		System.Action<SuperuserUserSuggestion> picked = user => { PickPlayer( user.SteamId, user.Name ); };
		_picker.Picked = picked;
		System.Action<string> resolved = id => { PickPlayer( id, Named( id ) ); };
		_picker.Resolved = resolved;
	}

	void MakeToggle()
	{
		AddClass( "toggle" );
		_toggle = AddChild( new SuperuserToggle() );
	}

	void MakeChoice()
	{
		_choice = AddChild( new SuperuserDropdown() );
		_choice.Mono = true;
		if ( _argument.IsOptional ) _choice.Add( "", SuperuserLocale.Text( "Leave out" ) );
		var choices = _argument.Choices;
		for ( int i = 0; i < choices.Count && i < SuperuserUiLimits.MostChoices; i++ ) _choice.Add( choices[i], choices[i] );
		_choice.Default = _argument.IsOptional || choices.Count == 0 ? "" : choices[0];
		_choice.Set( _choice.Default, false );
	}

	void MakeText()
	{
		_text = AddChild( new SuperuserTextField() );
		_text.AddClass( "superuser-field" );
		_text.AddClass( "command-text" );
		_text.MaxLength = MostLength;
		var kind = _argument.Kind;
		var mono = kind == SuperuserArgumentKind.Duration || kind == SuperuserArgumentKind.Integer || kind == SuperuserArgumentKind.Number;
		_text.SetClass( "mono", mono );
		_text.Placeholder = Placeholder();
		if ( kind != SuperuserArgumentKind.Duration ) return;
		AddClass( "duration" );
		_presets = AddChild( new SuperuserSegmented() );
		_presets.AddClass( "command-presets" );
		AddPreset( "30m", SuperuserLocale.Text( "30 min" ) );
		AddPreset( "2h", SuperuserLocale.Text( "2 hours" ) );
		AddPreset( "1d", SuperuserLocale.Text( "1 day" ) );
		AddPreset( "7d", SuperuserLocale.Text( "7 days" ) );
		AddPreset( "perm", SuperuserLocale.Text( "For good" ) );
		System.Action<string> preset = value => { _text.Text = value; };
		_presets.Changed = preset;
		_preview = AddChild( new Sandbox.UI.Label( "" ) );
		_preview.AddClass( "command-duration-preview" );
		_preview.AddClass( "hidden" );
	}

	Sandbox.UI.Label _preview;

	void AddPreset( string value, string hint )
	{
		_presets.Add( value, value == "perm" ? "Perm" : value, "", hint );
	}

	string Placeholder()
	{
		var optional = _argument.IsOptional ? SuperuserLocale.Text( "Optional" ) : "";
		var kind = _argument.Kind;
		var shape = "";
		if ( kind == SuperuserArgumentKind.Duration ) shape = "30m, 2h, 7d";
		else if ( kind == SuperuserArgumentKind.Integer || kind == SuperuserArgumentKind.Number )
			shape = _argument.HasBounds ? Number( _argument.Minimum ) + " to " + Number( _argument.Maximum ) : SuperuserLocale.Text( kind == SuperuserArgumentKind.Integer ? "A whole number" : "A number" );
		else if ( _argument.IsRemainder ) shape = SuperuserLocale.Text( "Any text" );
		if ( optional == "" ) return shape;
		return shape == "" ? optional : optional + ": " + shape;
	}

	static string Number( double value ) => value == Math.Floor( value ) && Math.Abs( value ) < 1e15 ? ((long)value).ToString() : value.ToString();

	/// <summary>The text the command line takes for it ("" when left empty; a toggle always gives true or false).</summary>
	public string Typed()
	{
		if ( _toggle is not null ) return _toggle.Value ? "true" : "false";
		if ( _choice is not null ) return _choice.Value ?? "";
		if ( _picker is not null )
		{
			var typed = (_picker.Text ?? "").Trim();
			return _pickedId != "" && typed == _pickedName ? _pickedId : typed;
		}
		return (_text.Text ?? "").Trim();
	}

	/// <summary>What was typed or picked, to give back with <see cref="Restore"/>.</summary>
	public string Keep()
	{
		if ( _picker is not null ) return _pickedId + "\n" + _pickedName + "\n" + (_picker.Text ?? "");
		return Typed();
	}

	public void Restore( string kept )
	{
		var value = kept ?? "";
		if ( _toggle is not null ) _toggle.Set( value == "true", false );
		else if ( _choice is not null ) _choice.Set( value, false );
		else if ( _picker is not null ) RestorePlayer( value );
		else
		{
			_text.Text = value;
			MarkPreset();
		}
	}

	void RestorePlayer( string kept )
	{
		var parts = kept.Split( '\n' );
		_pickedId = parts.Length == 3 ? parts[0] : "";
		_pickedName = parts.Length == 3 ? parts[1] : "";
		_picker.Text = parts.Length == 3 ? parts[2] : "";
		ShowAvatar();
	}

	// The picked player's avatar beside their name; nothing while no one is picked
	void ShowAvatar()
	{
		_avatar.Show( _pickedId );
		_avatar.SetClass( "hidden", _pickedId == "" );
	}

	/// <summary>Back to empty (a toggle off, a choice to its first).</summary>
	public void Clear()
	{
		_pickedId = "";
		_pickedName = "";
		Restore( _choice is not null ? _choice.Default : "" );
		MarkInvalid( false );
	}

	/// <summary>Shows it as wrong (a red ring) until it changes.</summary>
	public void MarkInvalid( bool invalid )
	{
		SetClass( "invalid", invalid );
	}

	public void FocusFirst()
	{
		if ( _picker is not null ) _picker.FocusField();
		else if ( _text is not null ) _text.Focus();
	}

	// Only when the typed text changed: a player typed over is forgotten, the matching preset lights, the red ring goes
	public override void Tick()
	{
		base.Tick();
		var raw = _picker is not null ? _picker.Text : _text is not null ? _text.Text : null;
		if ( raw is null || raw == _seen ) return;
		_seen = raw;
		if ( _preview is not null && _text is not null )
		{
			var parsed = raw == "" ? null : SuperuserDuration.Parse( raw );
			_preview.Text = parsed is null ? "" : parsed.Text();
			_preview.SetClass( "hidden", parsed is null );
		}
		MarkInvalid( false );
		if ( _picker is not null && _pickedId != "" && raw.Trim() != _pickedName )
		{
			_pickedId = "";
			_pickedName = "";
			ShowAvatar();
		}
		MarkPreset();
	}

	void MarkPreset()
	{
		if ( _presets is null ) return;
		var typed = (_text.Text ?? "").Trim().ToLowerInvariant();
		_presets.Set( typed == "permanent" ? "perm" : typed, false );
	}

	void PickPlayer( string steamId, string name )
	{
		_pickedId = steamId ?? "";
		_pickedName = (name ?? "") != "" ? name : _pickedId;
		_picker.Text = _pickedName;
		_seen = _picker.Text;
		ShowAvatar();
		MarkInvalid( false );
	}

	// Who the picker offers: online players whose name holds the text or whose Steam id starts with it
	void Suggest( string typed )
	{
		var data = SuperuserMenuSections.Data( this );
		var players = data.Players();
		var lower = (typed ?? "").ToLowerInvariant();
		var found = new List<SuperuserUserSuggestion>();
		for ( int i = 0; i < players.Count && found.Count < MostSuggested; i++ )
		{
			var player = players[i];
			if ( !(player.Name ?? "").ToLowerInvariant().Contains( lower ) && !player.SteamId.StartsWith( typed ) ) continue;
			var user = new SuperuserUserSuggestion();
			user.SteamId = player.SteamId;
			user.Name = player.Name;
			user.Role = player.RankTitle;
			found.Add( user );
		}
		_picker.Show( typed, found, "" );
	}

	// An online player's name for a Steam id, else the id itself
	string Named( string steamId )
	{
		var players = SuperuserMenuSections.Data( this ).Players();
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
			if ( players[i].SteamId == steamId ) return players[i].Name;
		return steamId;
	}
}

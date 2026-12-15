/// <summary>
/// The Prefixes page's editor for one prefix: its id (new prefixes only), name, tag, template and palette, the tag's
/// and the name's effect (a preset, or code written in the kit's code editor), and a live preview with the effects
/// running, as a chosen player name. Save sends it to the host, which checks everything again (a script with a mistake
/// is refused); Delete runs /prefix delete with Undo. Only staff with prefixes.manage can change anything.
/// </summary>
public sealed class SuperuserPrefixesEditor : Sandbox.UI.Panel
{
	public const string Custom = "custom";
	const float PreviewDelay = 0.3f;
	const int MostPaletteText = 160;

	SuperuserTextField _id;
	SuperuserTextField _name;
	SuperuserTextField _tag;
	SuperuserTextField _template;
	SuperuserTextField _palette;
	SuperuserTextField _previewAs;
	SuperuserDropdown _tagEffect;
	SuperuserDropdown _nameEffect;
	SuperuserPrefixesPreview _preview;
	Sandbox.UI.Label _heading;
	Sandbox.UI.Label _problem;
	SuperuserButton _save;
	SuperuserButton _delete;
	SuperuserButton _revert;
	SuperuserPrefixesEntry _previewEntry;
	SuperuserPrefix _loaded;
	string _tagStyle = "preset:white";
	string _nameStyle = "preset:white";
	string _shape = "";
	string _serverProblem = "";
	float _changedAt = -1f;
	bool _isNew;
	bool _canManage;

	/// <summary>Told to save (the draft's JSON) or to delete (the id).</summary>
	public System.Action<string> SaveAsked { get; set; }
	public System.Action<string> DeleteAsked { get; set; }

	/// <summary>Told to open the code editor for a part ("tag" or "name") with its current script.</summary>
	public System.Action<string> CodeAsked { get; set; }

	public bool IsNew => _isNew;
	public string LoadedId => _loaded is null ? "" : _loaded.Id;

	public SuperuserPrefixesEditor()
	{
		AddClass( "prefixes-editor" );
		_heading = AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "New prefix" ) ) );
		_heading.AddClass( "prefixes-heading" );
		var stage = AddChild<Sandbox.UI.Panel>( "prefixes-stage" );
		_preview = stage.AddChild( new SuperuserPrefixesPreview() );
		_preview.AddClass( "prefixes-stage-line" );
		var fields = AddChild( new SuperuserPropertySection( "Prefix", true ) );
		_id = Field( fields, SuperuserLocale.Text( "ID" ), SuperuserLocale.Text( "Lowercase letters, digits, - or _; it can't change later." ), SuperuserPrefix.MaximumIdLength );
		_name = Field( fields, SuperuserLocale.Text( "Name" ), SuperuserLocale.Text( "Shown on the body tag's type line and in lists." ), SuperuserPrefix.MaximumNameLength );
		_tag = Field( fields, SuperuserLocale.Text( "Tag" ), SuperuserLocale.Text( "The text before the name, such as [VIP]." ), SuperuserPrefix.MaximumTagLength );
		_template = Field( fields, SuperuserLocale.Text( "Template" ), SuperuserLocale.Text( "Where the tag and the name go: %prefix% %name%." ), SuperuserPrefixTemplate.MaximumLength );
		_palette = Field( fields, SuperuserLocale.Text( "Palette" ), SuperuserLocale.Text( "Up to 16 colours like #ff3333, separated by commas; effects read them as palette[0], palette[1]…" ), MostPaletteText );
		_previewAs = Field( fields, SuperuserLocale.Text( "Preview as" ), SuperuserLocale.Text( "A player name to try the prefix with." ), 32 );
		var effects = AddChild( new SuperuserPropertySection( "Effects", true ) );
		_tagEffect = Effect( effects, SuperuserLocale.Text( "Tag effect" ), "tag" );
		_nameEffect = Effect( effects, SuperuserLocale.Text( "Name effect" ), "name" );
		_problem = AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "prefixes-problem" );
		var buttons = AddChild<Sandbox.UI.Panel>( "prefixes-buttons" );
		System.Action save = SaveNow;
		_save = buttons.AddChild( new SuperuserButton( SuperuserLocale.Text( "Save" ), "primary", save ) );
		System.Action revert = Revert;
		_revert = buttons.AddChild( new SuperuserButton( SuperuserLocale.Text( "Revert" ), "secondary", revert ) );
		System.Action delete = AskDelete;
		_delete = buttons.AddChild( new SuperuserButton( SuperuserLocale.Text( "Delete" ), "danger", delete ) );
	}

	SuperuserTextField Field( SuperuserPropertySection section, string title, string tip, int most )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "text" ) );
		row.SetTip( tip );
		var field = new SuperuserTextField();
		field.AddClass( "superuser-field" );
		field.MaxLength = most;
		row.AddControl( field );
		return field;
	}

	SuperuserDropdown Effect( SuperuserPropertySection section, string title, string part )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "choice" ) );
		var dropdown = row.AddDropdown();
		dropdown.AddGroup( SuperuserLocale.Text( "Presets" ) );
		foreach ( var preset in SuperuserPrefixEffectPresets.All() ) dropdown.AddWithHint( preset.Id, preset.Title, preset.Description );
		dropdown.AddGroup( SuperuserLocale.Text( "Your own" ) );
		dropdown.AddWithHint( Custom, SuperuserLocale.Text( "Custom code" ), SuperuserLocale.Text( "An effect script, written in the code editor." ) );
		System.Action<string> changed = value => { Picked( part, value ); };
		dropdown.Changed = changed;
		System.Action code = () => { Code( part ); };
		row.AddControl( new SuperuserIconButton( "code", "Edit the code", "", code ) );
		return dropdown;
	}

	/// <summary>Shows <paramref name="prefix"/> (null: a new, empty prefix) for <paramref name="manage"/>rs to change.</summary>
	public void Load( SuperuserPrefix prefix, bool manage )
	{
		_loaded = prefix;
		_isNew = prefix is null;
		_canManage = manage;
		_serverProblem = "";
		_heading.Text = _isNew ? "New prefix" : "Prefix " + prefix.Id;
		_id.Text = _isNew ? "" : prefix.Id;
		_id.SetClass( "disabled", !_isNew );
		_name.Text = _isNew ? "" : prefix.Name;
		_tag.Text = _isNew ? "[NEW]" : prefix.Tag;
		_template.Text = _isNew ? SuperuserPrefixTemplate.Default : prefix.Template;
		_palette.Text = _isNew ? "" : string.Join( ", ", prefix.Palette.Hex() );
		if ( _previewAs.Text == "" ) _previewAs.Text = Connection.Local is null ? "Player" : Connection.Local.DisplayName;
		_tagStyle = _isNew ? "preset:white" : prefix.TagStyle.Text();
		_nameStyle = _isNew ? "preset:white" : prefix.NameStyle.Text();
		ShowStyle( _tagEffect, _tagStyle );
		ShowStyle( _nameEffect, _nameStyle );
		_delete.SetEnabled( manage && !_isNew, _isNew ? "Not saved yet." : "Deleting prefixes needs prefixes.manage." );
		_shape = Shape();
		Validate();
		_changedAt = 0f;
	}

	/// <summary>Updates the saved baseline after the host confirms a save without wiping further typing.</summary>
	public void SyncLoaded( SuperuserPrefix prefix, bool manage )
	{
		if ( prefix is null ) return;
		_loaded = prefix;
		_isNew = false;
		_canManage = manage;
		_serverProblem = "";
		_heading.Text = "Prefix " + prefix.Id;
		_id.Text = prefix.Id;
		_id.SetClass( "disabled", true );
		_delete.SetEnabled( manage, "Deleting prefixes needs prefixes.manage." );
		Validate();
	}

	/// <summary>Shows a refusal from the host right above the Save button ("" clears it).</summary>
	public void ShowProblem( string message )
	{
		_serverProblem = message ?? "";
		Validate();
	}

	static void ShowStyle( SuperuserDropdown dropdown, string style )
	{
		var preset = style.StartsWith( "preset:" ) ? style.Substring( 7 ) : "";
		dropdown.Set( preset != "" ? preset : Custom, false );
	}

	void Picked( string part, string value )
	{
		if ( value == Custom )
		{
			Code( part );
			return;
		}

		SetStyle( part, "preset:" + value );
	}

	void Code( string part )
	{
		var asked = CodeAsked;
		if ( asked is not null ) asked( part );
	}

	/// <summary>A part's style text: "preset:id" or a script.</summary>
	public string StyleOf( string part ) => part == "tag" ? _tagStyle : _nameStyle;

	/// <summary>The script a part runs (a preset's source for a preset), for the code editor.</summary>
	public string Source( string part )
	{
		try
		{
			return SuperuserPrefixStyle.Parse( StyleOf( part ) ).Source;
		}
		catch ( Exception )
		{
			return StyleOf( part );
		}
	}

	/// <summary>Sets a part's style (from the dropdown or the code editor); the preview follows.</summary>
	public void SetStyle( string part, string style )
	{
		if ( part == "tag" ) _tagStyle = style ?? "";
		else _nameStyle = style ?? "";
		ShowStyle( part == "tag" ? _tagEffect : _nameEffect, style ?? "" );
		_changedAt = RealTime.Now;
	}

	/// <summary>The draft as a prefix; throws with what's wrong.</summary>
	public SuperuserPrefix Draft()
	{
		var palette = new List<string>();
		foreach ( var item in (_palette.Text ?? "").Split( ',' ) )
			if ( item.Trim() != "" ) palette.Add( item.Trim() );
		var id = _isNew ? (_id.Text ?? "").Trim().ToLowerInvariant() : _loaded.Id;
		return new SuperuserPrefix( id, _name.Text, _tag.Text, _template.Text, SuperuserPrefixStyle.Parse( _tagStyle ), SuperuserPrefixStyle.Parse( _nameStyle ), palette );
	}

	string Shape() => _id.Text + "\n" + _name.Text + "\n" + _tag.Text + "\n" + _template.Text + "\n" + _palette.Text + "\n" + _previewAs.Text + "\n" + _tagStyle + "\n" + _nameStyle;

	/// <summary>Once a frame from the page: a changed draft is previewed again once typing pauses.</summary>
	public void Refresh( SuperuserPrefixesView view )
	{
		var shape = Shape();
		if ( shape != _shape )
		{
			_shape = shape;
			_serverProblem = "";
			Validate();
			_changedAt = RealTime.Now;
		}

		if ( _changedAt < 0f || RealTime.Now - _changedAt < PreviewDelay ) return;
		_changedAt = -1f;
		Repreview( view );
	}

	SuperuserPrefix Validate()
	{
		SuperuserPrefix draft = null;
		var problem = "";
		try
		{
			draft = Draft();
			problem = Mistake( "Tag effect", draft.TagStyle ) ?? Mistake( "Name effect", draft.NameStyle ) ?? "";
		}
		catch ( Exception e )
		{
			problem = e.Message;
		}

		_problem.Text = problem != "" ? problem : _serverProblem;
		_save.SetEnabled( _canManage && problem == "", !_canManage ? "Changing prefixes needs prefixes.manage." : problem );
		return problem == "" ? draft : null;
	}

	void Repreview( SuperuserPrefixesView view )
	{
		if ( view is not null ) view.ReleasePreview( _previewEntry );
		_previewEntry = null;
		var draft = Validate();
		if ( draft is not null && view is not null ) _previewEntry = view.Preview( draft, _previewAs.Text );
		_preview.Follow( _previewEntry, draft is null ? _tag.Text + " " + _previewAs.Text : draft.Format( _previewAs.Text ) );
	}

	static string Mistake( string what, SuperuserPrefixStyle style )
	{
		var problem = style.Problem();
		return problem is null ? null : $"{what}: {problem}";
	}

	/// <summary>Saves the draft (Save, or Ctrl+S in the code editor).</summary>
	public void SaveNow()
	{
		SuperuserPrefix draft;
		try
		{
			draft = Draft();
		}
		catch ( Exception e )
		{
			_problem.Text = e.Message;
			return;
		}

		var asked = SaveAsked;
		if ( asked is not null ) asked( SuperuserPrefixesFormat.PrefixJson( draft ).ToJsonString() );
	}

	void Revert()
	{
		Load( _loaded, _canManage );
	}

	void AskDelete()
	{
		var asked = DeleteAsked;
		if ( asked is not null && !_isNew ) asked( _loaded.Id );
	}

	/// <summary>The page left the screen: the preview goes.</summary>
	public void Release( SuperuserPrefixesView view )
	{
		if ( view is not null ) view.ReleasePreview( _previewEntry );
		_previewEntry = null;
		_preview.Follow( null, "" );
		_changedAt = 0f;
	}
}

/// <summary>
/// The selected restriction under the Bans table: the player (avatar, name, Steam ID), punishment short ID and IP tag,
/// who issued it and when it ends, its whole reason, its edit history, inline Amend (length or reason, when permitted),
/// Lift (with optional reason) and Open player. Hidden while nothing is selected. Made once; showing another
/// restriction sets texts only.
/// </summary>
public sealed class SuperuserBansDetail : Sandbox.UI.Panel
{
	const int MostShownEdits = 3;

	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _steamId;
	Sandbox.UI.Label _shortId;
	Sandbox.UI.Label _ip;
	Sandbox.UI.Label _facts;
	Sandbox.UI.Label _reason;
	Sandbox.UI.Panel _editsPanel;
	List<Sandbox.UI.Label> _editLines = new List<Sandbox.UI.Label>();
	Sandbox.UI.Label _editMore;
	SuperuserTextField _why;
	SuperuserButton _lift;
	Sandbox.UI.Panel _amendRow;
	SuperuserSegmented _amendField;
	SuperuserTextField _amendValue;
	SuperuserButton _amend;
	SuperuserMenuRestriction _shown;
	bool _lifting;
	string _refusal = "";
	string _amendRefusal = "";

	/// <summary>Told the lift reason typed ("" for none) when Lift is pressed or Enter typed in the reason.</summary>
	public System.Action<string> Lift { get; set; }

	/// <summary>The field chosen in the inline Amend control ("reason" or "length").</summary>
	public string AmendField => _amendField is null ? "reason" : _amendField.Value;

	/// <summary>Told the trimmed new value when Amend is submitted (read <see cref="AmendField"/> for which field).</summary>
	public System.Action<string> Amend { get; set; }

	/// <summary>Told when Open player is pressed.</summary>
	public System.Action Open { get; set; }

	public SuperuserBansDetail()
	{
		AddClass( "bans-detail" );
		AddClass( "hidden" );
		BuildTop();
		_facts = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_facts.AddClass( "bans-detail-facts" );
		_reason = SuperuserText.Clamp( AddChild( new Sandbox.UI.Label( "" ) ), 2, 18f );
		_reason.AddClass( "bans-detail-reason" );
		BuildEdits();
		BuildAmend();
	}

	void BuildTop()
	{
		var top = AddChild<Sandbox.UI.Panel>( "bans-detail-top" );
		var who = top.AddChild<Sandbox.UI.Panel>( "bans-detail-who" );
		_avatar = who.AddChild( new SuperuserAvatar() );
		var names = who.AddChild<Sandbox.UI.Panel>( "bans-detail-names" );
		_name = SuperuserText.Clip( names.AddChild( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "bans-detail-name" );
		_steamId = names.AddChild( new Sandbox.UI.Label( "" ) );
		_steamId.AddClass( "bans-detail-id" );
		_shortId = names.AddChild( new Sandbox.UI.Label( "" ) );
		_shortId.AddClass( "bans-detail-short" );
		_shortId.AddClass( "hidden" );
		_ip = names.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "IP" ) ) );
		_ip.AddClass( "bans-detail-badge" );
		_ip.AddClass( "hidden" );
		_ip.Tooltip = SuperuserLocale.Text( "IP ban: also keeps out players joining from their network address." );
		_ip.TooltipClass = "superuser-tooltip";
		var actions = top.AddChild<Sandbox.UI.Panel>( "bans-detail-actions" );
		_why = actions.AddChild( new SuperuserTextField() );
		_why.AddClass( "superuser-field" );
		_why.AddClass( "bans-detail-why" );
		_why.Placeholder = SuperuserLocale.Text( "Reason (optional)" );
		System.Func<string, bool> keys = Typed;
		_why.Keys = keys;
		System.Action lift = Pressed;
		_lift = actions.AddChild( new SuperuserButton( SuperuserLocale.Text( "Lift ban" ), "secondary", lift ) );
		System.Action open = () =>
		{
			var told = Open;
			if ( told is not null ) told();
		};
		actions.AddChild( new SuperuserButton( SuperuserLocale.Text( "Open player" ), "ghost", open ) );
	}

	void BuildEdits()
	{
		_editsPanel = AddChild<Sandbox.UI.Panel>( "bans-detail-edits" );
		_editsPanel.AddClass( "hidden" );
		_editMore = SuperuserText.Clip( _editsPanel.AddChild( new Sandbox.UI.Label( "" ) ) );
		_editMore.AddClass( "bans-detail-edit" );
		_editMore.AddClass( "hidden" );
		for ( int i = 0; i < MostShownEdits; i++ )
		{
			var line = SuperuserText.Clip( _editsPanel.AddChild( new Sandbox.UI.Label( "" ) ) );
			line.AddClass( "bans-detail-edit" );
			line.AddClass( "hidden" );
			line.TooltipClass = "superuser-tooltip";
			_editLines.Add( line );
		}
	}

	void BuildAmend()
	{
		_amendRow = AddChild<Sandbox.UI.Panel>( "bans-detail-amend" );
		_amendRow.AddClass( "hidden" );
		_amendField = _amendRow.AddChild( new SuperuserSegmented() );
		_amendField.AddClass( "bans-detail-amend-field" );
		_amendField.Add( "reason", SuperuserLocale.Text( "Reason" ), "", SuperuserLocale.Text( "Change the reason" ) );
		_amendField.Add( "length", SuperuserLocale.Text( "Length" ), "", SuperuserLocale.Text( "Change the length from when it was issued" ) );
		_amendField.Set( "reason", false );
		System.Action<string> fieldChanged = AmendFieldChanged;
		_amendField.Changed = fieldChanged;
		_amendValue = _amendRow.AddChild( new SuperuserTextField() );
		_amendValue.AddClass( "superuser-field" );
		_amendValue.AddClass( "bans-detail-amend-value" );
		_amendValue.Placeholder = SuperuserLocale.Text( "New reason" );
		_amendValue.MaxLength = SuperuserModerationRecord.MaximumReasonLength;
		System.Func<string, bool> amendKeys = AmendTyped;
		_amendValue.Keys = amendKeys;
		System.Action amend = AmendPressed;
		_amend = _amendRow.AddChild( new SuperuserButton( SuperuserLocale.Text( "Amend" ), "secondary", amend ) );
	}

	void AmendFieldChanged( string value )
	{
		_amendValue.Placeholder = SuperuserLocale.Text( value == "length" ? "New length (30m, 2h, 7d, perm)" : "New reason" );
		_amendValue.RemoveClass( "invalid" );
		if ( _shown is not null ) _amend.Tooltip = "/" + SuperuserBansLines.Amend( _shown, value, "<value>" );
	}

	bool Typed( string key )
	{
		if ( key != "enter" ) return false;
		Pressed();
		return true;
	}

	bool AmendTyped( string key )
	{
		if ( key != "enter" ) return false;
		AmendPressed();
		return true;
	}

	void Pressed()
	{
		if ( _shown is null || _lifting || _refusal != "" ) return;
		var told = Lift;
		var reason = _why.Text ?? "";
		_why.Text = "";
		if ( told is not null ) told( reason );
	}

	void AmendPressed()
	{
		if ( _shown is null || _amendRefusal != "" ) return;
		var value = (_amendValue.Text ?? "").Trim();
		if ( value == "" )
		{
			_amendValue.AddClass( "invalid" );
			_amendValue.Focus();
			return;
		}
		_amendValue.RemoveClass( "invalid" );
		var told = Amend;
		_amendValue.Text = "";
		if ( told is not null ) told( value );
	}

	public void ShowNone()
	{
		_shown = null;
		AddClass( "hidden" );
	}

	/// <summary>Shows <paramref name="restriction"/>; <paramref name="lifting"/> while its lift waits for the host; <paramref name="refusal"/> why it can't be lifted and <paramref name="amendRefusal"/> why it can't be amended ("" when permitted).</summary>
	public void ShowRestriction( SuperuserMenuRestriction restriction, bool lifting, string refusal, string amendRefusal )
	{
		var other = _shown is null || _shown.Id != restriction.Id;
		_shown = restriction;
		_lifting = lifting;
		_refusal = refusal ?? "";
		_amendRefusal = amendRefusal ?? "";
		RemoveClass( "hidden" );
		if ( other ) _why.Text = "";
		_avatar.Show( restriction.SteamId );
		_name.Text = restriction.Name != "" ? restriction.Name : SuperuserLocale.Text( "Unknown player" );
		_steamId.Text = restriction.SteamId;
		_shortId.Text = restriction.ShortId != "" ? "#" + restriction.ShortId : "";
		_shortId.SetClass( "hidden", restriction.ShortId == "" );
		_shortId.Tooltip = restriction.Id != "" ? "Punishment ID: " + restriction.Id : "";
		_shortId.TooltipClass = "superuser-tooltip";
		_ip.SetClass( "hidden", !restriction.Ip );
		_reason.Text = restriction.Reason;
		var ban = restriction.Kind == "ban";
		_lift.Text = SuperuserLocale.Text( lifting ? "Lifting…" : ban ? "Lift ban" : "Ungag" );
		_lift.SetEnabled( !lifting && _refusal == "", lifting ? SuperuserLocale.Text( "Waiting for the server" ) : _refusal );
		if ( !lifting && _refusal == "" ) _lift.Tooltip = "/" + SuperuserBansLines.Lift( restriction, "" );
		_why.SetClass( "hidden", _refusal != "" );
		ShowEdits( restriction );
		ShowAmend( restriction, other );
		ShowTime( System.DateTime.UtcNow.Ticks );
	}

	void ShowEdits( SuperuserMenuRestriction restriction )
	{
		var edits = restriction.Edits;
		var count = edits is null ? 0 : edits.Count;
		_editsPanel.SetClass( "hidden", count == 0 );
		if ( count == 0 ) return;
		var start = Math.Max( 0, count - MostShownEdits );
		_editMore.Text = start == 1 ? "1 earlier edit" : start + " earlier edits";
		_editMore.SetClass( "hidden", start == 0 );
		for ( int i = 0; i < MostShownEdits; i++ )
		{
			var index = start + i;
			var line = _editLines[i];
			if ( index >= count )
			{
				line.AddClass( "hidden" );
				continue;
			}
			var edit = edits[index];
			line.Text = SuperuserModerationMenu.FormatEdit( edit.Field, edit.From, edit.To, edit.ActorName );
			line.Tooltip = edit.AtTicks > 0 ? SuperuserLogsTime.Exact( edit.AtTicks ) : "";
			line.RemoveClass( "hidden" );
		}
	}

	void ShowAmend( SuperuserMenuRestriction restriction, bool other )
	{
		_amendRow.SetClass( "hidden", _amendRefusal != "" );
		if ( other )
		{
			_amendValue.Text = "";
			_amendValue.RemoveClass( "invalid" );
		}
		if ( _amendRefusal == "" ) _amend.Tooltip = "/" + SuperuserBansLines.Amend( restriction, _amendField.Value, "<value>" );
	}

	/// <summary>Brings "ends in" up to <paramref name="nowTicks"/>.</summary>
	public void ShowTime( long nowTicks )
	{
		if ( _shown is null ) return;
		var by = _shown.ActorName != "" ? _shown.ActorName : SuperuserLocale.Text( "Server" );
		var policy = _shown.Policy ? " (warning policy)" : "";
		var what = (_shown.Kind == "ban" ? "Banned by " : "Gagged by ") + by + policy + " " + SuperuserMenuTime.Ago( _shown.CreatedTicks );
		var ends = _shown.ExpiresTicks == 0 ? "Permanent."
			: "Ends in " + SuperuserLogsTime.Left( SuperuserLogsTime.SecondsUntil( _shown.ExpiresTicks, nowTicks ) ) + ", " + SuperuserLogsTime.Exact( _shown.ExpiresTicks ) + ".";
		var text = what + ". " + ends;
		if ( _facts.Text != text ) _facts.Text = text;
	}
}

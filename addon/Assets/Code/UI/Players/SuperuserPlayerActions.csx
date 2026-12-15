/// <summary>
/// Compact icon-button action toolbar placed on a player profile's header (kick, gag/ungag, warn, ban/unban, IP ban,
/// screenshot, screenshots, and staff notes with count badge). Clicking a punitive action opens a clean modal with
/// preset or custom duration and a reason field (with recent reasons); clicking Notes opens the staff notes modal to
/// view, add or delete notes. When no actions are allowed, the refused banner sits cleanly below the header.
/// </summary>
public sealed class SuperuserPlayerActions : Sandbox.UI.Panel
{
	const string ReasonsKey = "players/reasons";
	const string LengthKey = "players/length";
	const int MostReasons = 8;
	const int MostReason = 256;
	const int MostActions = 16;
	const string Unknown = "?";

	Sandbox.UI.Panel _icons;
	Sandbox.UI.Panel _notesWrap;
	SuperuserIconButton _notesButton;
	Sandbox.UI.Label _notesBadge;
	List<string> _actions = new List<string>();
	List<SuperuserMenuRecord> _restrictions = new List<SuperuserMenuRecord>();
	string _steamId = "";
	string _name = "";
	string _actionsText = Unknown;
	string _armed = "";
	bool _canNote;
	bool _canViewNotes;
	int _notesCount = -1;

	public SuperuserPlayerActions()
	{
		AddClass( "player-action-icons" );
		_icons = AddChild<Sandbox.UI.Panel>( "player-action-row" );
		_notesWrap = AddChild<Sandbox.UI.Panel>( "player-notes-trigger hidden" );
		System.Action openNotes = OpenNotes;
		_notesButton = _notesWrap.AddChild( new SuperuserIconButton( "message", SuperuserLocale.Text( "Staff notes" ), "", openNotes ) );
		_notesBadge = _notesWrap.AddChild( new Sandbox.UI.Label( "" ) );
		_notesBadge.AddClass( "player-notes-badge hidden" );
	}

	/// <summary>
	/// Updates the action icons for this player; returns the refused message when no actions may be taken ("" otherwise).
	/// </summary>
	public string Set( string steamId, string name, List<string> actions, string refused, List<SuperuserMenuRecord> restrictions, int notesCount )
	{
		if ( steamId != _steamId ) Clear( steamId );
		_name = name ?? "";
		_restrictions = restrictions ?? new List<SuperuserMenuRecord>();
		_notesCount = notesCount;
		var list = actions ?? new List<string>();
		_canNote = list.Contains( "note" );
		_canViewNotes = _canNote || notesCount >= 0;
		UpdateNotesBadge();
		var text = string.Join( ",", list );
		if ( text != _actionsText )
		{
			_actionsText = text;
			_actions = list;
			RebuildIcons( list );
		}

		if ( _armed != "" )
		{
			var pending = _armed;
			_armed = "";
			if ( list.Contains( pending ) ) Trigger( pending );
		}

		if ( list.Count == 0 && (refused ?? "") != "" )
			return SuperuserLocale.Text( "You can't act on this player" ) + ": " + refused;
		if ( list.Count == 0 )
			return SuperuserLocale.Text( "You can't act on this player" ) + ".";
		return "";
	}

	/// <summary>Clears state for another player.</summary>
	public void Clear( string steamId )
	{
		_steamId = steamId ?? "";
		_name = "";
		_actionsText = Unknown;
		_armed = "";
		_canNote = false;
		_canViewNotes = false;
		_notesCount = -1;
		_actions = new List<string>();
		_restrictions = new List<SuperuserMenuRecord>();
		_icons.DeleteChildren( true );
		_notesWrap.AddClass( "hidden" );
	}

	/// <summary>Arms an action from the Players right-click menu: opens its modal now or once actions arrive.</summary>
	public void Arm( string action )
	{
		action = action ?? "";
		if ( action == "" ) return;
		if ( _actionsText == Unknown )
		{
			_armed = action;
			return;
		}
		if ( action == "note" && _canViewNotes )
		{
			OpenNotes();
			return;
		}
		if ( _actions.Contains( action ) ) Trigger( action );
	}

	/// <summary>Escape: nothing inline is armed.</summary>
	public bool Disarm()
	{
		var had = _armed != "";
		_armed = "";
		return had;
	}

	void UpdateNotesBadge()
	{
		_notesWrap.SetClass( "hidden", !_canViewNotes );
		if ( !_canViewNotes ) return;
		var hasCount = _notesCount > 0;
		_notesBadge.Text = _notesCount > 99 ? "99+" : _notesCount.ToString();
		_notesBadge.SetClass( "hidden", !hasCount );
		_notesButton.Tooltip = hasCount
			? SuperuserLocale.Format( "Staff notes ({0}): view, add or delete", _notesCount.ToString(), null, null )
			: SuperuserLocale.Text( "Staff notes: view or add a note" );
	}

	void RebuildIcons( List<string> actions )
	{
		_icons.DeleteChildren( true );
		for ( int i = 0; i < actions.Count && i < MostActions; i++ )
		{
			var action = actions[i];
			if ( action == "note" ) continue;
			AddIcon( action );
		}
	}

	void AddIcon( string action )
	{
		var icon = SuperuserPlayersText.ActionIcon( action );
		if ( icon == "" ) icon = "more";
		var name = SuperuserPlayersText.ActionName( action );
		var hint = SuperuserPlayersText.ActionHint( action );
		var command = "/" + SuperuserPlayersText.Command( action, _steamId, "<length>", "<reason>" );
		var tip = name + (hint != "" ? "\n" + hint : "") + "\n" + command;
		System.Action click = () => { Trigger( action ); };
		var button = _icons.AddChild( new SuperuserIconButton( icon, tip, "", click ) );
		button.AddClass( "player-action-icon" );
		if ( action == "ban" || action == "banip" || action == "kick" ) button.AddClass( "destructive" );
		else if ( action == "gag" || action == "warn" ) button.AddClass( "warn" );
	}

	void OpenNotes()
	{
		if ( _steamId == "" ) return;
		SuperuserPlayerNotesModal.Open( this, _steamId, _name, _canNote );
	}

	void Trigger( string action )
	{
		if ( action == "note" )
		{
			OpenNotes();
			return;
		}
		if ( action == "screenshot" || action == "screenshots" )
		{
			SuperuserPlayerMenu.Shot( this, action, _steamId, "" );
			return;
		}
		if ( SuperuserPlayersText.IsTeleport( action ) )
		{
			SuperuserPlayerMenu.Teleport( this, action, _steamId, _name != "" ? _name : _steamId );
			return;
		}
		if ( action == "unban" || action == "ungag" )
		{
			var line = SuperuserPlayersText.Command( action, _steamId, "", "" );
			SuperuserMenuSections.Change( this, line, "", "" );
			return;
		}
		OpenActionModal( action );
	}

	void OpenActionModal( string action )
	{
		var who = _name != "" ? _name : _steamId;
		var title = SuperuserPlayersText.ActionName( action ) + " " + who;
		var modal = SuperuserModal.Open( this, "m", title, _steamId );
		modal.StyleSheet.Load( "/Code/UI/Players/SuperuserPlayers.scss" );
		var form = modal.Body.AddChild<Sandbox.UI.Panel>( "player-modal-form" );
		var takesLength = SuperuserPlayersText.TakesLength( action );
		SuperuserSegmented lengthSeg = null;
		SuperuserTextField customField = null;
		if ( takesLength ) BuildLengthControls( form, out lengthSeg, out customField );

		form.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Reason" ) ) ).AddClass( "player-modal-label" );
		var reasonRow = form.AddChild<Sandbox.UI.Panel>( "player-reason-row" );
		var reasonField = reasonRow.AddChild( new SuperuserTextField() );
		reasonField.AddClass( "superuser-field" );
		reasonField.AddClass( "player-reason" );
		reasonField.Placeholder = SuperuserLocale.Text( "Reason: they see it, and it stays in their history" );
		reasonField.MaxLength = MostReason;
		System.Action recent = () => { ShowRecent( reasonField ); };
		reasonRow.AddChild( new SuperuserIconButton( "restore", SuperuserLocale.Text( "Recent reasons" ), "", recent ) );

		var error = form.AddChild( new Sandbox.UI.Label( "" ) );
		error.AddClass( "player-modal-error hidden" );
		var note = ActionDisclaimer( action, who );
		if ( note != "" ) form.AddChild( new Sandbox.UI.Label( note ) ).AddClass( "player-modal-note" );

		System.Action submit = () => { SubmitModal( modal, action, lengthSeg, customField, reasonField, error ); };
		System.Func<string, bool> enter = button =>
		{
			if ( button != "enter" && button != "pad_enter" ) return false;
			submit();
			return true;
		};
		reasonField.Keys = enter;
		if ( customField is not null ) customField.Keys = enter;

		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		var destructive = action == "ban" || action == "banip" || action == "kick";
		modal.AddAction( SuperuserPlayersText.ActionName( action ), destructive ? "destructive danger" : "primary", submit );
		reasonField.Focus();
	}

	static void BuildLengthControls( Sandbox.UI.Panel form, out SuperuserSegmented lengthSeg, out SuperuserTextField customField )
	{
		form.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Length" ) ) ).AddClass( "player-modal-label" );
		var seg = form.AddChild( new SuperuserSegmented() );
		seg.AddClass( "player-length" );
		var presets = SuperuserPlayersText.Presets.Split( ',' );
		for ( int i = 0; i < presets.Length; i++ )
			seg.Add( presets[i], SuperuserPlayersText.PresetName( presets[i] ), "", "" );
		seg.Add( "custom", SuperuserLocale.Text( "Custom" ), "", SuperuserLocale.Text( "Enter a custom duration like 45m, 3d, 2w" ) );

		var custom = form.AddChild( new SuperuserTextField() );
		custom.AddClass( "superuser-field player-custom-length hidden" );
		custom.Placeholder = SuperuserLocale.Text( "Custom length (e.g. 45m, 6h, 3d, 2w, perm)" );
		custom.MaxLength = 32;

		var saved = SuperuserUiMemory.Get( LengthKey, "1d" );
		var isCustom = saved != "30m" && saved != "2h" && saved != "1d" && saved != "7d" && saved != "perm";
		seg.Set( isCustom ? "custom" : saved, false );
		if ( isCustom )
		{
			custom.Text = saved;
			custom.RemoveClass( "hidden" );
		}
		System.Action<string> picked = value =>
		{
			custom.SetClass( "hidden", value != "custom" );
			if ( value == "custom" ) custom.Focus();
		};
		seg.Changed = picked;
		lengthSeg = seg;
		customField = custom;
	}

	void SubmitModal( SuperuserModal modal, string action, SuperuserSegmented lengthSeg, SuperuserTextField customField,
		SuperuserTextField reasonField, Sandbox.UI.Label error )
	{
		var reason = (reasonField.Text ?? "").Trim();
		if ( reason == "" )
		{
			reasonField.AddClass( "invalid" );
			reasonField.Focus();
			ShowError( error, SuperuserLocale.Text( "Type a reason first: they see it, and it stays in their history." ) );
			return;
		}
		reasonField.RemoveClass( "invalid" );

		var length = "";
		if ( lengthSeg is not null )
		{
			length = lengthSeg.Value == "custom" ? (customField.Text ?? "").Trim() : lengthSeg.Value;
			if ( length == "" || SuperuserDuration.Parse( length ) is null )
			{
				customField.AddClass( "invalid" );
				customField.Focus();
				ShowError( error, SuperuserLocale.Text( "Enter a valid duration like 45m, 2h, 3d, 2w or perm." ) );
				return;
			}
			customField.RemoveClass( "invalid" );
			SuperuserUiMemory.Set( LengthKey, length );
		}

		var line = SuperuserPlayersText.Command( action, _steamId, length, SuperuserMenuLines.Clean( reason ) );
		var request = SuperuserMenuSections.Change( this, line, "", "" );
		if ( request == 0 ) return;
		Remember( reason );
		modal.Close();
	}

	static void ShowError( Sandbox.UI.Label error, string text )
	{
		error.Text = text;
		error.RemoveClass( "hidden" );
	}

	static string ActionDisclaimer( string action, string who )
	{
		if ( action == "kick" ) return who + " is disconnected immediately and can join again.";
		if ( action == "banip" ) return "Bans this Steam ID and their network address until lifted.";
		if ( action == "ban" ) return "Bans this Steam ID for the selected duration.";
		return "";
	}

	/// <summary>What is left of a restriction ending at <paramref name="ticks"/>, as a length the host reads ("95m", "perm").</summary>
	public static string Remaining( long ticks )
	{
		if ( ticks <= 0 ) return "perm";
		var minutes = (ticks - System.DateTime.UtcNow.Ticks + 600000000L - 1) / 600000000L;
		return Math.Max( 1L, minutes ) + "m";
	}

	// Your last reasons, newest first (on this machine, superuser/ui.json)
	static List<string> Reasons()
	{
		var kept = SuperuserUiMemory.Get( ReasonsKey, "" );
		var list = new List<string>();
		if ( kept == "" ) return list;
		var parts = kept.Split( '\n' );
		for ( int i = 0; i < parts.Length && list.Count < MostReasons; i++ )
			if ( parts[i].Trim() != "" ) list.Add( parts[i].Trim() );
		return list;
	}

	static void Remember( string reason )
	{
		var list = Reasons();
		list.Remove( reason );
		list.Insert( 0, reason );
		while ( list.Count > MostReasons ) list.RemoveAt( list.Count - 1 );
		SuperuserUiMemory.Set( ReasonsKey, string.Join( "\n", list ) );
	}

	void ShowRecent( SuperuserTextField targetField )
	{
		var reasons = Reasons();
		var menu = SuperuserContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( SuperuserLocale.Text( "Recent reasons" ) );
		if ( reasons.Count == 0 )
		{
			menu.Add( "", SuperuserLocale.Text( "None yet" ), "", false, SuperuserLocale.Text( "Reasons you use are kept here (the last 8)." ), null );
			return;
		}
		for ( int i = 0; i < reasons.Count; i++ )
		{
			var reason = reasons[i];
			System.Action use = () =>
			{
				targetField.Text = reason;
				targetField.RemoveClass( "invalid" );
				targetField.Focus();
			};
			menu.Add( "", reason, "", true, "", use );
		}
	}
}

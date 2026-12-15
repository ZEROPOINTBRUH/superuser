/// <summary>
/// A profile's Moderation tab content: active bans and gags (each with time left and Lift when permitted), active
/// warning points, paginated moderation history table (20 a page), and paginated staff notes with one-click delete
/// (<c>/unnote</c>) and an inline field to add a note. Also exposes the loaded history items for the Overview graphs.
/// </summary>
public sealed class SuperuserPlayerModeration : Sandbox.UI.Panel
{
	const int MostRestrictions = 4;
	const int HistoryColumns = 6;

	Sandbox.UI.Panel _restrictionsWrap;
	Sandbox.UI.Panel _restrictions;
	Sandbox.UI.Label _points;
	SuperuserPlayerList _history;
	SuperuserTable _table;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<SuperuserMenuRecord> _recentHistory = new List<SuperuserMenuRecord>();
	SuperuserPlayerList _notes;
	Sandbox.UI.Panel _noteRow;
	SuperuserTextField _note;
	string _steamId = "";
	string _name = "";
	bool _canNote;

	/// <summary>The records from the most recently loaded history page (used by the Overview timeline graph).</summary>
	public List<SuperuserMenuRecord> RecentHistory => _recentHistory;

	/// <summary>Called when history finishes loading so the Overview graph can redraw.</summary>
	public System.Action HistoryLoaded { get; set; }

	public SuperuserPlayerModeration()
	{
		AddClass( "player-moderation" );
		_restrictionsWrap = AddChild<Sandbox.UI.Panel>( "player-mod-block" );
		Heading( _restrictionsWrap, SuperuserLocale.Text( "In force" ) );
		_restrictions = _restrictionsWrap.AddChild<Sandbox.UI.Panel>( "player-restrictions" );
		_points = _restrictionsWrap.AddChild( new Sandbox.UI.Label( "" ) );
		_points.AddClass( "player-points" );

		Heading( this, SuperuserLocale.Text( "History" ) );
		_history = AddChild( new SuperuserPlayerList( "history", SuperuserLocale.Text( "Nothing on record." ) ) );
		_history.KeepsRows = true;
		_table = _history.Rows.AddChild( new SuperuserTable() );
		_table.AddClass( "player-history" );
		_table.AddColumn( SuperuserLocale.Text( "ID" ), 76f, false, false );
		_table.AddColumn( SuperuserLocale.Text( "Kind" ), 84f, false, false );
		_table.AddColumn( SuperuserLocale.Text( "When" ), 104f, false, true );
		_table.AddColumn( SuperuserLocale.Text( "Length" ), 112f, false, false );
		_table.AddColumn( SuperuserLocale.Text( "Reason" ), 0f, false, false );
		_table.AddPlayerColumn( SuperuserLocale.Text( "By" ), 120f, false );
		System.Action<SuperuserMenuPage> history = History;
		_history.Filled = history;

		Heading( this, SuperuserLocale.Text( "Notes" ) );
		_notes = AddChild( new SuperuserPlayerList( "notes", SuperuserLocale.Text( "No notes." ) ) );
		System.Action<SuperuserMenuPage> notes = Notes;
		_notes.Filled = notes;
		BuildNote( this );
	}

	void BuildNote( Sandbox.UI.Panel into )
	{
		_noteRow = into.AddChild<Sandbox.UI.Panel>( "player-note-row" );
		_note = _noteRow.AddChild( new SuperuserTextField() );
		_note.AddClass( "superuser-field" );
		_note.AddClass( "player-note" );
		_note.Placeholder = SuperuserLocale.Text( "A note for staff: the player isn't told" );
		_note.MaxLength = 256;
		System.Func<string, bool> keys = NoteKey;
		_note.Keys = keys;
		System.Action add = AddNote;
		var button = _noteRow.AddChild( new SuperuserButton( SuperuserLocale.Text( "Add note" ), "secondary", add ) );
		button.Tooltip = SuperuserPlayersText.ActionHint( "note" ) + "\n/note <steamid> <text>";
	}

	static void Heading( Sandbox.UI.Panel into, string text )
	{
		into.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "player-subheading" );
	}

	/// <summary>Empties it for another player (the note typed goes).</summary>
	public void Show( string steamId )
	{
		_steamId = steamId ?? "";
		_note.Text = "";
		_restrictions.DeleteChildren( true );
		_points.SetClass( "hidden", true );
		_history.Show( _steamId );
		_notes.Show( _steamId );
		_recentHistory.Clear();
		_rows.Clear();
		_table.SetRows( _rows );
		_table.SetClass( "hidden", true );
	}

	/// <summary>Shows the head's part: the restrictions in force, the warning points, and whether notes may be edited.</summary>
	public void Fill( SuperuserMenuProfile head )
	{
		_name = head.Name != "" ? head.Name : head.SteamId;
		_canNote = head.Actions.Contains( "note" );
		FillRestrictions( _restrictions, head, _steamId, _name );
		_points.Text = head.WarningPoints > 0 ? "Warning points counting now: " + head.WarningPoints : "";
		_points.SetClass( "warn", head.WarningPoints > 0 );
		_points.SetClass( "hidden", _points.Text == "" );
		_noteRow.SetClass( "hidden", !_canNote );
	}

	/// <summary>Asks the host for history and/or notes when requested.</summary>
	public void Refresh( SuperuserMenuData data, bool fetchHistory, bool fetchNotes )
	{
		_history.Refresh( data, fetchHistory );
		_notes.Refresh( data, fetchNotes );
	}

	/// <summary>Builds active restriction rows (used on both Overview and Moderation tabs).</summary>
	public static void FillRestrictions( Sandbox.UI.Panel into, SuperuserMenuProfile head, string steamId, string name )
	{
		into.DeleteChildren( true );
		if ( head.Restrictions.Count == 0 )
		{
			SuperuserPlayerProfile.Quiet( into, SuperuserLocale.Text( "No ban or gag in force." ) );
			return;
		}
		var now = System.DateTime.UtcNow.Ticks;
		for ( int i = 0; i < head.Restrictions.Count && i < MostRestrictions; i++ )
			RestrictionRow( into, head, head.Restrictions[i], steamId, name, now );
	}

	static void RestrictionRow( Sandbox.UI.Panel into, SuperuserMenuProfile head, SuperuserMenuRecord record, string steamId, string name, long now )
	{
		var ban = record.Kind == "ban";
		var row = into.AddChild<Sandbox.UI.Panel>( "player-restriction" );
		var kind = row.AddChild( new Sandbox.UI.Label( SuperuserPlayersText.KindName( record.Kind ) ) );
		kind.AddClass( "player-kind" );
		kind.AddClass( ban ? "error" : "warn" );
		if ( ban && record.Ip )
		{
			var ip = row.AddChild( new Sandbox.UI.Label( "IP" ) );
			ip.AddClass( "player-restriction-ip" );
			ip.Tooltip = "IP ban: also keeps out players joining from their network address.";
		}
		if ( record.ShortId != "" )
		{
			var id = row.AddChild( new Sandbox.UI.Label( "#" + record.ShortId ) );
			id.AddClass( "player-restriction-id" );
			id.Tooltip = "Punishment ID: " + record.Id;
		}
		var left = row.AddChild( new Sandbox.UI.Label( SuperuserPlayersText.Left( record.ExpiresTicks, now ) ) );
		left.AddClass( "player-left" );
		left.Tooltip = record.ExpiresTicks > 0 ? "Ends " + SuperuserPlayersText.Utc( record.ExpiresTicks ) : "Permanent";
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( record.Reason ) ) ).AddClass( "player-restriction-reason" );
		var by = ActorTag( row, record.ActorSteamId, record.ActorName );
		by.Tooltip = SuperuserPlayersText.Utc( record.CreatedTicks );
		var lift = ban ? "unban" : "ungag";
		if ( !head.Actions.Contains( lift ) ) return;
		var targetId = steamId;
		var targetName = name;
		System.Action run = () =>
		{
			var done = (ban ? "Unbanned " : "Ungagged ") + targetName;
			SuperuserMenuSections.Change( row, lift + " " + targetId, done, "" );
		};
		var button = row.AddChild( new SuperuserButton( SuperuserLocale.Text( "Lift" ), "ghost", run ) );
		button.Tooltip = SuperuserPlayersText.ActionHint( lift ) + "\n/" + lift + " " + targetId;
	}

	void History( SuperuserMenuPage page )
	{
		var now = System.DateTime.UtcNow.Ticks;
		var count = 0;
		if ( page.Query.Page == 0 ) _recentHistory.Clear();
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var record = page.Items[i] as SuperuserMenuRecord;
			if ( record is null ) continue;
			if ( page.Query.Page == 0 ) _recentHistory.Add( record );
			if ( count >= _rows.Count ) _rows.Add( NewRow() );
			Row( _rows[count], record, now );
			count++;
		}
		while ( _rows.Count > count ) _rows.RemoveAt( _rows.Count - 1 );
		_table.SetRows( _rows );
		_table.SetClass( "hidden", count == 0 );
		var loaded = HistoryLoaded;
		if ( loaded is not null ) loaded.Invoke();
	}

	static SuperuserTableRow NewRow()
	{
		var row = new SuperuserTableRow();
		for ( int c = 0; c < HistoryColumns; c++ )
		{
			row.Cells.Add( "" );
			row.SortKeys.Add( null );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}
		return row;
	}

	static void Row( SuperuserTableRow row, SuperuserMenuRecord record, long now )
	{
		row.Key = record.Id;
		row.Cells[0] = record.ShortId != "" ? "#" + record.ShortId : "";
		row.Tips[0] = record.Id != "" ? "Punishment ID: " + record.Id : "";
		row.Cells[1] = SuperuserPlayersText.KindName( record.Kind ) + (record.Ip ? " (IP)" : "");
		var tone = SuperuserPlayersText.KindTone( record.Kind );
		row.Tones[1] = tone == "red" ? "error" : tone == "amber" ? "warn" : "";
		row.Tips[1] = KindTip( record );
		row.Cells[2] = SuperuserMenuTime.Ago( record.CreatedTicks );
		row.Tips[2] = SuperuserPlayersText.Utc( record.CreatedTicks );
		row.Cells[3] = Length( record, now );
		row.Tones[3] = record.State == "active" || record.Kind == "kick" ? "warn" : "muted";
		row.Tips[3] = LengthTip( record );
		var edited = record.Edits is not null && record.Edits.Count > 0;
		row.Cells[4] = edited ? record.Reason + " (edited)" : record.Reason;
		row.Tips[4] = ReasonTip( record );
		row.Cells[5] = record.ActorName;
		row.SteamIds[5] = record.ActorSteamId;
	}

	static string Length( SuperuserMenuRecord record, long now )
	{
		if ( record.Kind == "kick" ) return SuperuserLocale.Text( "Intent only" );
		var revoked = record.State == "revoked" || record.State == "lifted";
		if ( record.Kind == "warn" ) return revoked ? SuperuserLocale.Text( "Revoked" ) : record.Points > 1 ? record.Points + " points" : "";
		if ( record.Kind != "ban" && record.Kind != "gag" ) return "";
		if ( revoked ) return SuperuserLocale.Text( "Revoked" );
		if ( record.State == "expired" ) return SuperuserLocale.Text( "Expired" );
		return SuperuserPlayersText.Left( record.ExpiresTicks, now );
	}

	static string KindTip( SuperuserMenuRecord record )
	{
		if ( record.Ip && record.Policy ) return "IP ban made by the warning policy.";
		if ( record.Ip ) return "IP ban: also keeps out players joining from their network address.";
		if ( record.Policy ) return "Made by the warning policy.";
		return "";
	}

	static string LengthTip( SuperuserMenuRecord record )
	{
		if ( record.Kind == "kick" ) return "Kick intent; its outcome is in the logs.";
		if ( record.ExpiresTicks <= 0 ) return "";
		return (record.State == "expired" ? "Ended " : "Ends ") + SuperuserPlayersText.Utc( record.ExpiresTicks );
	}

	static string ReasonTip( SuperuserMenuRecord record )
	{
		var edits = record.Edits;
		if ( edits is null || edits.Count == 0 ) return record.Reason;
		var lines = new List<string> { record.Reason };
		for ( int i = 0; i < edits.Count && i < SuperuserModerationRecord.MaximumEdits; i++ )
			lines.Add( SuperuserModerationMenu.FormatEdit( edits[i].Field, edits[i].From, edits[i].To, edits[i].ActorName ) );
		return string.Join( "\n", lines );
	}

	void Notes( SuperuserMenuPage page )
	{
		var into = _notes.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var note = page.Items[i] as SuperuserMenuRecord;
			if ( note is not null ) NoteRow( into, note );
		}
	}

	void NoteRow( Sandbox.UI.Panel into, SuperuserMenuRecord note )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-note-card" );
		var main = row.AddChild<Sandbox.UI.Panel>( "player-note-main" );
		main.AddChild( new Sandbox.UI.Label( note.Reason ) ).AddClass( "player-note-text" );
		var by = ActorTag( main, note.ActorSteamId, note.ActorName + ", " + SuperuserMenuTime.Ago( note.CreatedTicks ) );
		by.Tooltip = SuperuserPlayersText.Utc( note.CreatedTicks );
		if ( !_canNote || string.IsNullOrEmpty( note.Id ) ) return;
		var noteId = note.Id;
		System.Action remove = () => { DeleteNote( noteId ); };
		var del = row.AddChild( new SuperuserIconButton( "delete", SuperuserLocale.Text( "Delete note" ) + "\n/unnote <steamid> <id>", "", remove ) );
		del.AddClass( "player-note-delete" );
	}

	static Sandbox.UI.Panel ActorTag( Sandbox.UI.Panel row, string steamId, string words )
	{
		var by = row.AddChild<Sandbox.UI.Panel>( "player-by" );
		by.AddChild( new SuperuserAvatar() ).Show( steamId );
		SuperuserText.Clip( by.AddChild( new Sandbox.UI.Label( words ) ) ).AddClass( "player-by-words" );
		return by;
	}

	bool NoteKey( string button )
	{
		if ( button != "enter" && button != "pad_enter" ) return false;
		AddNote();
		return true;
	}

	void AddNote()
	{
		var text = (_note.Text ?? "").Trim();
		if ( text == "" || _steamId == "" ) return;
		var request = SuperuserMenuSections.Change( this, "note " + _steamId + " " + SuperuserMenuLines.Clean( text ), "", "" );
		if ( request != 0 ) _note.Text = "";
	}

	void DeleteNote( string noteId )
	{
		if ( string.IsNullOrEmpty( noteId ) || _steamId == "" ) return;
		SuperuserMenuSections.Change( this, "unnote " + _steamId + " " + SuperuserMenuLines.Clean( noteId ), "", "" );
	}
}

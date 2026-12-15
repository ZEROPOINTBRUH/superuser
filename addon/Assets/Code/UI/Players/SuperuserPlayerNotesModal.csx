/// <summary>
/// A modal showing all active staff notes for a player, opened from the Notes icon next to their name on the profile
/// header: lists notes 20 a page with author avatar, timestamp and a one-click Delete button (<c>/unnote</c>), plus an
/// inline field to add a new note when the admin holds <c>admin.players.note</c>.
/// </summary>
public sealed class SuperuserPlayerNotesModal : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Players/SuperuserPlayers.scss";
	const int MostNote = 256;

	SuperuserMenuData _data;
	SuperuserPlayerList _list;
	Sandbox.UI.Panel _addRow;
	SuperuserTextField _input;
	string _steamId;
	bool _canEdit;
	int _version = -1;

	public static void Open( Sandbox.UI.Panel anyPanel, string steamId, string name, bool canEdit )
	{
		if ( anyPanel is null || string.IsNullOrEmpty( steamId ) ) return;
		var who = string.IsNullOrEmpty( name ) ? steamId : name;
		var modal = SuperuserModal.Open( anyPanel, "m", SuperuserLocale.Text( "Staff notes" ), who );
		modal.StyleSheet.Load( StyleSheetPath );
		var view = modal.Body.AddChild( new SuperuserPlayerNotesModal( SuperuserMenuSections.Data( anyPanel ), steamId, canEdit ) );
		System.Action close = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Close" ), "secondary", close );
		if ( canEdit ) view.FocusInput();
	}

	SuperuserPlayerNotesModal( SuperuserMenuData data, string steamId, bool canEdit )
	{
		_data = data;
		_steamId = steamId ?? "";
		_canEdit = canEdit;
		AddClass( "player-notes-modal" );
		_list = AddChild( new SuperuserPlayerList( "notes", SuperuserLocale.Text( "No staff notes on this player yet." ) ) );
		System.Action<SuperuserMenuPage> filled = Fill;
		_list.Filled = filled;
		_list.Show( _steamId );
		if ( _canEdit ) BuildAdd();
	}

	void BuildAdd()
	{
		_addRow = AddChild<Sandbox.UI.Panel>( "player-note-row" );
		_input = _addRow.AddChild( new SuperuserTextField() );
		_input.AddClass( "superuser-field" );
		_input.AddClass( "player-note" );
		_input.Placeholder = SuperuserLocale.Text( "Add a private staff note (Enter to save)" );
		_input.MaxLength = MostNote;
		System.Func<string, bool> keys = Key;
		_input.Keys = keys;
		System.Action add = AddNote;
		var button = _addRow.AddChild( new SuperuserButton( SuperuserLocale.Text( "Add note" ), "primary", add ) );
		button.Tooltip = SuperuserPlayersText.ActionHint( "note" ) + "\n/note <steamid> <text>";
	}

	void FocusInput()
	{
		if ( _input is not null ) _input.Focus();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _data is null ) return;
		var version = _data.Version();
		if ( version == _version ) return;
		_version = version;
		_list.Refresh( _data, true );
	}

	void Fill( SuperuserMenuPage page )
	{
		var into = _list.Rows;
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
		var by = main.AddChild<Sandbox.UI.Panel>( "player-by" );
		by.AddChild( new SuperuserAvatar() ).Show( note.ActorSteamId );
		var who = note.ActorName + ", " + SuperuserMenuTime.Ago( note.CreatedTicks );
		SuperuserText.Clip( by.AddChild( new Sandbox.UI.Label( who ) ) ).AddClass( "player-by-words" );
		by.Tooltip = SuperuserPlayersText.Utc( note.CreatedTicks );
		if ( !_canEdit || string.IsNullOrEmpty( note.Id ) ) return;
		var noteId = note.Id;
		System.Action remove = () => { DeleteNote( noteId ); };
		var del = row.AddChild( new SuperuserIconButton( "delete", SuperuserLocale.Text( "Delete note" ) + "\n/unnote <steamid> <id>", "", remove ) );
		del.AddClass( "player-note-delete" );
	}

	bool Key( string button )
	{
		if ( button != "enter" && button != "pad_enter" ) return false;
		AddNote();
		return true;
	}

	void AddNote()
	{
		if ( _input is null ) return;
		var text = (_input.Text ?? "").Trim();
		if ( text == "" ) return;
		var request = SuperuserMenuSections.Change( this, "note " + _steamId + " " + SuperuserMenuLines.Clean( text ), "", "" );
		if ( request != 0 ) _input.Text = "";
	}

	void DeleteNote( string noteId )
	{
		if ( string.IsNullOrEmpty( noteId ) ) return;
		SuperuserMenuSections.Change( this, "unnote " + _steamId + " " + SuperuserMenuLines.Clean( noteId ), "", "" );
	}
}

/// <summary>
/// Players: a search over who is online (name or Steam ID, matched on the host; a full 17-digit Steam ID opens that
/// player directly, online or not), a table of them 20 a page (avatar and name, rank with its prefix, Steam ID, state
/// icons, warnings, ping, time online) and, one click away, who left lately and everyone offline the server has seen
/// (last seen first, searched by any name they used), for actions on someone no longer here.
/// Ctrl+F searches, Up and Down move through the page, Enter or a double-click opens the player's profile in place
/// (Escape comes back to the list) and the profile pops out into its own window from its header. A right-click on a row
/// offers only what this admin may do to that player. The host sends one page per ask; the table changes only when
/// that page's answer moves; the times tick twice a minute.
/// </summary>
public sealed class SuperuserPlayersSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Players/SuperuserPlayers.scss";
	const string ModeKey = "players/mode";
	const float TickSeconds = 30f;
	const float SearchSeconds = 0.25f;
	const int MostWindows = 4;

	Sandbox.UI.Panel _body;
	SuperuserMenuData _data;
	Sandbox.UI.Panel _list;
	SuperuserTextField _search;
	Sandbox.UI.Label _searchHint;
	SuperuserSegmented _mode;
	Sandbox.UI.Label _onlineCount;
	Sandbox.UI.Label _recentCount;
	Sandbox.UI.Label _seenCount;
	SuperuserTable _online;
	SuperuserTable _recent;
	SuperuserTable _seen;
	SuperuserPager _pager;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	SuperuserMenuPage _page;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<SuperuserMenuPlayer> _shown = new List<SuperuserMenuPlayer>();
	List<string> _states = new List<string>();
	SuperuserPlayerProfile _profile;
	// The profiles popped out into windows, with their windows
	List<SuperuserPlayerProfile> _windows = new List<SuperuserPlayerProfile>();
	List<SuperuserWindow> _frames = new List<SuperuserWindow>();
	string _typed = "";
	float _typedAt = -1f;
	int _shownVersion = -1;
	int _shownStamp = -1;
	float _tickedAt = -100f;

	public override string Id() => "players";
	public override string Title() => SuperuserLocale.Text( "Players" );
	public override string Permission() => string.Join( "|", SuperuserPermissions.PlayerViewers() );
	public override string Icon() => "person";
	public override int Order() => 10;
	public override float PopWidth() => 880f;
	public override float PopHeight() => 600f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( StyleSheetPath );
		body.AddClass( "players" );
		_list = body.AddChild<Sandbox.UI.Panel>( "players-list" );
		BuildBar( _list );
		_searchHint = _list.AddChild( new Sandbox.UI.Label( "" ) );
		_searchHint.AddClass( "players-search-hint" );
		_searchHint.AddClass( "hidden" );
		_online = Table( "Online", 88f, "Nobody is online" );
		_recent = Table( "Left", 100f, "Nobody left lately" );
		_seen = Table( "Last seen", 100f, "Nobody offline yet" );
		_pager = _list.AddChild( new SuperuserPager() );
		System.Action<int> turned = page => { Turn( page ); };
		_pager.Changed = turned;
		_profile = new SuperuserPlayerProfile( false );
		System.Action back = () => { ShowList(); };
		_profile.BackTo = back;
		System.Action popOut = () =>
		{
			OpenWindow( _body, _profile.SteamId );
			ShowList();
		};
		_profile.PopOutTo = popOut;
		System.Action<string> open = Open;
		_profile.OpenOther = open;
		ShowMode( SuperuserUiMemory.Get( ModeKey, "players" ) );
	}

	void BuildBar( Sandbox.UI.Panel parent )
	{
		var bar = parent.AddChild<Sandbox.UI.Panel>( "players-bar" );
		var well = bar.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		well.AddClass( "players-search" );
		SuperuserIcons.Add( well, "search" );
		_search = well.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-search" );
		_search.Placeholder = SuperuserLocale.Text( "Name or Steam ID" );
		_search.MaxLength = SuperuserMenuQuery.MostSearch;
		well.Tooltip = SuperuserLocale.Text( "Search by name or Steam ID (Ctrl+F). A full Steam ID opens that player, online or not." );
		System.Func<string, bool> keys = SearchKey;
		_search.Keys = keys;
		_mode = bar.AddChild( new SuperuserSegmented() );
		_mode.AddClass( "players-mode" );
		_onlineCount = Count( _mode.Add( "players", SuperuserLocale.Text( "Online" ), "", SuperuserLocale.Text( "Players on the server now" ) ) );
		_seenCount = Count( _mode.Add( "seen", SuperuserLocale.Text( "Offline" ), "", SuperuserLocale.Text( "Everyone who has played here and isn't online now: ban, warn or note them by Steam ID" ) ) );
		_recentCount = Count( _mode.Add( "recent", SuperuserLocale.Text( "Recently left" ), "", SuperuserLocale.Text( "Players who left lately: ban, warn or note them by Steam ID" ) ) );
		System.Action<string> picked = mode => { ShowMode( mode ); };
		_mode.Changed = picked;
	}

	static Sandbox.UI.Label Count( Sandbox.UI.Panel cell )
	{
		var label = cell.AddChild( new Sandbox.UI.Label( "" ) );
		label.AddClass( "players-count" );
		return label;
	}

	// The online and recent tables share their columns but the last; the host orders them (join order, newest left
	// first), so headers don't sort; the table's own pager stays hidden (a page is at most 20)
	SuperuserTable Table( string last, float lastWidth, string empty )
	{
		var table = new SuperuserTable();
		table.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 0f, false );
		table.AddColumn( SuperuserLocale.Text( "Rank" ), 130f, false, false );
		table.AddColumn( SuperuserLocale.Text( "Steam ID" ), 150f, false, false );
		table.AddIconColumn( SuperuserLocale.Text( "State" ), 72f, false );
		table.AddColumn( SuperuserLocale.Text( "Warnings" ), 80f, false, true );
		if ( last == "Online" ) table.AddColumn( SuperuserLocale.Text( "Ping" ), 52f, false, true );
		table.AddColumn( SuperuserLocale.Text( last ), lastWidth, false, true );
		table.SetQuiet( last == "Online" ? 6 : 5 );
		table.Empty = SuperuserLocale.Text( empty );
		System.Action<string> menu = key => { RowMenu( key ); };
		table.RowMenu = menu;
		System.Action<string> activated = key => { Open( key ); };
		table.RowActivated = activated;
		return table;
	}

	void ShowMode( string mode )
	{
		var list = mode == "recent" || mode == "seen" ? mode : "players";
		_mode.Set( list, false );
		SuperuserUiMemory.Set( ModeKey, list );
		_online.Parent = null;
		_recent.Parent = null;
		_seen.Parent = null;
		_query.List = list;
		Current().Parent = _list;
		_list.SetChildIndex( _pager, _list.ChildrenCount - 1 );
		_query.Page = 0;
		_shownStamp = -1;
		_shownVersion = -1;
	}

	SuperuserTable Current() => _query.List == "recent" ? _recent : _query.List == "seen" ? _seen : _online;

	void Turn( int page )
	{
		_query.Page = page;
		_shownVersion = -1;
	}

	public override void Shown()
	{
		_shownVersion = -1;
		_shownStamp = -1;
		_tickedAt = -100f;
	}

	public override void Update()
	{
		if ( _body is null || _list.Parent is null ) return;
		if ( _data is null ) _data = SuperuserMenuSections.Data( _body );
		Typing();
		var version = _data.Version();
		var tick = RealTime.Now - _tickedAt >= TickSeconds;
		if ( version != _shownVersion || tick )
		{
			_shownVersion = version;
			Ask( tick );
		}
		if ( SuperuserMenuSections.MenuOpen( _body ) ) Keys();
	}

	// The page asked for now (kept pages come back at once; a stale one is fetched again); the rows change when its answer moved
	void Ask( bool tick )
	{
		_page = _data.Page( _query );
		_onlineCount.Text = _data.Players().Count.ToString();
		if ( _page is null || _page.State == "pending" && _shownStamp < 0 ) return;
		if ( _page.Stamp == _shownStamp && !tick ) return;
		if ( tick ) _tickedAt = RealTime.Now;
		_shownStamp = _page.Stamp;
		if ( _query.List == "recent" ) _recentCount.Text = _page.Count.ToString();
		if ( _query.List == "seen" && _query.Search == "" ) _seenCount.Text = _page.Count.ToString();
		Current().Empty = _page.State == "failed" ? _page.Problem : _query.Search != "" ? SuperuserLocale.Format( "Nobody matches \"{0}\"", _query.Search, null, null ) : SuperuserLocale.Text( EmptyText() );
		Fill();
		_pager.Set( _page.Query.Page, Math.Max( 1, _page.Pages ) );
	}

	string EmptyText() => _query.List == "recent" ? "Nobody left lately" : _query.List == "seen" ? "Nobody offline yet" : "Nobody is online";

	// The search goes to the host a quarter second after the last key
	void Typing()
	{
		var text = _search.Text ?? "";
		if ( text != _typed )
		{
			_typed = text;
			_typedAt = RealTime.Now;
			var id = SuperuserSteamIdText.Find( text );
			_searchHint.Text = id == "" ? "" : "Press Enter to open " + id + ", online or not.";
			_searchHint.SetClass( "hidden", id == "" );
		}
		if ( _typedAt < 0f || RealTime.Now - _typedAt < SearchSeconds ) return;
		_typedAt = -1f;
		_query.Search = text.Trim();
		_query.Page = 0;
		_shownVersion = -1;
	}

	// Ctrl+F, Up, Down and Enter while the game has the keyboard (a focused field keeps its own) and no popup is open
	void Keys()
	{
		if ( SuperuserLayer.AnyOpen( SuperuserLayer.Host( _body ) ) ) return;
		var ctrl = Input.Keyboard.Down( "ctrl" ) || Input.Keyboard.Down( "lctrl" ) || Input.Keyboard.Down( "rctrl" );
		if ( ctrl && Input.Keyboard.Pressed( "f" ) ) _search.Focus();
		else if ( Input.Keyboard.Pressed( "up" ) ) Current().Key( "up" );
		else if ( Input.Keyboard.Pressed( "down" ) ) Current().Key( "down" );
		else if ( Input.Keyboard.Pressed( "enter" ) && Current().Selected != "" ) Open( Current().Selected );
	}

	// The search field's own keys: Up and Down move through the page, Enter opens a typed Steam ID or the selected player
	bool SearchKey( string button )
	{
		if ( button == "up" || button == "down" ) return Current().Key( button );
		if ( button != "enter" ) return false;
		var id = SuperuserSteamIdText.Find( _search.Text );
		if ( id != "" ) Open( id );
		else if ( Current().Selected != "" ) Open( Current().Selected );
		return true;
	}

	// One table row per player on the page, kept and reused (cells set in place)
	void Fill()
	{
		var recent = _query.List != "players";
		_shown.Clear();
		var items = _page.Items;
		for ( int i = 0; i < items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var player = items[i] as SuperuserMenuPlayer;
			if ( player is not null ) _shown.Add( player );
		}
		while ( _rows.Count > _shown.Count ) _rows.RemoveAt( _rows.Count - 1 );
		var now = System.DateTime.UtcNow.Ticks;
		for ( int i = 0; i < _shown.Count; i++ )
		{
			if ( i >= _rows.Count ) _rows.Add( NewRow() );
			Row( _rows[i], _shown[i], recent, now );
		}
		Current().SetRows( _rows );
	}

	static SuperuserTableRow NewRow()
	{
		var row = new SuperuserTableRow();
		for ( int c = 0; c < 7; c++ )
		{
			row.Cells.Add( "" );
			row.SortKeys.Add( null );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}
		return row;
	}

	void Row( SuperuserTableRow row, SuperuserMenuPlayer player, bool recent, long now )
	{
		row.Key = player.SteamId;
		row.Cells[0] = player.Name;
		row.SteamIds[0] = player.SteamId;
		row.Cells[1] = SuperuserPlayersText.Rank( player.Prefix, player.RankTitle, player.RankEndsTicks, now );
		row.Tips[1] = SuperuserPlayersText.RankTip( player.RankEndsTicks );
		row.Cells[2] = player.SteamId;
		SuperuserPlayersText.States( _states, player, false, now );
		row.Cells[3] = _states[0];
		row.Tones[3] = _states[1];
		row.Tips[3] = _states[2];
		row.Cells[4] = player.Warnings >= 0 ? player.Warnings.ToString() : "";
		row.Tones[4] = player.Warnings > 0 ? "warn" : "muted";
		row.Tips[4] = player.Warnings < 0 ? "" : player.Warnings == 1 ? "1 warning on record" : player.Warnings + " warnings on record";
		if ( recent )
		{
			row.Cells[5] = SuperuserMenuTime.Ago( player.LeftTicks );
			row.Tips[5] = SuperuserPlayersText.Utc( player.LeftTicks );
			return;
		}
		row.Cells[5] = player.Ping.ToString();
		row.Cells[6] = SuperuserMenuTime.Since( player.JoinedTicks );
		row.Tips[6] = "Joined " + SuperuserPlayersText.Utc( player.JoinedTicks );
	}

	SuperuserMenuPlayer Find( string steamId )
	{
		for ( int i = 0; i < _shown.Count; i++ )
			if ( _shown[i].SteamId == steamId ) return _shown[i];
		return null;
	}

	void RowMenu( string steamId )
	{
		var player = Find( steamId );
		if ( player is null ) return;
		var menu = SuperuserContextMenu.OpenAt( _body, Mouse.Position );
		System.Action<string> arm = action => { Arm( steamId, action ); };
		System.Action<string> open = Open;
		SuperuserPlayerMenu.Fill( menu, _body, player, arm, open );
	}

	// A right-click action that needs a reason (or a confirm): the profile opens with it armed and the reason field focused
	void Arm( string steamId, string action )
	{
		Open( steamId );
		_profile.Arm( action );
	}

	/// <summary>Shows the player with Steam ID <paramref name="key"/> (online or not) in place; "" shows the list.</summary>
	public override void Open( string key )
	{
		if ( _body is null ) return;
		var trimmed = (key ?? "").Trim();
		var id = SuperuserSteamIdText.Find( trimmed );
		if ( id == "" && trimmed.Length == 17 && SuperuserSteamId.IsValid( trimmed ) ) id = trimmed;
		if ( id == "" )
		{
			ShowList();
			return;
		}
		_profile.Show( id );
		_list.Parent = null;
		_profile.Parent = _body;
		SuperuserMotion.FadeIn( _profile );
	}

	void ShowList()
	{
		if ( _profile.Parent is null ) return;
		_profile.Show( "" );
		_profile.Parent = null;
		_list.Parent = _body;
		_shownVersion = -1;
		SuperuserMotion.FadeIn( _list );
	}

	/// <summary>Escape: an armed action is put down, then a profile goes back to the list, then a search is cleared.</summary>
	public override bool Back()
	{
		if ( _body is null ) return false;
		if ( _profile.Parent is not null )
		{
			if ( _profile.Back() ) return true;
			ShowList();
			return true;
		}
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}

	// All sections share the same four profile windows, even before the Players list has been built.
	public void OpenWindow( Sandbox.UI.Panel from, string steamId )
	{
		var root = SuperuserMenuSections.Root( from );
		if ( root is null || string.IsNullOrEmpty( steamId ) ) return;
		for ( int i = _windows.Count - 1; i >= 0; i-- )
		{
			if ( !_frames[i].IsValid() ) Drop( i );
			else if ( _windows[i].SteamId == steamId )
			{
				if ( _frames[i].IsMinimised ) _frames[i].ToggleMinimised();
				root.SetChildIndex( _frames[i], root.ChildrenCount - 1 );
				return;
			}
		}
		if ( _windows.Count >= MostWindows ) CloseWindow( _windows[0].Key );
		var window = new SuperuserWindow( "Player", "superuser/windows/player.json", 420f, 320f, 560f, 640f, true );
		window.AddClass( "players-window" );
		window.Body.AddClass( "flush" );
		var view = window.Body.AddChild( new SuperuserPlayerProfile( true ) );
		System.Action<string> open = id => { root.Go( "players", id ); };
		view.OpenOther = open;
		var key = view.Key;
		System.Action close = () => { CloseWindow( key ); };
		window.AddClose( close );
		_windows.Add( view );
		_frames.Add( window );
		root.Adopt( window );
		view.Show( steamId );
	}

	void CloseWindow( int key )
	{
		for ( int i = 0; i < _windows.Count; i++ )
		{
			if ( _windows[i].Key != key ) continue;
			var view = _windows[i];
			var window = _frames[i];
			Drop( i );
			view.Show( "" );
			if ( window.IsValid() ) window.Delete( true );
			return;
		}
	}

	void Drop( int at )
	{
		_windows.RemoveAt( at );
		_frames.RemoveAt( at );
	}
}

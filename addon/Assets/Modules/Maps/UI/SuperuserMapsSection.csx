/// <summary>
/// Server: the Maps page, for staff with playercommands.map while the Maps module runs. On top the map being played with
/// Restart and the map change under way; under it three lists of 20 a page: Browse (sbox.game's maps, searched and
/// sorted on this machine, a request a page), Favourites (the server's, kept by owners) and Recent (the last maps the
/// server loaded); beside them the picked map's details. Changing asks first (thumbnail, title, an optional countdown),
/// then the host checks the map and runs /map or /restart as this admin. Requests wait for typing to pause, answers to
/// anything but the latest are dropped, and everything fetched is let go when the page closes.
/// </summary>
public sealed class SuperuserMapsSection : SuperuserMenuSection
{
	public const string StyleSheetPath = "/Modules/Maps/UI/SuperuserMaps.scss";
	const float TypingSeconds = 0.35f;
	const float AskSeconds = 3f;
	const float FindSeconds = 1f;
	const float RefusalSeconds = 10f;
	const int MostRevealsAFrame = 2;

	Sandbox.UI.Panel _body;
	SuperuserMapsCurrent _current;
	SuperuserButton _performance;
	SuperuserSegmented _tabs;
	SuperuserSegmented _sort;
	SuperuserTextField _search;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _state;
	Sandbox.UI.Label _stateText;
	SuperuserButton _retry;
	SuperuserPager _pager;
	SuperuserMapsDetail _detail;
	List<SuperuserMapsRow> _rows = new List<SuperuserMapsRow>();
	SuperuserMapsBrowser _browser = new SuperuserMapsBrowser();
	SuperuserMapsLookup _lookup = new SuperuserMapsLookup();
	SuperuserMapsNet _net;
	float _foundAt = -100f;
	float _askedAt = -100f;
	string _typed = "";
	float _typedAt;
	bool _typing;
	string _selected = "";
	string _countdown = "0";
	int _localPage;
	int _shownBrowser = -1;
	int _shownSeen = -1;
	int _shownLookup = -1;
	int _shownData = -1;
	int _shownRefusals;
	SuperuserMapsSeen _refusalsOf;
	string _refusal = "";
	float _refusedAt;
	bool _revealing;

	public override string Id() => "server";
	public override string Title() => SuperuserLocale.Text( "Server" );
	public override string Icon() => "frame";
	public override int Order() => 45;
	public override string Permission() => SuperuserMapsModule.ChangePermission;
	public override string Module() => "maps";
	public override float PopWidth() => 880f;
	public override float PopHeight() => 640f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "maps" );
		body.StyleSheet.Load( StyleSheetPath );
		var header = body.AddChild<Sandbox.UI.Panel>( "maps-header" );
		header.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Maps" ) ) ).AddClass( "maps-heading" );
		System.Action monitor = () => { SuperuserMenuSections.Go( _body, "performance", "" ); };
		_performance = header.AddChild( new SuperuserButton( SuperuserLocale.Text( "Performance" ), "secondary", monitor ) );
		_performance.AddClass( "hidden" );
		System.Action restart = () => { Confirm( true ); };
		System.Action cancel = Cancel;
		_current = body.AddChild( new SuperuserMapsCurrent( restart, cancel ) );
		BuildTools( body );
		var columns = body.AddChild<Sandbox.UI.Panel>( "maps-columns" );
		var main = columns.AddChild<Sandbox.UI.Panel>( "maps-main" );
		_list = main.AddChild<Sandbox.UI.Panel>( "maps-list" );
		for ( int i = 0; i < SuperuserMapsBrowser.PageSize; i++ ) _rows.Add( Row( _list.AddChild( new SuperuserMapsRow() ) ) );
		_state = main.AddChild<Sandbox.UI.Panel>( "maps-state" );
		_stateText = _state.AddChild( new Sandbox.UI.Label( "" ) );
		_stateText.AddClass( "maps-quiet" );
		System.Action retry = Retry;
		_retry = _state.AddChild( new SuperuserButton( SuperuserLocale.Text( "Retry" ), "secondary", retry ) );
		_pager = main.AddChild( new SuperuserPager() );
		System.Action<int> turned = Turned;
		_pager.Changed = turned;
		System.Action change = () => { Confirm( false ); };
		System.Action favourite = ToggleFavourite;
		_detail = columns.AddChild( new SuperuserMapsDetail( change, favourite ) );
	}

	void BuildTools( Sandbox.UI.Panel body )
	{
		var tools = body.AddChild<Sandbox.UI.Panel>( "maps-tools" );
		_tabs = tools.AddChild( new SuperuserSegmented() );
		_tabs.AddClass( "tabs" );
		_tabs.AddClass( "maps-tabs" );
		_tabs.Add( "browse", SuperuserLocale.Text( "Browse" ), "", SuperuserLocale.Text( "sbox.game's maps" ) );
		_tabs.Add( "favourites", SuperuserLocale.Text( "Favourites" ), "", SuperuserLocale.Text( "The server's favourite maps" ) );
		_tabs.Add( "recent", SuperuserLocale.Text( "Recent" ), "", SuperuserLocale.Text( "The last maps the server loaded" ) );
		_tabs.Set( "browse", false );
		System.Action<string> tab = Tab;
		_tabs.Changed = tab;
		_search = tools.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-field" );
		_search.AddClass( "maps-search" );
		_search.Placeholder = SuperuserLocale.Text( "Search sbox.game's maps" );
		_search.MaxLength = 64;
		_sort = tools.AddChild( new SuperuserSegmented() );
		_sort.AddClass( "maps-sort" );
		_sort.Add( "popular", SuperuserLocale.Text( "Popular" ), "", SuperuserLocale.Text( "The most played first" ) );
		_sort.Add( "newest", SuperuserLocale.Text( "Newest" ), "", SuperuserLocale.Text( "The latest published first" ) );
		_sort.Add( "trending", SuperuserLocale.Text( "Trending" ), "", SuperuserLocale.Text( "Rising now" ) );
		_sort.Set( "popular", false );
		System.Action<string> sorted = Sorted;
		_sort.Changed = sorted;
	}

	SuperuserMapsRow Row( SuperuserMapsRow row )
	{
		System.Action pick = () => { Pick( row.Ident ); };
		System.Action open = () =>
		{
			Pick( row.Ident );
			Confirm( false );
		};
		row.AddEventListener( "onclick", pick );
		row.AddEventListener( "ondoubleclick", open );
		row.Show( null, false, "" );
		return row;
	}

	public override void Shown()
	{
		_shownBrowser = -1;
		_shownSeen = -1;
		_shownLookup = -1;
		_shownData = -1;
		_askedAt = -100f;
	}

	public override void Hidden()
	{
		_browser.Drop();
		_lookup.Drop();
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].Forget();
		if ( _detail is not null ) _detail.Forget();
		if ( _current is not null ) _current.Forget();
		_selected = "";
		_refusalsOf = null;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var net = Net();
		var seen = net is null ? null : net.Seen;
		Ask( net, seen );
		Typing();
		if ( _browser.State == "idle" && _tabs.Value == "browse" ) _browser.Show( Query(), _browser.Page );
		_browser.Update();
		_lookup.Update();
		var data = SuperuserMenuSections.Data( _body );
		if ( _browser.Version != _shownBrowser || (seen is null ? -1 : seen.Version) != _shownSeen || _lookup.Version != _shownLookup || data.Version() != _shownData )
		{
			_shownBrowser = _browser.Version;
			_shownSeen = seen is null ? -1 : seen.Version;
			_shownLookup = _lookup.Version;
			_shownData = data.Version();
			var root = SuperuserMenuSections.Root( _body );
			if ( root is not null ) _performance.SetClass( "hidden", !root.Slots.Any( slot => slot.Id == "performance" && slot.Allowed ) );
			Refused( seen );
			Fill( net, seen, data );
			_current.Status( seen, _refusal, true );
		}
		else if ( _refusal != "" && RealTime.Now - _refusedAt > RefusalSeconds )
		{
			_refusal = "";
			_current.Status( seen, _refusal, true );
		}
		else _current.Status( seen, _refusal, false );
		if ( _revealing ) Reveal();
	}

	// The Maps object on this machine, looked for once a second while it isn't there
	SuperuserMapsNet Net()
	{
		if ( _net is not null && _net.IsValid() && !_net.GameObject.IsDestroyed ) return _net;
		_net = null;
		if ( RealTime.Now - _foundAt < FindSeconds ) return null;
		_foundAt = RealTime.Now;
		_net = SuperuserMapsNet.Find( Game.ActiveScene );
		return _net;
	}

	// Asks the host for the state once shown, again every few seconds until it answers
	void Ask( SuperuserMapsNet net, SuperuserMapsSeen seen )
	{
		if ( net is null || RealTime.Now - _askedAt < AskSeconds || (seen.Heard && _askedAt > 0f) ) return;
		_askedAt = RealTime.Now;
		net.AskState();
	}

	// A search goes out once typing pauses
	void Typing()
	{
		var text = _search.Text ?? "";
		if ( text != _typed )
		{
			_typed = text;
			_typedAt = RealTime.Now;
			_typing = true;
			return;
		}

		if ( !_typing || RealTime.Now - _typedAt < TypingSeconds ) return;
		_typing = false;
		if ( _tabs.Value == "browse" ) _browser.Show( Query(), 0 );
	}

	string Query() => SuperuserMapsBrowser.QueryFor( _typed, _sort.Value );

	void Tab( string tab )
	{
		_localPage = 0;
		_selected = "";
		_search.SetClass( "hidden", tab != "browse" );
		_sort.SetClass( "hidden", tab != "browse" );
		if ( tab == "browse" ) _browser.Show( Query(), _browser.Page );
		_shownBrowser = -1;
	}

	void Sorted( string order )
	{
		_browser.Show( Query(), 0 );
	}

	void Turned( int page )
	{
		if ( _tabs.Value == "browse" ) _browser.Show( Query(), page );
		else
		{
			_localPage = page;
			_shownBrowser = -1;
		}
	}

	void Retry()
	{
		_browser.Retry();
	}

	void Pick( string ident )
	{
		if ( (ident ?? "") == "" ) return;
		_selected = ident;
		_shownBrowser = -1;
	}

	// ---- What the page shows (on news only)

	void Fill( SuperuserMapsNet net, SuperuserMapsSeen seen, SuperuserMenuData data )
	{
		_current.Show( seen is null || seen.Map == "" ? null : _lookup.Get( seen.Map ) );
		var tab = _tabs.Value;
		if ( tab != "browse" ) _localPage = Math.Min( _localPage, Math.Max( 0, (Count( seen, tab == "favourites" ) - 1) / SuperuserMapsBrowser.PageSize ) );
		var maps = Maps( seen );
		for ( int i = 0; i < _rows.Count; i++ )
		{
			var map = i < maps.Count ? maps[i] : null;
			_rows[i].Show( map, i % 2 == 1, map is null ? "" : "/map " + map.Ident );
			_rows[i].SetClass( "selected", map is not null && map.Ident == _selected );
		}

		_revealing = true;
		var total = tab == "browse" ? _browser.Total : tab == "favourites" ? Count( seen, true ) : Count( seen, false );
		var page = tab == "browse" ? _browser.Page : _localPage;
		_pager.Set( page, (total + SuperuserMapsBrowser.PageSize - 1) / SuperuserMapsBrowser.PageSize );
		ShowState( net, seen, maps.Count );
		ShowDetail( seen, data );
	}

	// The maps of the page shown: a page of sbox.game's, or a page of the server's favourites or recent maps
	List<SuperuserMapsInfo> Maps( SuperuserMapsSeen seen )
	{
		var tab = _tabs.Value;
		if ( tab == "browse" )
		{
			var found = _browser.Shown();
			for ( int i = 0; i < found.Count; i++ ) _lookup.Keep( found[i] );
			return found;
		}

		var maps = new List<SuperuserMapsInfo>();
		if ( seen is null ) return maps;
		var idents = tab == "favourites" ? seen.Favourites() : seen.Recent();
		var first = _localPage * SuperuserMapsBrowser.PageSize;
		for ( int i = first; i < idents.Count && i < first + SuperuserMapsBrowser.PageSize; i++ ) maps.Add( _lookup.Get( idents[i] ) );
		return maps;
	}

	static int Count( SuperuserMapsSeen seen, bool favourites )
	{
		if ( seen is null ) return 0;
		return favourites ? seen.Favourites().Count : seen.Recent().Count;
	}

	void ShowState( SuperuserMapsNet net, SuperuserMapsSeen seen, int shown )
	{
		var tab = _tabs.Value;
		var text = "";
		if ( tab == "browse" )
		{
			var state = _browser.State;
			text = state == "loading" ? SuperuserLocale.Text( "Loading maps" ) : state == "failed" ? SuperuserLocale.Text( "Couldn't reach sbox.game. Check the connection, then try again." ) : state == "ready" && shown == 0 ? SuperuserLocale.Text( "No maps match." ) : "";
		}
		else if ( net is null ) text = SuperuserLocale.Text( "Maps isn't running on the server." );
		else if ( !seen.Heard ) text = SuperuserLocale.Text( "Loading..." );
		else if ( shown == 0 ) text = SuperuserLocale.Text( tab == "favourites" ? "No favourite maps yet." : "No maps loaded yet." );

		_stateText.Text = text;
		_state.SetClass( "hidden", text == "" );
		_state.SetClass( "loading", tab == "browse" && _browser.State == "loading" );
		_retry.SetClass( "hidden", tab != "browse" || _browser.State != "failed" );
	}

	void ShowDetail( SuperuserMapsSeen seen, SuperuserMenuData data )
	{
		var map = _selected == "" ? null : _lookup.Get( _selected );
		var current = map is not null && seen is not null && seen.Map == map.Ident;
		var favourite = map is not null && seen is not null && seen.Favourites().Contains( map.Ident );
		var busy = seen is null || seen.Stage != "";
		_detail.Show( map, current, favourite, busy, data.Has( SuperuserMapsModule.FavouritesPermission ) );
	}

	// Rows whose thumbnail waits load it once they are inside the list's visible box, a few a frame so the images'
	// arrival is spread out
	void Reveal()
	{
		var view = _list.Box.Rect;
		var waiting = false;
		var revealed = 0;
		for ( int i = 0; i < _rows.Count; i++ )
		{
			var row = _rows[i];
			if ( !row.Waiting ) continue;
			var box = row.Box.Rect;
			if ( revealed < MostRevealsAFrame && box.Height > 0f && box.Bottom > view.Top && box.Top < view.Bottom )
			{
				row.Reveal();
				revealed++;
			}
			else waiting = true;
		}

		_revealing = waiting;
	}

	// Each refusal toasts once, while the page shows: those heard while it was hidden, or kept by another Maps object
	// (after a module restart), are taken as seen without a toast
	void Refused( SuperuserMapsSeen seen )
	{
		if ( seen is null || (seen == _refusalsOf && seen.Refusals == _shownRefusals) ) return;
		var fresh = seen == _refusalsOf && seen.Refusal != "";
		_refusalsOf = seen;
		_shownRefusals = seen.Refusals;
		if ( !fresh ) return;
		_refusal = seen.Refusal;
		_refusedAt = RealTime.Now;
		SuperuserToasts.ShowReplacing( _body, "maps", seen.Refusal, "error", "", null );
	}

	// ---- Actions

	void Confirm( bool restart )
	{
		var net = Net();
		var seen = net is null ? null : net.Seen;
		if ( net is null || seen is null || seen.Stage != "" ) return;
		var map = restart ? _lookup.Get( seen.Map ) : _selected == "" ? null : _lookup.Get( _selected );
		if ( map is null || map.Ident == "" ) return;
		restart = restart || map.Ident == seen.Map;
		var ident = map.Ident;
		System.Action<string> confirmed = picked =>
		{
			_countdown = picked;
			_refusal = "";
			var asking = Net();
			if ( asking is not null ) asking.AskChange( restart ? "" : ident, Seconds( picked ) );
		};
		SuperuserMapsConfirm.Open( _body, map, restart, _countdown, seen.Countdown, confirmed );
	}

	static int Seconds( string picked )
	{
		switch ( picked )
		{
			case "10": return 10;
			case "30": return 30;
			case "60": return 60;
		}

		return 0;
	}

	void Cancel()
	{
		var net = Net();
		if ( net is not null ) net.AskCancel();
	}

	void ToggleFavourite()
	{
		var map = _detail.Map;
		if ( map is null || map.Ident == "" ) return;
		var off = _detail.IsFavourite;
		var line = (off ? "unfavouritemap " : "favouritemap ") + map.Ident;
		var undo = (off ? "favouritemap " : "unfavouritemap ") + map.Ident;
		SuperuserMenuSections.Change( _body, line, off ? $"Took {map.Title} off the favourites" : $"Added {map.Title} to the favourites", undo );
	}

	/// <summary>Escape clears the search first, then the picked map.</summary>
	public override bool Back()
	{
		if ( _search is not null && (_search.Text ?? "") != "" )
		{
			_search.Text = "";
			return true;
		}

		if ( _selected == "" ) return false;
		_selected = "";
		_shownBrowser = -1;
		return true;
	}
}

/// <summary>Host-ranked player and model pages. Only the visible page polls or starts thumbnail loads.</summary>
public sealed class SuperuserPerformanceProps
{
	SuperuserMenuQuery _players = new SuperuserMenuQuery { List = "propprotection.owners", Key = "props" };
	SuperuserMenuQuery _models = new SuperuserMenuQuery { List = "propprotection.models" };
	SuperuserMenuQuery _query;
	Sandbox.UI.Panel _table;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _props;
	Sandbox.UI.Panel _awake;
	Sandbox.UI.Panel _spawns;
	Sandbox.UI.Label _empty;
	SuperuserPager _pager;
	SuperuserModal _modal;
	SuperuserButton _clearProps;
	bool _cleanup;
	public bool CanClean => _cleanup;

	public void CleanupAccess( bool allowed )
	{
		if ( _cleanup == allowed ) return;
		_cleanup = allowed;
		_clearProps.SetClass( "hidden", !allowed );
		if ( !allowed ) CloseDialog();
	}

	public void Category( string category, string source, string title )
	{
		if ( !_cleanup ) return;
		var command = "cleancategory " + category + " confirm";
		if ( category == "npc" ) command += " " + SuperuserCommandLine.Quote( source );
		var target = category == "npc" ? "all NPCs of this type: " + source : "all player-spawned " + title;
		var message = "Remove " + target + ", including your own? Map objects and protected players' creations are kept. This can't be undone.";
		var section = _table.Parent.Parent;
		System.Action yes = () => { _request = SuperuserMenuSections.Change( section, command, "", "" ); };
		_modal = SuperuserModal.Confirm( section, "Clear " + title + "?", message, "Clear", yes );
	}
	List<SuperuserPerformancePropRow> _rows = new List<SuperuserPerformancePropRow>();
	int _shown;
	int _version = -1;
	int _stamp;
	int _request;
	bool _profiles;
	string _blocked = "";
	float _next;
	Task _loading;
	int _nextThumb;
	float _scroll;
	float _height;

	public void Build( Sandbox.UI.Panel body )
	{
		_table = body.AddChild<Sandbox.UI.Panel>( "performance-props superuser-table" );
		_table.StyleSheet.Load( "/Modules/Performance/UI/SuperuserPerformanceProps.scss" );
		var tools = _table.AddChild<Sandbox.UI.Panel>( "perf-tools" );
		var tabs = tools.AddChild( new SuperuserSegmented() );
		System.Action clear = () => Category( "props", "", "props" );
		_clearProps = tools.AddChild( new SuperuserButton( "Clear props", "destructive", clear ) );
		_clearProps.AddClass( "hidden" );
		tabs.Add( "players", SuperuserLocale.Text( "Players" ), "", SuperuserLocale.Text( "Rank players by props, awake bodies or recent spawns." ) );
		tabs.Add( "models", SuperuserLocale.Text( "Models" ), "", SuperuserLocale.Text( "Most common models among current props." ) );
		tabs.Set( "players", false );
		System.Action<string> switchTab = SelectTab;
		tabs.Changed = switchTab;
		var header = _table.AddChild<Sandbox.UI.Panel>( "table-header" );
		Column( header, "Model", "grow perf-model", "", "" );
		Column( header, "Owners", "grow perf-model", "", "The first player owns the most copies." );
		Column( header, "Player", "grow perf-player", "", "" );
		_props = Column( header, "Props", "right perf-number", "props", "Current player-owned props" );
		_awake = Column( header, "Awake", "right perf-number perf-player", "awake", "Awake physics bodies on the player's props" );
		_spawns = Column( header, "Spawns/min", "right perf-rate perf-player", "spawns", "Successful spawns in the last 60 seconds, including props since removed" );
		header.AddChild<Sandbox.UI.Panel>( "perf-action" );
		_list = _table.AddChild<Sandbox.UI.Panel>( "table-body superuser-scroll" );
		_empty = _list.AddChild( new Sandbox.UI.Label( "", "table-empty" ) );
		_pager = _table.AddChild( new SuperuserPager() );
		System.Action<int> turn = Turn;
		_pager.Changed = turn;
		SelectTab( "players" );
	}

	Sandbox.UI.Panel Column( Sandbox.UI.Panel header, string title, string classes, string key, string tip )
	{
		var cell = header.AddChild<Sandbox.UI.Panel>( "header-cell " + classes );
		cell.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( title ), "header-title" ) );
		cell.TooltipClass = "superuser-tooltip";
		cell.Tooltip = SuperuserLocale.Text( tip );
		if ( key == "" ) return cell;
		SuperuserIcons.Add( cell, "chevron-down" ).AddClass( "sort-mark" );
		cell.AddClass( "sortable descending" );
		System.Action sort = () =>
		{
			if ( _query.Key == "" || _query.Key == key ) return;
			_players.Key = key;
			Turn( 0 );
		};
		cell.AddEventListener( "onclick", sort );
		return cell;
	}

	void SelectTab( string tab )
	{
		var models = tab == "models";
		_query = models ? _models : _players;
		_table.SetClass( "perf-models", models );
		_props.SetClass( "sortable", !models );
		Turn( _query.Page );
	}

	void Turn( int page )
	{
		_query.Page = page;
		_props.SetClass( "sorted", _query.Key == "props" || _query.Key == "" );
		_awake.SetClass( "sorted", _query.Key == "awake" );
		_spawns.SetClass( "sorted", _query.Key == "spawns" );
		_list.ScrollOffset = Vector2.Zero;
		Shown();
	}

	public void Shown()
	{
		_next = 0f;
		_version = -1;
		Clear( SuperuserLocale.Text( "Waiting for host" ) );
	}

	public void Hidden()
	{
		CloseDialog();
		Clear( "" );
	}

	void CloseDialog()
	{
		if ( _modal is not null && _modal.IsValid ) _modal.Close();
		_modal = null;
	}

	static string Unavailable( SuperuserMenuData data )
	{
		if ( !data.Modules().Any( m => m.Id == "propprotection" && m.Running ) ) return SuperuserLocale.Text( "Prop Protection is off." );
		return data.Has( "propprotection.owner" ) ? "" : SuperuserLocale.Text( "You can't see prop owners." );
	}

	public void Update()
	{
		var data = SuperuserMenuSections.Data( _table );
		if ( _version != data.Version() || RealTime.Now >= _next ) Refresh( data );
		if ( _query.Key == "" && _shown > 0 ) Reveal();
	}

	void Refresh( SuperuserMenuData data )
	{
		_version = data.Version();
		var now = RealTime.Now;
		if ( now >= _next ) _next = now + 2f;
		var reason = Unavailable( data );
		if ( reason != "" )
		{
			CloseDialog();
			Clear( reason );
			return;
		}

		var blocked = CleanupProblem( data );
		if ( blocked != "" ) CloseDialog();
		var page = data.Page( _query );
		var failed = page.State == "failed" || page.Problem != "";
		var age = now - page.AnsweredAt;
		if ( page.State != "pending" )
		{
			_next = page.AnsweredAt + 2f;
			if ( age >= 1.9f )
			{
				page.State = "pending";
				page.Sent = false;
				_next = now + 2f;
			}
		}
		if ( failed || (page.Stamp > 0 && age > 6f) )
		{
			CloseDialog();
			Clear( failed && page.Problem != "" ? page.Problem : SuperuserLocale.Text( "Host not responding" ) );
			return;
		}
		if ( page.Stamp == 0 ) { Clear( SuperuserLocale.Text( "Waiting for host" ) ); return; }
		if ( _query.Page >= page.Pages ) { Turn( page.Pages - 1 ); return; }

		var root = SuperuserMenuSections.Root( _table );
		var profiles = root.Slots.Any( slot => slot.Id == "players" && slot.Allowed );
		if ( page.Stamp == _stamp && profiles == _profiles && blocked == _blocked ) return;
		_stamp = page.Stamp;
		_profiles = profiles;
		_blocked = blocked;
		Show( page );
	}

	string CleanupProblem( SuperuserMenuData data )
	{
		if ( !data.Has( "propprotection.clean" ) ) return SuperuserLocale.Text( "You can't clean up props." );
		if ( _request != 0 )
		{
			var result = data.Result( _request );
			if ( result is not null && result.State == "pending" ) return SuperuserLocale.Text( "Waiting for host" );
			_request = 0;
		}
		return "";
	}

	void Clear( string message )
	{
		_stamp = 0;
		_pager.Set( 0, 1 );
		Finish( 0, message );
	}

	void Show( SuperuserMenuPage page )
	{
		_pager.Set( _query.Page, page.Pages );
		var count = Math.Min( page.Items.Count, SuperuserMenuPage.PageSize );
		for ( int i = 0; i < count; i++ )
		{
			if ( i == _rows.Count ) _rows.Add( _list.AddChild( new SuperuserPerformancePropRow( this, i ) ) );
			SuperuserPerformancePropRow row = _rows[i];
			row.Show( page.Items[i] as JsonObject, _profiles, _blocked );
		}
		Finish( count, SuperuserLocale.Text( _query.Key == "" ? "No player-owned models" : "No player-owned props or recent spawns" ) );
	}

	void Finish( int count, string empty )
	{
		for ( int i = count; i < _shown; i++ ) _rows[i].Clear();
		_shown = count;
		_nextThumb = 0;
		_empty.SetClass( "hidden", count > 0 );
		if ( count == 0 ) _empty.Text = empty;
	}

	// One load in flight, at most one start per frame. Revisit skipped rows only on a scroll, resize or new page.
	void Reveal()
	{
		if ( _loading is not null && !_loading.IsCompleted ) return;
		var visible = _list.Box.Rect;
		var scroll = _list.ScrollOffset.y;
		if ( scroll != _scroll || _height != visible.Height )
		{
			_scroll = scroll;
			_height = visible.Height;
			_nextThumb = 0;
		}
		while ( _nextThumb < _shown && visible.Height > 0f )
		{
			SuperuserPerformancePropRow row = _rows[_nextThumb];
			if ( row.Box.Rect.Height <= 0f ) return;
			_nextThumb++;
			_loading = row.Reveal( visible );
			if ( _loading is not null ) return;
		}
	}

	/// <summary>Freeze the displayed target, not its row index: rankings can change while the modal is open.</summary>
	public void Confirm( JsonObject item )
	{
		var model = item["model"] is not null;
		var target = item[model ? "token" : "id"].ToString();
		var command = (model ? "cleanmodel " : "cleanprops ") + SuperuserCommandLine.Quote( target );
		var count = item[model ? "count" : "props"].ToString();
		var title = SuperuserLocale.Text( model ? "Remove this model?" : "Remove this player's props?" );
		var message = model ? "Remove all player-spawned copies, including your own and those of offline players. Protected owners keep theirs."
			: "Remove every prop this player currently owns, across all models.";
		var text = SuperuserLocale.Text( message ) + "\n" + SuperuserLocale.Format( "Last count: {0}. This can't be undone.", count, null, null );
		System.Action yes = () => { _request = SuperuserMenuSections.Change( _table, command, "", "" ); };
		_modal = SuperuserModal.Confirm( _table, title, text, SuperuserLocale.Text( "Clean up" ), yes );
		var body = _modal.Body;
		if ( model )
		{
			body.AddChild( new Sandbox.UI.Label( item["title"].ToString(), "modal-text" ) );
			SuperuserText.Clip( body.AddChild( new Sandbox.UI.Label( item["model"].ToString(), "modal-text" ) ) );
		}
		var who = body.AddChild<Sandbox.UI.Panel>( "perf-target" );
		who.StyleSheet.Load( "/Modules/Performance/UI/SuperuserPerformanceProps.scss" );
		var id = item["id"].ToString();
		who.AddChild( new SuperuserAvatar() ).Show( id );
		var owners = model ? item["owners"].ToString() : item["name"].ToString() + " (" + id + ")";
		SuperuserText.Clip( who.AddChild( new Sandbox.UI.Label( owners, "modal-text" ) ) );
	}

	/// <summary>Last pages still in the menu cache, with their ages and without cleanup tokens. Never fetches a page.</summary>
	public JsonObject Report()
	{
		var report = new JsonObject();
		if ( _table is null || !_table.IsValid ) return report;
		var data = SuperuserMenuSections.Data( _table );
		if ( Unavailable( data ) != "" ) return report;
		foreach ( SuperuserMenuPage page in data.Pages() )
		{
			if ( page.Stamp == 0 || page.State == "failed" || page.Problem != "" ) continue;
			if ( !_players.Same( page.Query ) && !_models.Same( page.Query ) ) continue;
			var part = new JsonObject();
			part["ageSeconds"] = JsonValue.Create( (int)(RealTime.Now - page.AnsweredAt) );
			part["page"] = JsonValue.Create( page.Query.Page + 1 );
			part["count"] = JsonValue.Create( page.Count );
			part["sort"] = JsonValue.Create( page.Query.Key == "" ? "count" : page.Query.Key );
			var items = new JsonArray();
			for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
			{
				var item = page.Items[i] as JsonObject;
				var copy = JsonNode.Parse( item.ToJsonString() ) as JsonObject;
				copy.Remove( "token" );
				items.Add( copy );
			}
			part["items"] = items;
			report[page.Query.Key == "" ? "models" : "players"] = part;
		}
		return report;
	}
}

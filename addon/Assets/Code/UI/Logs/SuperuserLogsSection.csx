/// <summary>
/// Logs: the audit log newest first (who ran which command against whom, and how it ended: the outcome in its colour,
/// Unknown in amber and never success), filtered by command, actor, target and outcome, 20 a page from the host. Tabs
/// for the server's other logs (connections, kills, spawns, tools) appear only when the host offers them. Selecting a
/// line shows it whole under the table; double-clicking a screenshot entry opens it in the screenshot viewer. Owners
/// get the audit log's retention and export (<see cref="SuperuserLogsStore"/>).
/// </summary>
public sealed class SuperuserLogsSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Logs/SuperuserLogs.scss";
	const string KindMemory = "logs/kind";
	const float TypingSeconds = 0.3f;
	const int PinnedRows = 5;

	Sandbox.UI.Panel _body;
	SuperuserMenuData _data;
	Sandbox.UI.Panel _tabsHolder;
	SuperuserSegmented _tabs;
	SuperuserIconButton _store;
	SuperuserDropdown _command;
	SuperuserTextField _actor;
	SuperuserTextField _target;
	SuperuserDropdown _outcome;
	SuperuserIconButton _clear;
	Sandbox.UI.Panel _tables;
	SuperuserTable _audit;
	// Made the first time a log other than the audit is shown
	SuperuserTable _events;
	SuperuserPager _pager;
	Sandbox.UI.Label _detail;
	SuperuserBansProblem _problem;
	SuperuserMenuLogQuery _query = new SuperuserMenuLogQuery();
	SuperuserMenuLogQuery _next = new SuperuserMenuLogQuery();
	SuperuserMenuLogPage _page;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<SuperuserTableRow> _pool = new List<SuperuserTableRow>();
	List<SuperuserMenuLogEntry> _shown = new List<SuperuserMenuLogEntry>();
	string _kinds = "";
	int _commands = -1;
	string _actorTyped = "";
	string _targetTyped = "";
	float _typedAt = -1f;
	int _shownVersion = -1;
	int _shownStamp = -1;
	bool _menuOpen = true;

	public override string Id() => "logs";
	public override string Title() => SuperuserLocale.Text( "Logs" );
	public override string Icon() => "inbox";
	public override int Order() => 50;
	public override string Permission() => SuperuserPermissions.AuditRead + "|" + SuperuserPermissions.ResultsOwn;
	public override float PopWidth() => 880f;
	public override float PopHeight() => 560f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "logs" );
		body.StyleSheet.Load( StyleSheetPath );
		var top = body.AddChild<Sandbox.UI.Panel>( "logs-top" );
		_tabsHolder = top.AddChild<Sandbox.UI.Panel>( "logs-tabs" );
		System.Action store = () => { SuperuserLogsStore.Open( _body ); };
		_store = top.AddChild( new SuperuserIconButton( "download", SuperuserLocale.Text( "Retention and export" ), "", store ) );
		BuildFilters( body.AddChild<Sandbox.UI.Panel>( "logs-filters" ) );
		_tables = body.AddChild<Sandbox.UI.Panel>( "logs-tables" );
		_audit = _tables.AddChild( new SuperuserTable() );
		SuperuserLogsRows.AuditColumns( _audit );
		System.Action<string> selected = key => { ShowDetail( key ); };
		_audit.SelectionChanged = selected;
		System.Action<string> activated = OpenRow;
		_audit.RowActivated = activated;
		_pager = body.AddChild( new SuperuserPager() );
		_pager.AddClass( "logs-pager" );
		System.Action<int> turned = Turn;
		_pager.Changed = turned;
		_problem = body.AddChild( new SuperuserBansProblem() );
		System.Action retry = Retry;
		_problem.Retry = retry;
		_detail = SuperuserText.Clamp( body.AddChild( new Sandbox.UI.Label( "" ) ), 3, 18f );
		_detail.AddClass( "logs-detail" );
		_query.Kind = SuperuserUiMemory.Get( KindMemory, "audit" );
		_clear.AddClass( "hidden" );
		Layout();
	}

	void BuildFilters( Sandbox.UI.Panel filters )
	{
		_command = filters.AddChild( new SuperuserDropdown() );
		_command.AddClass( "logs-command" );
		_command.Tooltip = SuperuserLocale.Text( "Command" );
		_command.Add( "", SuperuserLocale.Text( "Any command" ) );
		_command.Set( "", false );
		System.Action<string> command = value => { Filter(); };
		_command.Changed = command;
		_actor = Field( filters, SuperuserLocale.Text( "Actor: name or Steam ID" ) );
		_target = Field( filters, SuperuserLocale.Text( "Target: name or Steam ID" ) );
		_outcome = filters.AddChild( new SuperuserDropdown() );
		_outcome.AddClass( "logs-outcome" );
		_outcome.Tooltip = SuperuserLocale.Text( "Outcome" );
		_outcome.Add( "", SuperuserLocale.Text( "Any outcome" ) );
		_outcome.Add( "success", SuperuserLocale.Text( "Success" ) );
		_outcome.Add( "nochange", SuperuserLocale.Text( "No change" ) );
		_outcome.Add( "refused", SuperuserLocale.Text( "Refused" ) );
		_outcome.Add( "failed", SuperuserLocale.Text( "Failed" ) );
		_outcome.Add( "unknown", SuperuserLocale.Text( "Unknown" ) );
		_outcome.Set( "", false );
		System.Action<string> outcome = value => { Filter(); };
		_outcome.Changed = outcome;
		System.Action clear = ClearFilters;
		_clear = filters.AddChild( new SuperuserIconButton( "close", SuperuserLocale.Text( "Clear filters" ), "", clear ) );
	}

	static SuperuserTextField Field( Sandbox.UI.Panel parent, string placeholder )
	{
		var field = parent.AddChild( new SuperuserTextField() );
		field.AddClass( "superuser-field" );
		field.AddClass( "logs-field" );
		field.Placeholder = placeholder;
		return field;
	}

	public override void Shown()
	{
		_data = SuperuserMenuSections.Data( _body );
		Compact( !SuperuserMenuSections.MenuOpen( _body ) );
		_shownVersion = -1;
		_shownStamp = -1;
	}

	/// <summary>Off screen: its pages go (the host is asked again when it comes back).</summary>
	public override void Hidden()
	{
		if ( _data is not null ) _data.ForgetLogs();
		_page = null;
		_shownStamp = -1;
	}

	public override void Update()
	{
		if ( _body is null || _data is null ) return;
		Closing();
		Typing();
		Waiting();
		if ( _data.Version() == _shownVersion ) return;
		_shownVersion = _data.Version();
		Tabs();
		Commands();
		_store.SetClass( "hidden", !_data.IsOwner() );
		Ask();
	}

	// The tabs the host offers, rebuilt when that list changed; the current one kept if it still exists
	void Tabs()
	{
		var kinds = _data.LogKinds();
		var joined = string.Join( ",", kinds );
		if ( joined == _kinds ) return;
		_kinds = joined;
		_tabsHolder.DeleteChildren( true );
		_tabs = _tabsHolder.AddChild( new SuperuserSegmented() );
		_tabs.AddClass( "tabs" );
		for ( int i = 0; i < kinds.Count && i < 8; i++ ) _tabs.Add( kinds[i], SuperuserLogsRows.KindTitle( kinds[i] ), "", "" );
		System.Action<string> tab = Switch;
		_tabs.Changed = tab;
		_tabsHolder.SetClass( "hidden", kinds.Count < 2 );
		if ( !kinds.Contains( _query.Kind ) ) _query.Kind = kinds.Count > 0 ? kinds[0] : "audit";
		_tabs.Set( _query.Kind, false );
		Layout();
	}

	// The commands to filter by: those this admin may run, remade when that list changed
	void Commands()
	{
		var commands = _data.Commands();
		if ( commands.Count == _commands ) return;
		_commands = commands.Count;
		var kept = _command.Value;
		_command.ClearChoices();
		_command.Add( "", SuperuserLocale.Text( "Any command" ) );
		for ( int i = 0; i < commands.Count && i < SuperuserUiLimits.MostTableRows; i++ ) _command.Add( commands[i].Name, commands[i].Name );
		_command.Set( kept, false );
	}

	// Pinned on with the menu closed: the kept pages go, only the visible one is asked for again, in the compact view;
	// the full view when it opens
	void Closing()
	{
		var open = SuperuserMenuSections.MenuOpen( _body );
		if ( open == _menuOpen ) return;
		Compact( !open );
		if ( !open ) _data.ForgetLogs();
		_shownVersion = -1;
		_shownStamp = -1;
	}

	// Pinned while playing: no tabs, filters, pager or details, the newest rows only (light: CLAUDE.md's pinned budget)
	void Compact( bool compact )
	{
		_menuOpen = !compact;
		_body.SetClass( "pinned", compact );
		if ( compact ) Table().Select( "" );
	}

	// A page that got no answer in time says so with Retry (asking again by itself would repeat a refused request)
	void Waiting()
	{
		if ( _page is null || _page.State != "pending" || RealTime.Now - _page.AskedAt < SuperuserMenuData.LogPageSeconds ) return;
		_problem.Show( SuperuserLocale.Text( "No answer from the server yet." ) );
	}

	void Retry()
	{
		_problem.Hide();
		_shownStamp = -1;
		_page = _data.LogAgain( _query );
	}

	// The actor and target fields apply once typing stops for a moment
	void Typing()
	{
		var actor = _actor.Text ?? "";
		var target = _target.Text ?? "";
		if ( actor != _actorTyped || target != _targetTyped )
		{
			_actorTyped = actor;
			_targetTyped = target;
			_typedAt = RealTime.Now;
		}
		if ( _typedAt < 0f || RealTime.Now - _typedAt < TypingSeconds ) return;
		_typedAt = -1f;
		Filter();
	}

	static string Fit( string text )
	{
		var trimmed = (text ?? "").Trim();
		return trimmed.Length > SuperuserMenuLogQuery.MostFilter ? trimmed.Substring( 0, SuperuserMenuLogQuery.MostFilter ) : trimmed;
	}

	// The filters into the query (from the first page) when they changed
	void Filter()
	{
		var audit = _query.Kind == "audit";
		var command = audit ? _command.Value : "";
		var outcome = audit ? _outcome.Value : "";
		var actor = Fit( _actor.Text );
		var target = Fit( _target.Text );
		_clear.SetClass( "hidden", command == "" && outcome == "" && actor == "" && target == "" );
		if ( command == _query.Command && outcome == _query.Outcome && actor == _query.Actor && target == _query.Target ) return;
		_query.Command = command;
		_query.Outcome = outcome;
		_query.Actor = actor;
		_query.Target = target;
		_query.Page = 0;
		Ask();
	}

	void ClearFilters()
	{
		_command.Set( "", false );
		_outcome.Set( "", false );
		_actor.Text = "";
		_target.Text = "";
		_actorTyped = "";
		_targetTyped = "";
		_typedAt = -1f;
		Filter();
	}

	void Switch( string kind )
	{
		if ( kind == _query.Kind ) return;
		_query.Kind = kind;
		_query.Page = 0;
		SuperuserUiMemory.Set( KindMemory, kind );
		_shownStamp = -1;
		Layout();
		_shown.Clear();
		_rows.Clear();
		var table = Table();
		table.Empty = SuperuserLocale.Text( "Loading…" );
		table.SetRows( _rows );
		_pager.Set( 0, 1 );
		Filter();
		Ask();
	}

	void Turn( int page )
	{
		_query.Page = page;
		Ask();
	}

	SuperuserTable Table()
	{
		if ( _query.Kind == "audit" ) return _audit;
		if ( _events is not null ) return _events;
		_events = _tables.AddChild( new SuperuserTable() );
		SuperuserLogsRows.EventColumns( _events );
		System.Action<string> selected = key => { ShowDetail( key ); };
		_events.SelectionChanged = selected;
		return _events;
	}

	// The audit table and its filters, or the events table
	void Layout()
	{
		var audit = _query.Kind == "audit";
		Table();
		_audit.SetClass( "hidden", !audit );
		if ( _events is not null ) _events.SetClass( "hidden", audit );
		_command.SetClass( "hidden", !audit );
		_outcome.SetClass( "hidden", !audit );
		_actor.Placeholder = SuperuserLocale.Text( audit ? "Actor: name or Steam ID" : "Player: name or Steam ID" );
		_detail.SetClass( "hidden", true );
	}

	// The page for the query now: shown once answered; while it is pending the last page stays (no flicker)
	void Ask()
	{
		if ( _data is null ) return;
		_page = _data.Log( _query );
		var table = Table();
		if ( _page is null || _page.State == "pending" )
		{
			if ( _shown.Count == 0 ) table.Empty = SuperuserLocale.Text( "Loading…" );
			table.SetClass( "loading", true );
			return;
		}
		table.SetClass( "loading", false );
		if ( _page.State == "failed" ) _problem.Show( _page.Problem != "" ? _page.Problem : "The server couldn't read this log." );
		else _problem.Hide();
		if ( _page.Stamp == _shownStamp ) return;
		_shownStamp = _page.Stamp;
		table.Empty = _page.State == "failed" ? "" : Empty();
		Show( table );
		if ( _menuOpen ) Prefetch();
	}

	// The next page, asked for in the background (kept by the data, shown at once when turned to)
	void Prefetch()
	{
		if ( _page.State != "ok" || _query.Page + 1 >= _page.Pages ) return;
		_next.Kind = _query.Kind;
		_next.Command = _query.Command;
		_next.Actor = _query.Actor;
		_next.Target = _query.Target;
		_next.Outcome = _query.Outcome;
		_next.Page = _query.Page + 1;
		_data.Log( _next );
	}

	string Empty()
	{
		var filtered = _query.Command != "" || _query.Outcome != "" || _query.Actor != "" || _query.Target != "";
		if ( filtered ) return SuperuserLocale.Text( "Nothing matches these filters." );
		if ( _query.Kind == "audit" && !_data.Has( SuperuserPermissions.AuditRead ) ) return SuperuserLocale.Text( "Nothing yet. You see only your own actions." );
		return SuperuserLocale.Text( "Nothing logged yet." );
	}

	void Show( SuperuserTable table )
	{
		var now = System.DateTime.UtcNow.Ticks;
		var audit = _query.Kind == "audit";
		_shown.Clear();
		_rows.Clear();
		var entries = _page.Entries;
		var most = _menuOpen ? SuperuserMenuLogPage.PageSize : PinnedRows;
		for ( int i = 0; _page.State == "ok" && i < entries.Count && i < most; i++ )
		{
			_shown.Add( entries[i] );
			var row = Pooled( i );
			if ( audit ) SuperuserLogsRows.Audit( row, entries[i], now );
			else SuperuserLogsRows.Event( row, entries[i], now );
			_rows.Add( row );
		}
		table.SetRows( _rows );
		_pager.Set( _query.Page, _page.State == "ok" ? _page.Pages : 1 );
		if ( table.Selected != "" && FindEntry( table.Selected ) is null ) table.Select( "" );
		else ShowDetail( table.Selected );
	}

	SuperuserTableRow Pooled( int index )
	{
		if ( index < _pool.Count ) return _pool[index];
		var row = SuperuserLogsRows.NewRow();
		_pool.Add( row );
		return row;
	}

	SuperuserMenuLogEntry FindEntry( string id )
	{
		for ( int i = 0; i < _shown.Count; i++ )
			if ( _shown[i].Id == id ) return _shown[i];
		return null;
	}

	// Double-clicking a screenshot audit entry opens that screenshot (or the player's kept screenshots) in the viewer
	void OpenRow( string id )
	{
		if ( _data is null || !_data.Has( SuperuserPermissions.Screenshot ) ) return;
		var entry = FindEntry( id ?? "" );
		if ( entry is null ) return;
		if ( entry.Command != "screenshot" && entry.Command != "screenshots" ) return;
		var target = entry.TargetSteamId;
		var shotId = ShotIdOf( entry );
		if ( target == "" && shotId == "" ) return;
		SuperuserScreenshotViewer.Open( _body, target, shotId );
	}

	static string ShotIdOf( SuperuserMenuLogEntry entry )
	{
		var text = (entry.Text ?? "").Trim();
		if ( SuperuserScreenshotRecord.IsId( text ) ) return text;
		var msg = entry.Message ?? "";
		if ( msg.StartsWith( "Screenshot " ) )
		{
			var end = msg.IndexOf( ' ', 11 );
			var candidate = end > 11 ? msg.Substring( 11, end - 11 ) : "";
			if ( SuperuserScreenshotRecord.IsId( candidate ) ) return candidate;
		}
		return "";
	}

	// The selected line whole (its reply too), under the table
	void ShowDetail( string id )
	{
		var entry = FindEntry( id ?? "" );
		_detail.SetClass( "hidden", entry is null );
		if ( entry is null ) return;
		var text = SuperuserLogsRows.Whole( entry, _query.Kind == "audit" );
		if ( _detail.Text != text ) _detail.Text = text;
	}

	/// <summary>Escape: clears the selection, then the filters.</summary>
	public override bool Back()
	{
		if ( _audit is null ) return false;
		var table = Table();
		if ( table.Selected != "" )
		{
			table.Select( "" );
			return true;
		}
		if ( _query.Command == "" && _query.Outcome == "" && _query.Actor == "" && _query.Target == "" ) return false;
		ClearFilters();
		return true;
	}

	/// <summary>Shows the audit log of what was done to a player (their Steam ID as the target), other filters cleared.</summary>
	public override void Open( string key )
	{
		if ( _audit is null || (key ?? "") == "" ) return;
		if ( _data is null ) _data = SuperuserMenuSections.Data( _body );
		if ( _data.LogKinds().Contains( "audit" ) && _query.Kind != "audit" )
		{
			if ( _tabs is not null ) _tabs.Set( "audit", false );
			Switch( "audit" );
		}
		ClearFilters();
		_target.Text = Fit( key );
		_targetTyped = _target.Text;
		Filter();
	}
}

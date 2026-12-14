/// <summary>
/// Modules: every module installed on the server in a table (switch, name and what it does, author, version, where it
/// comes from, its state in coloured words with the reason when it failed, what it added), the failed ones first. A
/// row opens the module's details (<see cref="SuperuserModulesDetail"/>). Turning one off that others need warns
/// first. Rows are made once per module and refreshed in place when the data changes.
/// </summary>
public sealed class SuperuserModulesSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Modules/SuperuserModules.scss";

	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _list;
	SuperuserTextField _search;
	Sandbox.UI.Label _summary;
	Sandbox.UI.Panel _rowsPanel;
	Sandbox.UI.Label _empty;
	SuperuserModulesDetail _detail;
	SuperuserPager _pager;
	Dictionary<string, SuperuserModulesRow> _rows = new Dictionary<string, SuperuserModulesRow>();
	List<string> _gone = new List<string>();
	HashSet<string> _onPage = new HashSet<string>();
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	string _typed = "";
	string _open = "";
	int _shownVersion = -1;
	int _stamp = -1;

	public override string Id() => "modules";
	public override string Title() => SuperuserLocale.Text( "Modules" );
	public override string Icon() => "module";
	public override int Order() => 60;
	public override string Permission() => SuperuserPermissions.ModulesManage + "|" + SuperuserPermissions.ModulesView;
	public override float PopWidth() => 900f;
	public override float PopHeight() => 520f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( StyleSheetPath );
		body.AddClass( "modules" );
		_list = body.AddChild<Sandbox.UI.Panel>( "modules-list" );
		var bar = _list.AddChild<Sandbox.UI.Panel>( "modules-bar" );
		var well = bar.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		well.AddClass( "modules-search" );
		SuperuserIcons.Add( well, "search" );
		_search = well.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-search" );
		_search.Placeholder = SuperuserLocale.Text( "Search modules" );
		_search.MaxLength = 64;
		_summary = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_summary.AddClass( "modules-summary" );
		BuildTable();
		_detail = body.AddChild( new SuperuserModulesDetail( this ) );
		_detail.AddClass( "hidden" );
	}

	void BuildTable()
	{
		var table = _list.AddChild<Sandbox.UI.Panel>( "superuser-table" );
		table.AddClass( "modules-table" );
		var header = table.AddChild<Sandbox.UI.Panel>( "table-header" );
		Header( header, SuperuserLocale.Text( "On" ), "modules-switch" );
		Header( header, SuperuserLocale.Text( "Module" ), "grow" );
		Header( header, SuperuserLocale.Text( "Author" ), "modules-author" );
		Header( header, SuperuserLocale.Text( "Version" ), "modules-version" );
		Header( header, SuperuserLocale.Text( "Source" ), "modules-source" );
		Header( header, SuperuserLocale.Text( "State" ), "modules-state" );
		Header( header, SuperuserLocale.Text( "Added" ), "modules-added" );
		_rowsPanel = table.AddChild<Sandbox.UI.Panel>( "table-body" );
		_empty = _rowsPanel.AddChild( new Sandbox.UI.Label( "" ) );
		_empty.AddClass( "table-empty" );
		_pager = table.AddChild( new SuperuserPager() );
		System.Action<int> turned = number => { Ask( _typed, number ); };
		_pager.Changed = turned;
		_query.List = "modules";
	}

	// A new search or page: asked for at the next update
	void Ask( string search, int number )
	{
		_query = new SuperuserMenuQuery();
		_query.List = "modules";
		_query.Search = search.Trim();
		_query.Page = number;
		_shownVersion = -1;
	}

	static void Header( Sandbox.UI.Panel header, string title, string kind )
	{
		var cell = header.AddChild<Sandbox.UI.Panel>( "header-cell" );
		cell.AddClass( kind );
		cell.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "header-title" );
	}

	public override void Shown()
	{
		_shownVersion = -1;
		_stamp = -1;
	}

	/// <summary>The section left the screen: a module page's own blocks stop (their sounds, previews).</summary>
	public override void Hidden()
	{
		if ( _detail is not null ) _detail.HidePanels();
	}

	public override void Update()
	{
		if ( _body is null ) return;
		if ( _open != "" )
		{
			_detail.FilterSearch();
			_detail.UpdatePanels();
		}
		var data = SuperuserMenuSections.Data( _body );
		var typed = _search.Text ?? "";
		if ( typed != _typed )
		{
			_typed = typed;
			Ask( typed, 0 );
		}
		if ( data.Version() == _shownVersion ) return;
		_shownVersion = data.Version();
		var page = data.Page( _query );
		if ( page is not null && page.State != "pending" && page.Stamp != _stamp )
		{
			_stamp = page.Stamp;
			ShowRows( data, page );
		}
		if ( _open != "" ) _detail.Pulse( data );
	}

	// The page's modules, in the host's order (failed ones first); rows of modules no longer on it go
	void ShowRows( SuperuserMenuData data, SuperuserMenuPage page )
	{
		var may = data.Has( SuperuserPermissions.ModulesManage );
		_onPage.Clear();
		var shown = 0;
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var module = page.Items[i] as SuperuserMenuModule;
			if ( module is null ) continue;
			_onPage.Add( module.Id );
			var row = Row( module.Id );
			_rowsPanel.SetChildIndex( row, shown );
			row.Show( module, shown % 2 == 1, may );
			shown++;
		}
		Forget();
		var failed = page.State == "failed";
		_empty.Text = failed ? page.Problem : _query.Search != "" ? SuperuserLocale.Format( "No modules match \"{0}\"", _query.Search, null, null ) : SuperuserLocale.Text( "No modules are installed" );
		_empty.SetClass( "hidden", shown > 0 && !failed );
		_empty.SetClass( "error", failed );
		_pager.Set( _query.Page, Math.Max( 1, page.Pages ) );
		_pager.SetClass( "hidden", page.Pages <= 1 );
		_summary.Text = Summary( data.Modules() );
		_summary.SetClass( "error", Failed( data.Modules() ) > 0 );
	}

	// "6 modules, 4 running, 1 failed", from the snapshot of every module the rail uses
	static string Summary( List<SuperuserMenuModule> modules )
	{
		var running = 0;
		for ( int i = 0; i < modules.Count && i < SuperuserModulesRules.MostModules; i++ ) if ( modules[i].Running ) running++;
		var failed = Failed( modules );
		var text = modules.Count + (modules.Count == 1 ? " module, " : " modules, ") + running + " running";
		return failed == 0 ? text : text + ", " + failed + " failed";
	}

	static int Failed( List<SuperuserMenuModule> modules )
	{
		var failed = 0;
		for ( int i = 0; i < modules.Count && i < SuperuserModulesRules.MostModules; i++ )
			if ( SuperuserModulesRules.State( modules[i] ) == "failed" ) failed++;
		return failed;
	}

	SuperuserModulesRow Row( string id )
	{
		if ( _rows.ContainsKey( id ) ) return _rows[id];
		var row = _rowsPanel.AddChild( new SuperuserModulesRow( this, id ) );
		_rows[id] = row;
		return row;
	}

	// Rows of modules not on this page go
	void Forget()
	{
		if ( _rows.Count == _onPage.Count ) return;
		_gone.Clear();
		foreach ( var id in _rows.Keys )
			if ( !_onPage.Contains( id ) ) _gone.Add( id );
		for ( int i = 0; i < _gone.Count; i++ )
		{
			_rows[_gone[i]].Delete( true );
			_rows.Remove( _gone[i] );
		}
	}

	/// <summary>A row's switch was flipped: on or off on the host at once, with Undo.</summary>
	public void Switched( string id, bool on )
	{
		var data = SuperuserMenuSections.Data( _body );
		var module = SuperuserModulesRules.Find( data, id );
		if ( module is null ) return;
		SuperuserModulesRules.Switch( _body, data, module, on );
	}

	/// <summary>Opens module <paramref name="key"/>'s details ("" back to the table).</summary>
	public override void Open( string key )
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		_open = SuperuserModulesRules.Find( data, key ?? "" ) is null ? "" : key;
		_list.SetClass( "hidden", _open != "" );
		_detail.SetClass( "hidden", _open == "" );
		if ( _open != "" ) _detail.Open( _open );
		else _detail.HidePanels();
		// The details are asked for at the next update, whether or not the data moves
		_shownVersion = -1;
	}

	/// <summary>Escape: the details close, then the search clears.</summary>
	public override bool Back()
	{
		if ( _body is null ) return false;
		if ( _open != "" )
		{
			if ( _detail.ClearSearch() ) return true;
			Open( "" );
			return true;
		}
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}
}

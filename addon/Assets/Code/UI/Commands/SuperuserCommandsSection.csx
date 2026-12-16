/// <summary>
/// Commands: every command this admin may run (the host sends only theirs), Superuser's own first and then each
/// module's under its name, with a search over names and descriptions, a page of 20 at a time from the menu's data
/// (<see cref="SuperuserMenuData.Page"/>, list "commands") on a pool of rows drawn again only when a new answer
/// lands. Picking one makes its form (<see cref="SuperuserCommandForm"/>) beside the list; what was typed in a form
/// is kept while the admin looks at other commands. A command a module adds appears here with no menu code. An
/// answer from the host is looked for only while one is out.
/// </summary>
public sealed class SuperuserCommandsSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Commands/SuperuserCommands.scss";
	const string LastKey = "commands/last";
	const int MostCommands = 512;
	const int PageSize = SuperuserMenuPage.PageSize;

	Sandbox.UI.Panel _body;
	SuperuserTextField _search;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _detail;
	SuperuserCommandForm _form;
	SuperuserPager _pager;
	SuperuserMenuQuery _ask = new SuperuserMenuQuery();
	SuperuserMenuPage _page;
	int _drawnStamp = -1;
	// The commands on the page drawn
	List<string> _pageNames = new List<string>();
	// The pool: a page of rows, a heading slot per row, the empty line
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<Sandbox.UI.Label> _rowTitles = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Label> _rowTexts = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Panel> _headings = new List<Sandbox.UI.Panel>();
	List<Sandbox.UI.Label> _headingTitles = new List<Sandbox.UI.Label>();
	Sandbox.UI.Panel _empty;
	Sandbox.UI.Label _emptyText;
	Dictionary<string, List<string>> _kept = new Dictionary<string, List<string>>();
	string _selected = "";
	string _shape = "";
	string _query = "";
	int _version = -1;

	public override string Id() => "commands";
	public override string Title() => SuperuserLocale.Text( "Commands" );
	public override string Icon() => "code";
	public override int Order() => 30;
	public override float PopWidth() => 820f;
	public override float PopHeight() => 560f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( StyleSheetPath );
		body.AddClass( "commands" );
		var columns = body.AddChild<Sandbox.UI.Panel>( "commands-columns" );
		var side = columns.AddChild<Sandbox.UI.Panel>( "commands-side" );
		_search = side.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-field" );
		_search.AddClass( "commands-search" );
		_search.Placeholder = SuperuserLocale.Text( "Search commands" );
		_search.MaxLength = 64;
		_list = side.AddChild<Sandbox.UI.Panel>( "commands-list superuser-scroll" );
		_pager = side.AddChild( new SuperuserPager() );
		_pager.AddClass( "commands-pager" );
		System.Action<int> turned = page => { Ask( page ); };
		_pager.Changed = turned;
		_ask.List = SuperuserMenuCommandPages.List;
		MakePool();
		// The command bar's key, where commands are: typed anywhere in game, rebound here
		var bar = side.AddChild<Sandbox.UI.Panel>( "commands-bar" );
		bar.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Command bar key" ) ) ).AddClass( "commands-bar-name" );
		bar.Tooltip = "Press it in game to type a command, with completion. Click the key to change it.";
		bar.TooltipClass = "superuser-tooltip";
		bar.AddChild( new SuperuserCommandBarKeyField() );
		_detail = columns.AddChild<Sandbox.UI.Panel>( "commands-detail superuser-scroll" );
		_selected = SuperuserUiMemory.Get( LastKey, "" );
	}

	public override void Shown()
	{
		_version = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var query = _search.Text ?? "";
		if ( query != _query )
		{
			_query = query;
			Ask( 0 );
		}
		var data = SuperuserMenuSections.Data( _body );
		var version = data.Version();
		if ( version == _version ) return;
		_version = version;
		var shape = Shape( data );
		if ( shape != _shape )
		{
			_shape = shape;
			// The catalog changed: its pages are cut again
			data.ForgetPages( SuperuserMenuCommandPages.List );
			Select( Has( _selected ) ? _selected : FirstName(), true );
		}
		// Asked again on every change: a page the host said is out of date is fetched again
		_page = data.Page( _ask );
		if ( _page is not null && _page.Stamp != _drawnStamp ) Draw();
		if ( _form is not null && _form.Request != 0 )
		{
			var result = data.Result( _form.Request );
			if ( result is null || result.State != "pending" ) _form.Answered( result );
		}
	}

	// Which commands there are and where they are grouped: a change in it rebuilds the list
	static string Shape( SuperuserMenuData data )
	{
		var commands = data.Commands();
		var shape = new StringBuilder();
		for ( int i = 0; i < commands.Count && i < MostCommands; i++ )
			shape.Append( commands[i].Name ).Append( "|" ).Append( data.CommandInfo( commands[i].Name ).Module ).Append( ";" );
		var modules = data.Modules();
		for ( int i = 0; i < modules.Count; i++ ) shape.Append( modules[i].Id ).Append( "=" ).Append( modules[i].Title ).Append( ";" );
		return shape.ToString();
	}

	public override bool Back()
	{
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}

	public override void Open( string key )
	{
		if ( (key ?? "") == "" ) return;
		_search.Text = "";
		// Asked before the list was first made (the section was just built): it is picked when the list comes
		if ( _shape == "" )
		{
			_selected = key;
			return;
		}
		if ( Has( key ) ) Select( key, false );
		if ( _form is not null ) _form.FocusFirst();
	}

	// Asks for a page of the search's matches; drawn when its answer lands
	void Ask( int page )
	{
		_ask.List = SuperuserMenuCommandPages.List;
		_ask.Search = _query.Trim();
		_ask.Page = Math.Max( 0, page );
		_page = SuperuserMenuSections.Data( _body ).Page( _ask );
		if ( _page is not null && _page.Stamp != _drawnStamp ) Draw();
	}

	// The page's rows from the pool, each group's heading before its first row on the page
	void Draw()
	{
		// A page still on its way leaves the last rows up until it lands
		if ( _page.State == "pending" && _page.Items.Count == 0 && _pageNames.Count > 0 ) return;
		_drawnStamp = _page.Stamp;
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].Parent = null;
		for ( int i = 0; i < _headings.Count; i++ ) _headings[i].Parent = null;
		_empty.Parent = null;
		_pageNames.Clear();
		var data = SuperuserMenuSections.Data( _body );
		_pager.Set( _page.Query.Page, _page.Pages );
		var lastGroup = "";
		for ( int k = 0; k < PageSize && k < _page.Items.Count; k++ )
		{
			var command = _page.Items[k] as SuperuserCommandDescriptor;
			if ( command is null ) continue;
			var group = SuperuserMenuCommandPages.GroupTitle( data, command.Name );
			if ( group != lastGroup )
			{
				lastGroup = group;
				_headingTitles[_pageNames.Count].Text = group;
				_headings[_pageNames.Count].Parent = _list;
			}
			var row = _rows[_pageNames.Count];
			_rowTitles[_pageNames.Count].Text = SuperuserCommandLine.Title( command.Name );
			_rowTexts[_pageNames.Count].Text = command.Description;
			var tip = "/" + command.Syntax();
			if ( command.Aliases.Count > 0 ) tip += "  ·  /" + string.Join( "  /", command.Aliases );
			row.Tooltip = tip;
			row.SetClass( "selected", command.Name == _selected );
			row.Parent = _list;
			_pageNames.Add( command.Name );
		}
		if ( _pageNames.Count > 0 ) return;
		_emptyText.Text = _page.State == "pending" ? "" : _page.State == "failed" ? _page.Problem : SuperuserLocale.Text( _query.Trim() != "" ? "No command matches." : "No commands you can run." );
		_empty.Parent = _list;
	}

	// The pool: a page of rows and a heading slot per row, made once
	void MakePool()
	{
		for ( int k = 0; k < PageSize; k++ )
		{
			var heading = new Sandbox.UI.Panel();
			heading.AddClass( "commands-group" );
			_headingTitles.Add( heading.AddChild( new Sandbox.UI.Label( "" ) ) );
			_headingTitles[k].AddClass( "commands-group-title" );
			_headings.Add( heading );
			var row = new Sandbox.UI.Panel();
			row.AddClass( "commands-row" );
			_rowTitles.Add( row.AddChild( new Sandbox.UI.Label( "" ) ) );
			_rowTitles[k].AddClass( "commands-row-name" );
			_rowTexts.Add( SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( "" ) ) ) );
			_rowTexts[k].AddClass( "commands-row-text" );
			row.TooltipClass = "superuser-tooltip";
			var slot = k;
			System.Action pick = () => { Picked( slot ); };
			row.AddEventListener( "onclick", pick );
			_rows.Add( row );
		}
		_empty = new Sandbox.UI.Panel();
		_empty.AddClass( "commands-empty-row" );
		_emptyText = _empty.AddChild( new Sandbox.UI.Label( "" ) );
		_emptyText.AddClass( "commands-empty" );
	}

	void Picked( int slot )
	{
		if ( slot < _pageNames.Count ) Select( _pageNames[slot], false );
	}

	// The picked command shows as picked: its row on the page drawn, else the page that holds it is asked for
	void ShowSelected()
	{
		for ( int i = 0; i < _pageNames.Count; i++ ) _rows[i].SetClass( "selected", _pageNames[i] == _selected );
		if ( _pageNames.Contains( _selected ) ) return;
		var at = SuperuserMenuCommandPages.IndexOf( SuperuserMenuSections.Data( _body ), _query, _selected );
		if ( at >= 0 && at / PageSize != _ask.Page ) Ask( at / PageSize );
	}

	// The command's form beside the list (what the last one held is kept for when it comes back); made again when
	// the commands changed (<paramref name="remake"/>), as its descriptor may have
	void Select( string name, bool remake )
	{
		if ( _form is not null )
		{
			_kept[_form.CommandName] = _form.Keep();
			if ( _form.CommandName == name && !remake ) return;
		}
		_detail.DeleteChildren( true );
		_form = null;
		_selected = name ?? "";
		ShowSelected();
		var data = SuperuserMenuSections.Data( _body );
		var command = Find( data, _selected );
		if ( command is null )
		{
			_detail.AddChild( new Sandbox.UI.Label( data.Commands().Count == 0 ? "" : SuperuserLocale.Text( "Pick a command on the left." ) ) ).AddClass( "commands-empty" );
			return;
		}
		SuperuserUiMemory.Set( LastKey, _selected );
		var kept = _kept.ContainsKey( _selected ) ? _kept[_selected] : null;
		_form = _detail.AddChild( new SuperuserCommandForm( command, data.CommandInfo( _selected ).Confirm, kept ) );
		SuperuserMotion.FadeIn( _form );
	}

	static SuperuserCommandDescriptor Find( SuperuserMenuData data, string name )
	{
		var commands = data.Commands();
		for ( int i = 0; i < commands.Count && i < MostCommands; i++ )
			if ( commands[i].Name == name ) return commands[i];
		return null;
	}

	bool Has( string name ) => Find( SuperuserMenuSections.Data( _body ), name ) is not null;

	// The first command listed (Superuser's own first)
	string FirstName()
	{
		var data = SuperuserMenuSections.Data( _body );
		var first = new SuperuserMenuQuery();
		first.List = SuperuserMenuCommandPages.List;
		var page = new SuperuserMenuPage();
		page.Query = first;
		SuperuserMenuCommandPages.Fill( data, page );
		var command = page.Items.Count > 0 ? page.Items[0] as SuperuserCommandDescriptor : null;
		return command is null ? "" : command.Name;
	}
}

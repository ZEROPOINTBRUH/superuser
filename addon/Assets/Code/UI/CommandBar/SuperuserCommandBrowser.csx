/// <summary>Private command results. Actions prepare a line; only Enter in the command bar runs it.</summary>
public sealed class SuperuserCommandBrowser : Sandbox.UI.Panel
{
	const int PageSize = 12;
	SuperuserModal _modal;
	SuperuserUserPickerField _search;
	Sandbox.UI.Label _count;
	Sandbox.UI.Panel _list;
	Sandbox.UI.Panel _detail;
	SuperuserPager _pager;
	SuperuserButton _use;
	List<SuperuserCommandDescriptor> _commands = new List<SuperuserCommandDescriptor>();
	List<SuperuserCommandDescriptor> _matches = new List<SuperuserCommandDescriptor>();
	List<JsonObject> _zones = new List<JsonObject>();
	Sandbox.UI.Panel _selected;
	string _line = "";
	string _query = "";
	string _typed = "";
	bool _areas;
	bool _focusPending = true;

	public static SuperuserModal Show( Sandbox.UI.Panel parent, SuperuserMenuData data, SuperuserMenuResult result )
	{
		if ( result.State != "ok" ) return null;
		var line = result.Command.TrimStart( '/', '!' ).ToLowerInvariant();
		if ( !line.StartsWith( "help" ) && !line.StartsWith( "propzone" ) ) return null;
		var words = SuperuserTokenizer.Tokenize( line ).Tokens;
		if ( words.Count == 0 ) return null;
		var areas = words[0] == "propzone" && words.Count >= 2 && words[1] == "list";
		if ( !areas && words[0] != "help" ) return null;
		if ( areas && (result.Listing is null || result.Listing["zones"] is not JsonArray) ) return null;
		var title = areas ? "Prop-free zones" : "Command guide";
		var subtitle = areas ? SuperuserMenuHostRows.Text( result.Listing, "map" ) : SuperuserLocale.Text( "Commands you can run on this server" );
		var modal = SuperuserModal.Open( parent, "l", SuperuserLocale.Text( title ), subtitle );
		modal.AddClass( "command-directory" );
		modal.StyleSheet.Load( "/Code/UI/CommandBar/SuperuserCommandBrowser.scss" );
		modal.Body.RemoveClass( "superuser-scroll" );
		var browser = modal.Body.AddChild( new SuperuserCommandBrowser() );
		browser.Build( modal, areas );
		if ( areas ) browser.Zones( result.Listing["zones"] as JsonArray );
		else browser.Help( data, words.Count > 1 ? words[1].TrimStart( '/', '!' ) : "" );
		return modal;
	}

	void Build( SuperuserModal modal, bool areas )
	{
		_modal = modal;
		_areas = areas;
		AddClass( "directory" );
		modal.SetClass( "areas", areas );
		var bar = AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		SuperuserIcons.Add( bar, "search" );
		_search = bar.AddChild( new SuperuserUserPickerField() );
		_search.AddClass( "superuser-search" );
		_search.MaxLength = 96;
		_search.Placeholder = SuperuserLocale.Text( areas ? "Search zones" : "Search commands, aliases or descriptions" );
		System.Func<string, bool> key = Key;
		_search.Keys = key;
		_count = Label( bar, "", "directory-count" );
		var content = AddChild<Sandbox.UI.Panel>( "directory-content" );
		_list = content.AddChild<Sandbox.UI.Panel>( "directory-list superuser-scroll" );
		if ( !areas ) _detail = content.AddChild<Sandbox.UI.Panel>( "directory-detail superuser-scroll" );
		System.Action release = () => { _search.Blur(); };
		modal.Layer.Closed = release;
	}

	bool Key( string button )
	{
		if ( button != "escape" ) return false;
		_modal.Close();
		return true;
	}

	static Sandbox.UI.Label Label( Sandbox.UI.Panel parent, string text, string style )
	{
		var label = parent.AddChild( new Sandbox.UI.Label( text ) );
		label.AddClass( style );
		return label;
	}

	void Help( SuperuserMenuData data, string wanted )
	{
		SuperuserMenuCommand.FillCatalog( data, _commands );
		if ( SuperuserLocale.IsEnabled() ) SuperuserLocalizationCommand.FillCatalog( data, _commands );
		_commands.Sort( ( a, b ) => string.CompareOrdinal( a.Name, b.Name ) );
		_pager = _modal.Footer.AddChild( new SuperuserPager() );
		System.Action<int> turn = page => { Page( page, "" ); };
		_pager.Changed = turn;
		System.Action use = () => { Prepare( _line ); };
		_use = _modal.AddAction( SuperuserLocale.Text( "Use command" ), "primary", use );
		Filter( wanted );
	}

	void Filter( string wanted )
	{
		_matches.Clear();
		var page = 0;
		var query = _query.TrimStart( '/', '!' );
		foreach ( var command in _commands )
		{
			if ( query != "" && !command.Name.Contains( query ) && !command.Description.ToLowerInvariant().Contains( query )
				&& !command.Aliases.Any( alias => alias.Contains( query ) ) ) continue;
			if ( command.Answers( wanted ) ) page = _matches.Count / PageSize;
			_matches.Add( command );
		}
		_count.Text = _matches.Count + " / " + _commands.Count;
		_pager.Set( page, (_matches.Count + PageSize - 1) / PageSize );
		Page( page, wanted );
	}

	void Page( int page, string wanted )
	{
		_list.DeleteChildren( true );
		_list.ScrollOffset = Vector2.Zero;
		_selected = null;
		_detail.DeleteChildren( true );
		_use.SetEnabled( _matches.Count > 0, SuperuserLocale.Text( "Select a command" ) );
		if ( _matches.Count == 0 ) Label( _list, SuperuserLocale.Text( "No matching commands." ), "directory-empty" );
		var first = page * PageSize;
		for ( int i = first; i < _matches.Count && i < first + PageSize; i++ )
			CommandRow( _matches[i], i == first || _matches[i].Answers( wanted ) );
	}

	void CommandRow( SuperuserCommandDescriptor command, bool selected )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "directory-command" );
		Label( row, "/" + command.Name, "directory-name" );
		SuperuserIcons.Add( row, "chevron-right" );
		System.Action pick = () => { SelectCommand( row, command ); };
		row.AddEventListener( "onclick", pick );
		if ( selected ) SelectCommand( row, command );
	}

	void SelectCommand( Sandbox.UI.Panel row, SuperuserCommandDescriptor command )
	{
		if ( _selected is not null ) _selected.RemoveClass( "selected" );
		_selected = row;
		row.AddClass( "selected" );
		_line = command.Name + " ";
		_detail.DeleteChildren( true );
		_detail.ScrollOffset = Vector2.Zero;
		Label( _detail, "/" + command.Syntax(), "directory-syntax" );
		Label( _detail, SuperuserLocale.Text( command.Description ), "directory-description" );
		var aliases = command.Aliases;
		if ( aliases.Count > 0 ) Label( _detail, SuperuserLocale.Text( "Aliases" ) + ": /" + string.Join( ", /", aliases ), "directory-meta" );
		var arguments = command.Arguments;
		foreach ( var arg in arguments )
		{
			var block = _detail.AddChild<Sandbox.UI.Panel>( "directory-argument" );
			var head = block.AddChild<Sandbox.UI.Panel>( "directory-head" );
			Label( head, arg.Name, "directory-name" );
			Label( head, SuperuserLocale.Text( arg.IsOptional ? "Optional" : "Required" ), "directory-meta" );
			Label( block, SuperuserLocale.Text( arg.Description ), "directory-description" );
			Label( block, SuperuserArgumentParser.Expected( arg ), "directory-meta" );
		}
	}

	void Zones( JsonArray items )
	{
		for ( int i = 0; i < items.Count && i < SuperuserCompletion.MaximumZones; i++ )
			if ( items[i] is JsonObject zone && SuperuserKey.IsValid( SuperuserMenuHostRows.Text( zone, "name" ) ) ) _zones.Add( zone );
		_zones.Sort( ( a, b ) => string.CompareOrdinal( SuperuserMenuHostRows.Text( a, "name" ), SuperuserMenuHostRows.Text( b, "name" ) ) );
		Label( _modal.Footer, SuperuserLocale.Text( "Review the command, then press Enter." ), "directory-note" );
		System.Action create = () => { Prepare( "propzone edit " ); };
		_modal.AddAction( SuperuserLocale.Text( "New zone" ), "primary", create );
		ZoneRows();
	}

	void ZoneRows()
	{
		_list.DeleteChildren( true );
		_list.ScrollOffset = Vector2.Zero;
		var shown = 0;
		foreach ( var zone in _zones )
		{
			var name = SuperuserMenuHostRows.Text( zone, "name" );
			if ( !name.Contains( _query ) ) continue;
			ZoneRow( zone, name );
			shown++;
		}
		_count.Text = shown + " / " + _zones.Count;
		if ( shown == 0 ) Label( _list, SuperuserLocale.Text( _zones.Count == 0 ? "No zones saved on this map. Choose New zone to draw one." : "No matching zones." ), "directory-empty" );
	}

	void ZoneRow( JsonObject zone, string name )
	{
		var row = _list.AddChild<Sandbox.UI.Panel>( "directory-zone" );
		var color = SuperuserMenuHostRows.Text( zone, "color" );
		row.AddChild<Sandbox.UI.Panel>( "directory-color" ).Style.BackgroundColor = SuperuserColours.Parse( color ) ?? Color.White;
		var words = row.AddChild<Sandbox.UI.Panel>( "directory-words" );
		Label( words, name, "directory-name" );
		var points = SuperuserMenuHostRows.Text( zone, "points" );
		var height = SuperuserMenuHostRows.Text( zone, "height" );
		Label( words, color + "    " + points + " points    " + height + " units high", "directory-meta" );
		System.Action edit = () => { Prepare( "propzone edit " + name ); };
		System.Action remove = () => { Prepare( "propzone remove " + name ); };
		row.AddChild( new SuperuserButton( SuperuserLocale.Text( "Edit" ), "secondary", edit ) );
		row.AddChild( new SuperuserIconButton( "delete", SuperuserLocale.Text( "Prepare removal" ), "", remove ) );
	}

	void Prepare( string line )
	{
		_modal.Close();
		SuperuserCommandBar.Open( Game.ActiveScene, line );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _focusPending && _search.Box.Rect.Width > 0f && !_modal.Layer.IsClosing )
		{
			_focusPending = false;
			_search.Focus();
		}
		var text = _search.Text ?? "";
		if ( text == _typed ) return;
		_typed = text;
		_query = text.Trim().ToLowerInvariant();
		if ( _areas ) ZoneRows();
		else Filter( "" );
	}
}

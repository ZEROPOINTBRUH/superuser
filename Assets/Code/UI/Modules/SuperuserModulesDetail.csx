/// <summary>
/// One module's details, in place of the table (Escape or the back arrow returns): its name, version, author and
/// source, its state in coloured words and its switch, what it does; then, problems first, its errors, the blocks it
/// adds to its own page (<see cref="SuperuserModulePanel"/>, while it runs), its settings
/// (from the settings object it exposes, one row each, changed on the host with an Undo), the modules it needs and
/// that need it, what it added (commands, permissions, menu sections to open), and its documentation.
/// </summary>
public sealed class SuperuserModulesDetail : Sandbox.UI.Panel
{
	const int CollapseAboveGroups = 3;
	const int SearchAboveSettings = 8;
	const int MostSettings = 512;
	const int MostSections = 16;
	const int MostPanels = 8;
	const int MostPanelTypes = 256;
	const int MostPanelDescendants = 4096;

	SuperuserModulesSection _section;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _facts;
	Sandbox.UI.Panel _sectionActions;
	Sandbox.UI.Label _state;
	Sandbox.UI.Label _description;
	SuperuserToggle _toggle;
	Sandbox.UI.Panel _scroll;
	Sandbox.UI.Panel _problems;
	Sandbox.UI.Panel _info;
	Sandbox.UI.Panel _settingsHolder;
	Sandbox.UI.Panel _searchHolder;
	Sandbox.UI.Panel _panelsHolder;
	List<SuperuserModulePanel> _panels = new List<SuperuserModulePanel>();
	string _panelsFor = "";
	SuperuserTextField _search;
	List<SuperuserPropertySection> _groups = new List<SuperuserPropertySection>();
	List<SuperuserMenuSettingRow> _settingRows = new List<SuperuserMenuSettingRow>();
	List<string> _settingKeys = new List<string>();
	string _module = "";
	string _settingsShape = "";
	string _query = "";
	string _tone = "";
	int _stamp = -1;
	bool _other;
	public SuperuserModulesDetail( SuperuserModulesSection section )
	{
		_section = section;
		AddClass( "modules-detail" );
		var head = AddChild<Sandbox.UI.Panel>( "modules-head" );
		System.Action back = () => { _section.Open( "" ); };
		head.AddChild( new SuperuserIconButton( "arrow-left", SuperuserLocale.Text( "Back to all modules" ), "Esc", back ) );
		var words = head.AddChild<Sandbox.UI.Panel>( "modules-head-words" );
		_title = words.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "modules-title" );
		_facts = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_facts.AddClass( "modules-facts" );
		_sectionActions = head.AddChild<Sandbox.UI.Panel>( "modules-head-actions" );
		var switchHolder = head.AddChild<Sandbox.UI.Panel>( "modules-head-switch" );
		_state = switchHolder.AddChild( new Sandbox.UI.Label( "" ) );
		_state.AddClass( "modules-state-words" );
		_toggle = switchHolder.AddChild( new SuperuserToggle() );
		System.Action<bool> flipped = on => { _section.Switched( _module, on ); };
		_toggle.Changed = flipped;
		_scroll = AddChild<Sandbox.UI.Panel>( "modules-scroll" );
		_scroll.AddClass( "superuser-scroll" );
		_scroll.CanDragScroll = false;
		_description = _scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_description.AddClass( "modules-text" );
		_problems = _scroll.AddChild<Sandbox.UI.Panel>( "modules-info" );
		// The settings search comes first, above the module's own blocks, so it never moves as they grow
		_searchHolder = _scroll.AddChild<Sandbox.UI.Panel>( "modules-settings" );
		_searchHolder.Style.Display = Sandbox.UI.DisplayMode.None;
		_panelsHolder = _scroll.AddChild<Sandbox.UI.Panel>( "modules-settings" );
		_settingsHolder = _scroll.AddChild<Sandbox.UI.Panel>( "modules-settings" );
		_info = _scroll.AddChild<Sandbox.UI.Panel>( "modules-info" );
	}

	/// <summary>Opens module <paramref name="id"/>: its details are asked from the host (shown at the next <see cref="Pulse"/>).</summary>
	public void Open( string id )
	{
		if ( id == _module ) return;
		HidePanels();
		_module = id;
		_other = true;
		_stamp = -1;
		var data = SuperuserMenuSections.Data( this );
		var summary = SuperuserModulesRules.Find( data, id );
		_title.Text = summary is null ? id : summary.Title;
		_facts.Text = SuperuserLocale.Text( "Loading..." );
		_description.Text = "";
		_sectionActions.DeleteChildren( true );
		_problems.DeleteChildren( true );
		_info.DeleteChildren( true );
		_settingsHolder.DeleteChildren( true );
		_searchHolder.DeleteChildren( true );
		_searchHolder.Style.Display = Sandbox.UI.DisplayMode.None;
		_search = null;
		_query = "";
		_groups.Clear();
		_settingRows.Clear();
		_settingKeys.Clear();
		_settingsShape = "";
	}

	/// <summary>Updates the filter as the user types: the settings and the property sections in the module's own blocks.</summary>
	public void FilterSearch()
	{
		if ( _search is null ) return;
		var query = (_search.Text ?? "").Trim().ToLowerInvariant();
		if ( query == _query ) return;
		_query = query;
		for ( int i = 0; i < _groups.Count; i++ ) _groups[i].Filter( _query );
		var seen = 0;
		foreach ( var child in _panelsHolder.Descendants )
		{
			if ( ++seen > MostPanelDescendants ) break;
			var section = child as SuperuserPropertySection;
			if ( section is not null ) section.Filter( _query );
		}
	}

	/// <summary>Clears the settings search if non-empty; true when cleared.</summary>
	public bool ClearSearch()
	{
		if ( _search is null || (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		FilterSearch();
		return true;
	}

	/// <summary>The data changed: the module's details (asked again when its list changed) and its settings show it.</summary>
	public void Pulse( SuperuserMenuData data )
	{
		if ( _module == "" ) return;
		var query = new SuperuserMenuQuery();
		query.List = "module";
		query.Key = _module;
		var page = data.Page( query );
		if ( page is not null && page.State == "failed" ) _facts.Text = page.Problem;
		var module = page is null || page.State != "ok" || page.Items.Count == 0 ? null : page.Items[0] as SuperuserMenuModule;
		if ( module is not null && page.Stamp != _stamp )
		{
			_stamp = page.Stamp;
			Show( data, module );
		}
		else if ( module is not null && _panelsFor == "" ) ShowPanels( module );
		if ( _settingsShape != "" || _other ) ShowSettings( data, _module, _other );
		_other = false;
	}

	void Show( SuperuserMenuData data, SuperuserMenuModule module )
	{
		_title.Text = module.Title != "" ? module.Title : module.Id;
		_facts.Text = SuperuserLocale.Format( "Version {0}, by {1} ({2})", module.Version, module.Author, SuperuserLocale.Text( module.Source == "workshop" ? "Workshop" : "Bundled" ) );
		_description.Text = SuperuserLocale.Text( module.Description );
		_state.Text = SuperuserModulesRules.StateWords( module );
		var tone = SuperuserModulesRules.Tone( module );
		if ( _tone != "" ) _state.RemoveClass( _tone );
		_state.AddClass( tone );
		_tone = tone;
		_toggle.Set( module.Enabled, false );
		_toggle.SetClass( "hidden", !data.Has( SuperuserPermissions.ModulesManage ) );
		ShowSectionActions( module );
		_problems.DeleteChildren( true );
		_info.DeleteChildren( true );
		Problems( module );
		ShowPanels( module );
		SuperuserModulesParts.Needs( _info, data, module );
		SuperuserModulesParts.Added( _info, this, module );
		SuperuserModulesParts.Docs( _info, this, module );
	}

	void ShowSectionActions( SuperuserMenuModule module )
	{
		_sectionActions.DeleteChildren( true );
		if ( !module.Running ) return;
		var sections = SuperuserModulesParts.ModuleSections( this, module.Id );
		for ( int i = 0; i < sections.Count && i < MostSections; i++ )
		{
			var id = sections[i].Id;
			var title = sections[i].Section.Title();
			System.Action go = () => { SuperuserMenuSections.Go( this, id, "" ); };
			_sectionActions.AddChild( new SuperuserButton( SuperuserLocale.Format( "Open {0}", title, null, null ), "secondary", go ) );
		}
	}

	/// <summary>Once a frame while the page shows: the module's own blocks update.</summary>
	public void UpdatePanels()
	{
		// A module's block that throws stops updating; it never takes the Modules page down with it
		for ( int i = _panels.Count - 1; i >= 0; i-- )
		{
			try { _panels[i].Update(); }
			catch ( Exception e )
			{
				Log.Warning( "Superuser modules: " + _panels[i].GetType().Name + " failed to update: " + e.Message );
				Hide( _panels[i] );
				_panels.RemoveAt( i );
			}
		}
	}

	/// <summary>The page left the screen: the module's blocks stop what they started, and are made again next time.</summary>
	public void HidePanels()
	{
		for ( int i = 0; i < _panels.Count; i++ ) Hide( _panels[i] );
		_panels.Clear();
		_panelsHolder.DeleteChildren( true );
		_panelsFor = "";
	}

	// The blocks the module adds to its page, made once per opening while it runs, in their order
	void ShowPanels( SuperuserMenuModule module )
	{
		if ( !module.Running )
		{
			if ( _panels.Count > 0 ) HidePanels();
			return;
		}

		if ( _panelsFor == module.Id ) return;
		HidePanels();
		_panelsFor = module.Id;
		var seen = 0;
		foreach ( var type in TypeLibrary.GetTypes<SuperuserModulePanel>() )
		{
			if ( ++seen > MostPanelTypes || _panels.Count >= MostPanels ) break;
			var name = type.ToString();
			if ( name == "SuperuserModulePanel" ) continue;
			var panel = MakePanel( name );
			if ( panel is null || panel.Module() != module.Id ) continue;
			var at = 0;
			while ( at < _panels.Count && _panels[at].Order() <= panel.Order() ) at++;
			_panels.Insert( at, panel );
		}

		for ( int i = 0; i < _panels.Count; i++ )
		{
			var column = _panelsHolder.AddChild<Sandbox.UI.Panel>();
			column.Style.FlexDirection = FlexDirection.Column;
			try { _panels[i].Build( column ); }
			catch ( Exception e ) { Log.Warning( "Superuser modules: " + _panels[i].GetType().Name + " failed to build: " + e.Message ); }
		}

		// New blocks start unfiltered: a search already typed applies to them on the next update
		_query = "";
	}

	static void Hide( SuperuserModulePanel panel )
	{
		try { panel.Hidden(); }
		catch ( Exception e ) { Log.Warning( "Superuser modules: " + panel.GetType().Name + " failed to stop: " + e.Message ); }
	}

	static SuperuserModulePanel MakePanel( string name )
	{
		try { return TypeLibrary.Create<SuperuserModulePanel>( name ); }
		catch ( Exception e )
		{
			Log.Warning( "Superuser modules: couldn't make " + name + ": " + e.Message );
			return null;
		}
	}

	// Why it failed and its errors, in red, before anything else
	void Problems( SuperuserMenuModule module )
	{
		if ( module.Problem == "" && module.Errors.Count == 0 ) return;
		var part = SuperuserModulesParts.Part( _problems, SuperuserLocale.Text( "Problems" ) );
		if ( module.Problem != "" ) SuperuserModulesParts.Line( part, module.Problem, "error" );
		for ( int i = 0; i < module.Errors.Count && i < 16; i++ ) SuperuserModulesParts.Line( part, module.Errors[i], "error" );
	}

	// Its settings: rows made once (again only when its set of settings changes), values refreshed in place
	void ShowSettings( SuperuserMenuData data, string id, bool other )
	{
		var settings = data.Settings();
		var shape = id;
		for ( int i = 0; i < settings.Count && i < MostSettings; i++ )
			if ( settings[i].Section == id ) shape += "|" + settings[i].Key + ":" + settings[i].Group;
		if ( other || shape != _settingsShape || _settingRows.Count == 0 && shape != id )
		{
			_settingsShape = shape;
			Rebuild( settings, id );
			return;
		}
		for ( int i = 0; i < _settingRows.Count; i++ )
		{
			var setting = Setting( settings, _settingKeys[i] );
			if ( setting is not null ) _settingRows[i].Show( setting.Value );
		}
	}

	void Rebuild( List<SuperuserMenuSetting> settings, string id )
	{
		_settingsHolder.DeleteChildren( true );
		_searchHolder.DeleteChildren( true );
		_searchHolder.Style.Display = Sandbox.UI.DisplayMode.None;
		_search = null;
		_query = "";
		_groups.Clear();
		_settingRows.Clear();
		_settingKeys.Clear();
		var matching = Collect( settings, id );
		if ( matching.Count == 0 ) return;
		var groupCount = CountGroups( matching );
		if ( matching.Count > SearchAboveSettings ) BuildSearch();
		var collapseRest = groupCount > CollapseAboveGroups;
		for ( int i = 0; i < matching.Count && i < MostSettings; i++ )
		{
			var title = matching[i].Group != "" ? matching[i].Group : "Settings";
			var group = Group( title, collapseRest );
			var keeper = Keeper( SuperuserMenuSettingRow.Make( matching[i], group ) );
			if ( keeper is null ) continue;
			_settingRows.Add( keeper );
			_settingKeys.Add( matching[i].Key );
		}
	}

	void BuildSearch()
	{
		_searchHolder.Style.Display = null;
		var well = _searchHolder.AddChild<Sandbox.UI.Panel>( "superuser-search-field modules-settings-search" );
		SuperuserIcons.Add( well, "search" );
		_search = well.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-search" );
		_search.Placeholder = SuperuserLocale.Text( "Search settings" );
		_search.MaxLength = 64;
	}

	static List<SuperuserMenuSetting> Collect( List<SuperuserMenuSetting> settings, string id )
	{
		var matching = new List<SuperuserMenuSetting>();
		for ( int i = 0; i < settings.Count && i < MostSettings; i++ )
			if ( settings[i].Section == id ) matching.Add( settings[i] );
		return matching;
	}

	static int CountGroups( List<SuperuserMenuSetting> matching )
	{
		var seen = new HashSet<string>();
		for ( int i = 0; i < matching.Count && i < MostSettings; i++ )
			seen.Add( matching[i].Group != "" ? matching[i].Group : "Settings" );
		return seen.Count;
	}

	SuperuserPropertySection Group( string title, bool collapseRest )
	{
		for ( int i = 0; i < _groups.Count; i++ )
			if ( _groups[i].Title == title ) return _groups[i];
		var open = !collapseRest || _groups.Count == 0;
		var group = _settingsHolder.AddChild( new SuperuserPropertySection( title, open ) );
		_groups.Add( group );
		return group;
	}

	// The SuperuserMenuSettingRow inside a setting's property row (it takes new values from the host)
	static SuperuserMenuSettingRow Keeper( SuperuserPropertyRow row )
	{
		foreach ( var child in row.Children )
			if ( child is SuperuserMenuSettingRow keeper ) return keeper;
		return null;
	}

	static SuperuserMenuSetting Setting( List<SuperuserMenuSetting> settings, string key )
	{
		for ( int i = 0; i < settings.Count && i < 512; i++ )
			if ( settings[i].Key == key ) return settings[i];
		return null;
	}
}

/// <summary>
/// Settings. The Menu group is this admin's own (kept on their machine): the menu key, whether holding it peeks,
/// freezing movement while the menu is open, and reduced motion. Then the server's settings the admin may see (the
/// data's settings for this section), one group each, shown with <see cref="SuperuserMenuSettingRow"/>; a search field
/// filters every group. Rebuilt only when the list of settings changes; new values from the host just update the rows.
/// </summary>
public sealed class SuperuserSettingsSection : SuperuserMenuSection
{
	const string PeekKey = "menu/peek";
	const string FreezeKey = "menu/freeze";
	const string ReduceMotionKey = "menu/reduce-motion";
	const int MostSettings = 512;

	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _server;
	SuperuserSettingsBar _bar;
	Sandbox.UI.Panel _scroll;
	SuperuserPropertyRow _reveal;
	SuperuserPropertySection _menu;
	List<SuperuserPropertySection> _groups = new List<SuperuserPropertySection>();
	List<SuperuserMenuSetting> _shown = new List<SuperuserMenuSetting>();
	List<SuperuserPropertyRow> _rows = new List<SuperuserPropertyRow>();
	string _shape = "";
	int _version = -1;

	public override string Id() => "settings";
	public override string Title() => SuperuserLocale.Text( "Settings" );
	public override string Icon() => "settings";
	public override int Order() => 40;
	public override float PopWidth() => 600f;
	public override float PopHeight() => 520f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "settings" );
		_bar = body.AddChild( new SuperuserSettingsBar() );
		_scroll = body.AddChild<Sandbox.UI.Panel>( "superuser-scroll" );
		_bar.Bind( _scroll );
		_menu = _scroll.AddChild( new SuperuserPropertySection( "Menu", false ) );
		_menu.AsCategory( "local", "", false );
		_menu.SetTip( SuperuserLocale.Text( "Local preferences for this menu." ) );
		var key = _menu.Add( new SuperuserPropertyRow( SuperuserLocale.Text( "Menu key" ), "key" ) );
		var field = new SuperuserMenuKeyField();
		key.AddControl( field );
		System.Func<bool> changed = field.IsCustomized;
		System.Action reset = field.ResetKey;
		key.ChangedWhen = changed;
		key.ResetWith = reset;
		key.SetTip( SuperuserLocale.Text( "Tap to open or close the menu. Function keys are reserved by the game." ) );
		if ( SuperuserLocale.IsEnabled() ) AddLanguage();
		System.Action<bool> peek = on => { SuperuserUiMemory.SetFlag( PeekKey, on ); };
		AddToggle( SuperuserLocale.Text( "Hold key to peek" ), PeekKey, true, SuperuserLocale.Text( "Hold the menu key to keep the menu open until released." ), peek );
		System.Action<bool> freeze = on => { SuperuserUiMemory.SetFlag( FreezeKey, on ); };
		AddToggle( SuperuserLocale.Text( "Freeze movement while open" ), FreezeKey, false, SuperuserLocale.Text( "Lock player movement while the menu is open." ), freeze );
		System.Action<bool> calm = on =>
		{
			var root = SuperuserMenuSections.Root( _body );
			if ( root is not null ) root.SetReduceMotion( on );
		};
		AddToggle( SuperuserLocale.Text( "Reduce motion" ), ReduceMotionKey, false, SuperuserLocale.Text( "Use simple fades instead of slide animations." ), calm );
		_server = _scroll.AddChild<Sandbox.UI.Panel>( "settings-categories" );
		_bar.Refresh();
	}

	void AddLanguage()
	{
		var row = _menu.Add( new SuperuserPropertyRow( SuperuserLocale.Text( "Language" ), "dropdown" ) );
		row.SetTip( SuperuserLocale.Text( "Display language for this admin menu." ) );
		var dropdown = row.AddDropdown();
		dropdown.Add( "", SuperuserLocale.Format( "Server default ({0})", SuperuserLocale.NativeName( SuperuserLocale.ServerDefault() ), null, null ) );
		var codes = SuperuserLocale.Codes();
		for ( int i = 0; i < codes.Count && i < SuperuserLocale.LanguageCount; i++ )
			dropdown.Add( codes[i], SuperuserLocale.NativeName( codes[i] ) );
		dropdown.Default = "";
		dropdown.Set( SuperuserLocale.OverrideCode(), false );
		System.Action<string> changed = value => { SuperuserLocaleMemory.Set( value == "" ? "default" : value ); };
		dropdown.Changed = changed;
	}

	void AddToggle( string title, string memoryKey, bool fallback, string tip, System.Action<bool> changed )
	{
		var row = _menu.Add( new SuperuserPropertyRow( title, "toggle" ) );
		row.SetTip( tip );
		var toggle = row.AddToggle();
		toggle.Default = fallback;
		toggle.Set( SuperuserUiMemory.GetFlag( memoryKey, fallback ), false );
		toggle.Changed = changed;
	}

	public override void Shown()
	{
		_version = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		if ( _reveal is not null && _reveal.IsValid() && _reveal.Box.Rect.Height > 0f )
		{
			_scroll.ScrollIntoView( _reveal.Box.Rect );
			SuperuserMotion.Glow( _reveal );
			_reveal = null;
		}
		var data = SuperuserMenuSections.Data( _body );
		var version = data.Version();
		if ( version == _version ) return;
		_version = version;
		var settings = data.Settings();
		var shape = Shape( settings );
		if ( shape != _shape )
		{
			_shape = shape;
			BuildServer( settings );
			_bar.Refresh();
			return;
		}
		for ( int i = 0; i < _shown.Count; i++ )
		{
			var fresh = Setting( settings, _shown[i].Key );
			if ( fresh is null ) continue;
			_shown[i] = fresh;
			Keeper( _rows[i] )?.Show( fresh.Value );
		}
	}

	static SuperuserMenuSetting Setting( List<SuperuserMenuSetting> settings, string key )
	{
		for ( int i = 0; i < settings.Count && i < MostSettings; i++ )
			if ( settings[i].Key == key ) return settings[i];
		return null;
	}

	// Which settings there are, in order (their values aside): a change in it rebuilds the groups
	static string Shape( List<SuperuserMenuSetting> settings )
	{
		var shape = "";
		for ( int i = 0; i < settings.Count && i < MostSettings; i++ )
			if ( settings[i].Section == "settings" ) shape += settings[i].Key + "|" + settings[i].Group + "|" + settings[i].Kind + ";";
		return shape;
	}

	void BuildServer( List<SuperuserMenuSetting> settings )
	{
		_server.DeleteChildren( true );
		_groups.Clear();
		_shown.Clear();
		_rows.Clear();
		for ( int band = 0; band < 4; band++ )
			for ( int i = 0; i < settings.Count && i < MostSettings; i++ )
			{
				var setting = settings[i];
				if ( setting.Section != "settings" || Band( setting.Key ) != band ) continue;
				var title = setting.Group != "" ? setting.Group : "Server";
				if ( band == 0 && !title.StartsWith( "Sandbox" ) ) title = SuperuserLocale.Text( "Sandbox" ) + ": " + title;
				var group = Group( title, setting.Key );
				_shown.Add( setting );
				_rows.Add( SuperuserMenuSettingRow.Make( setting, group ) );
			}
	}

	// Sandbox engine, then protection, then gameplay defaults, then the rest. Checks stay on their module page.
	static int Band( string key )
	{
		key = key ?? "";
		if ( key.StartsWith( "sandbox." ) ) return 0;
		if ( key.StartsWith( "propprotection." ) ) return 1;
		if ( key.StartsWith( "gameplay." ) ) return 2;
		return 3;
	}

	SuperuserPropertySection Group( string title, string key )
	{
		for ( int i = 0; i < _groups.Count; i++ )
			if ( _groups[i].Title == title ) return _groups[i];
		var group = _server.AddChild( new SuperuserPropertySection( title, false ) );
		group.AsCategory( "settings", key, false );
		_groups.Add( group );
		return group;
	}

	static SuperuserMenuSettingRow Keeper( SuperuserPropertyRow row )
	{
		var count = row.ChildrenCount;
		for ( int i = 0; i < count; i++ )
			if ( row.GetChild( i, false ) is SuperuserMenuSettingRow keeper ) return keeper;
		return null;
	}

	/// <summary>Shows the row of setting <paramref name="key"/> (or the Menu row whose title holds its words), with a brief glow.</summary>
	public override void Open( string key )
	{
		if ( _menu is null || (key ?? "") == "" ) return;
		_bar.Clear();
		for ( int i = 0; i < _shown.Count; i++ )
		{
			if ( _shown[i].Key != key ) continue;
			var group = _rows[i].Parent.Parent as SuperuserPropertySection;
			if ( group is not null ) group.SetOpen( true );
			_reveal = _rows[i];
			return;
		}
		var words = key.Replace( "menu.", "" ).Replace( '_', ' ' ).ToLowerInvariant();
		for ( int i = 0; i < _menu.Rows.Count; i++ )
		{
			if ( !_menu.Rows[i].Title.ToLowerInvariant().Contains( words ) ) continue;
			_menu.SetOpen( true );
			_reveal = _menu.Rows[i];
			return;
		}
	}

	/// <summary>Escape clears the search first.</summary>
	public override bool Back() => _bar is not null && _bar.Clear();
}

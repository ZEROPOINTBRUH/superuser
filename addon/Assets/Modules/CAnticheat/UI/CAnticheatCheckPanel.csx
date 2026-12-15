/// <summary>
/// One check's window: what it catches, its switch and action, its basic settings (advanced folded),
/// its exemptions, and its recent flags a page of 20 at a time (a click opens the flag's evidence); Reset puts its
/// settings back to the preset in force. Refreshes itself when the menu's data changes, only while on screen.
/// </summary>
public sealed class CAnticheatCheckPanel : Sandbox.UI.Panel
{
	SuperuserWindow _window;
	Sandbox.UI.Label _description;
	Sandbox.UI.Label _state;
	CAnticheatSettingGroup _main;
	CAnticheatSettingGroup _basic;
	CAnticheatSettingGroup _advanced;
	CAnticheatSettingGroup _exempt;
	SuperuserTable _flags;
	SuperuserPager _pager;
	SuperuserButton _reset;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	int _version = -1;
	int _stamp = -1;

	/// <summary>The check it shows.</summary>
	public string Check { get; private set; }

	/// <summary>Opens a window for check <paramref name="check"/> on the menu holding <paramref name="anyPanel"/>.</summary>
	public static CAnticheatCheckPanel Open( Sandbox.UI.Panel anyPanel, string check )
	{
		var window = new SuperuserWindow( check, "superuser/windows/canticheat-" + check + ".json", 460, 380, 620, 660, true );
		window.StyleSheet.Load( CAnticheatUi.StyleSheet );
		window.AddClass( "canticheat" );
		var panel = window.Body.AddChild( new CAnticheatCheckPanel( window, check ) );
		System.Action close = panel.Close;
		window.AddClose( close );
		SuperuserMenuSections.Adopt( anyPanel, window );
		return panel;
	}

	CAnticheatCheckPanel( SuperuserWindow window, string check )
	{
		_window = window;
		Check = check;
		AddClass( "ac-check" );
		_query.List = "canticheat.flags";
		_query.Key = check;
		var scroll = AddChild<Sandbox.UI.Panel>( "ac-scroll" );
		_description = scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_description.AddClass( "ac-text" );
		_state = scroll.AddChild( new Sandbox.UI.Label( "" ) );
		_state.AddClass( "ac-state" );
		var group = "canticheat." + check;
		_main = new CAnticheatSettingGroup( scroll, "Check", true, "" );
		_main.SetKeys( new List<string> { group + ".on", group + ".action" } );
		_basic = new CAnticheatSettingGroup( scroll, "Settings", true, "What counts as a flag." );
		_advanced = new CAnticheatSettingGroup( scroll, "Advanced", false, "Fine tuning; the presets cover most servers." );
		_exempt = new CAnticheatSettingGroup( scroll, "Exemptions", false, "Ranks and players this check doesn't look at (besides CAnticheat's own exemptions)." );
		_exempt.SetKeys( new List<string> { group + ".exempt.groups", group + ".exempt.players" } );
		BuildFlags( scroll );
		System.Action reset = Reset;
		_reset = window.Footer.AddChild( new SuperuserButton( SuperuserLocale.Text( "Reset" ), "secondary", reset ) );
		_reset.Tooltip = "Puts this check's settings back to the preset in force (Standard when custom). Its switch, action and exemptions stay.";
	}

	void BuildFlags( Sandbox.UI.Panel scroll )
	{
		scroll.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Recent flags" ) ) ).AddClass( "ac-heading" );
		_flags = scroll.AddChild( new SuperuserTable() );
		_flags.AddColumn( SuperuserLocale.Text( "When" ), 90, false, false );
		_flags.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 170, false );
		_flags.AddColumn( SuperuserLocale.Text( "Reason" ), 0, false, false );
		_flags.AddColumn( SuperuserLocale.Text( "Outcome" ), 150, false, false );
		_flags.Empty = SuperuserLocale.Text( "No flags yet" );
		System.Action<string> open = Evidence;
		_flags.SelectionChanged = open;
		_pager = scroll.AddChild( new SuperuserPager() );
		System.Action<int> turned = page => { _query.Page = page; _stamp = -1; _version = -1; };
		_pager.Changed = turned;
	}

	public void Close()
	{
		if ( _window is not null && _window.IsValid() ) _window.Delete( true );
	}

	public void Front()
	{
		var parent = _window.Parent;
		if ( parent is not null ) parent.SetChildIndex( _window, parent.ChildrenCount - 1 );
	}

	/// <summary>The checks page arrived: its row gives the title, texts, setting keys and sensitivity.</summary>
	public void Take( SuperuserMenuPage checks )
	{
		JsonObject row = null;
		for ( int i = 0; checks is not null && i < checks.Items.Count && row is null; i++ )
		{
			var item = checks.Items[i] as JsonObject;
			if ( item is not null && CAnticheatUi.Text( item, "id" ) == Check ) row = item;
		}

		if ( row is null ) return;
		_window.Title = "CAnticheat: " + SuperuserLocale.Text( CAnticheatUi.Text( row, "title" ) );
		_description.Text = CAnticheatUi.Text( row, "description" );
		var sensitivity = CAnticheatUi.Text( row, "sensitivity" );
		var flags = (long)CAnticheatUi.Number( row, "flags24h" );
		_state.Text = $"{CAnticheatUi.Preset( sensitivity )} sensitivity, {flags} flags in 24 h";
		_basic.SetKeys( Keys( row, "basic" ) );
		var advanced = Keys( row, "advanced" );
		advanced.Add( "canticheat." + Check + ".strikes" );
		_advanced.SetKeys( advanced );
		_version = -1;
	}

	static List<string> Keys( JsonObject row, string name )
	{
		var keys = new List<string>();
		var array = row[name] as JsonArray;
		for ( int i = 0; array is not null && i < array.Count && i < 64; i++ ) keys.Add( array[i].GetValue<string>() );
		return keys;
	}

	public override void Tick()
	{
		base.Tick();
		var data = SuperuserMenuSections.Data( this );
		if ( data.Version() == _version ) return;
		_version = data.Version();
		_main.Refresh( data );
		_basic.Refresh( data );
		_advanced.Refresh( data );
		_exempt.Refresh( data );
		ShowFlags( data.Page( _query ) );
	}

	void ShowFlags( SuperuserMenuPage page )
	{
		if ( page.Stamp == _stamp ) return;
		_stamp = page.Stamp;
		if ( page.State == "failed" ) _flags.Empty = "The server didn't send the flags: " + page.Problem;
		_rows.Clear();
		for ( int i = 0; i < page.Items.Count; i++ )
		{
			var item = page.Items[i] as JsonObject;
			if ( item is not null ) _rows.Add( FlagRow( item ) );
		}

		_flags.SetRows( _rows );
		_pager.Set( _query.Page, page.Pages );
	}

	/// <summary>One flag as a table row (also the evidence window's list).</summary>
	public static SuperuserTableRow FlagRow( JsonObject item )
	{
		var row = new SuperuserTableRow();
		row.Key = CAnticheatUi.Text( item, "id" );
		var at = (long)CAnticheatUi.Number( item, "at" );
		var action = CAnticheatUi.Text( item, "action" );
		var dry = CAnticheatUi.Flag( item, "dryRun" );
		var failed = CAnticheatUi.Text( item, "failed" );
		row.Cells = new List<string> { CAnticheatUi.Ago( at ), CAnticheatUi.Text( item, "name" ), CAnticheatUi.Text( item, "reason" ), CAnticheatUi.Outcome( action, dry, failed ) };
		row.SteamIds = new List<string> { "", CAnticheatUi.Text( item, "steamId" ), "", "" };
		row.Tones = new List<string> { "muted", "", "", CAnticheatUi.Tone( action, dry ) };
		row.Tips = new List<string> { CAnticheatUi.Exact( at ), CAnticheatUi.Text( item, "steamId" ), CAnticheatUi.Text( item, "reason" ),
			(failed == "" ? "" : failed + "\n") + CAnticheatUi.Strikes( item ) + (CAnticheatUi.Flag( item, "evidence" ) ? "\nClick for the evidence." : "\nIts evidence is gone (only the newest flags keep it).") };
		return row;
	}

	void Evidence( string key )
	{
		if ( key == "" ) return;
		_flags.Select( "" );
		CAnticheatEvidencePanel.Show( this, key );
	}

	// Back to the preset in force (Standard when the settings are custom); action and exemptions stay
	void Reset()
	{
		var data = SuperuserMenuSections.Data( this );
		var summary = data.Page( Summary() );
		var preset = CAnticheatUi.Text( CAnticheatUi.Item( summary, 0 ), "preset" );
		var to = preset == "lenient" || preset == "strict" ? preset : "standard";
		SuperuserMenuSections.Change( this, $"preset load canticheat {to} canticheat.{Check}", $"{_window.Title}: settings back to {CAnticheatUi.Preset( to )}", "preset load canticheat previous" );
	}

	static SuperuserMenuQuery Summary()
	{
		var query = new SuperuserMenuQuery();
		query.List = "canticheat.summary";
		return query;
	}
}

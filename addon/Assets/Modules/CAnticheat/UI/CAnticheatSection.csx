/// <summary>
/// CAnticheat in the admin menu. A top bar with the switches that matter most (on, preset, dry run, silent, the
/// default action, the last day's flags, Options) over the table of checks (On, Check, Action, Sensitivity, Flags
/// 24h, Last flag). Clicking a check opens its own window (<see cref="CAnticheatCheckPanel"/>). Everything comes from
/// the host a page at a time and is asked for again only when the data changed; changes are the menu's settings
/// commands with the menu's feedback and Undo.
/// </summary>
public sealed class CAnticheatSection : SuperuserMenuSection
{
	const int MostWindows = 6;

	Sandbox.UI.Panel _body;
	SuperuserToggle _on;
	SuperuserToggle _dry;
	SuperuserToggle _silent;
	SuperuserSegmented _preset;
	SuperuserDropdown _action;
	Sandbox.UI.Label _flags;
	SuperuserTable _table;
	SuperuserMenuQuery _summary = new SuperuserMenuQuery();
	SuperuserMenuQuery _checks = new SuperuserMenuQuery();
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<CAnticheatCheckPanel> _windows = new List<CAnticheatCheckPanel>();
	CAnticheatOptionsPanel _options;
	int _version = -1;
	int _summaryStamp = -1;
	int _checksStamp = -1;
	// The bar's last change while the host hasn't answered: once it has, the bar shows the host's values again (a
	// refused change puts the control back)
	int _waiting;
	// The newest flag the bar has seen (null before the first answer: nothing is new then)
	string _lastFlag;

	public override string Id() => "canticheat";
	public override string Title() => SuperuserLocale.Text( "CAnticheat" );
	public override string Icon() => "eye";
	public override int Order() => 100;
	public override string Permission() => "canticheat.view";
	public override string Module() => "canticheat";
	public override float PopWidth() => 820f;
	public override float PopHeight() => 520f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( CAnticheatUi.StyleSheet );
		body.AddClass( "canticheat" );
		_summary.List = "canticheat.summary";
		_checks.List = "canticheat.checks";
		BuildBar( body.AddChild<Sandbox.UI.Panel>( "ac-bar" ) );
		_table = body.AddChild( new SuperuserTable() );
		_table.AddClass( "ac-checks" );
		_table.AddColumn( SuperuserLocale.Text( "On" ), 56, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Check" ), 0, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Action" ), 150, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Sensitivity" ), 110, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Flags 24h" ), 90, true, true );
		_table.AddColumn( SuperuserLocale.Text( "Last flag" ), 110, true, false );
		_table.Empty = SuperuserLocale.Text( "Loading checks..." );
		System.Action<string> picked = Picked;
		_table.SelectionChanged = picked;
	}

	void BuildBar( Sandbox.UI.Panel bar )
	{
		_on = Switch( bar, SuperuserLocale.Text( "CAnticheat" ), SuperuserLocale.Text( "Disable all checks when off." ), "canticheat.on", "CAnticheat" );
		_preset = bar.AddChild( new SuperuserSegmented() );
		_preset.AddClass( "ac-preset" );
		_preset.Add( "off", SuperuserLocale.Text( "Off" ), "", SuperuserLocale.Text( "Disable all checks." ) );
		_preset.Add( "lenient", SuperuserLocale.Text( "Lenient" ), "", SuperuserLocale.Text( "High limits: only blatant abuse is flagged." ) );
		_preset.Add( "standard", SuperuserLocale.Text( "Standard" ), "", SuperuserLocale.Text( "Balanced defaults for most servers." ) );
		_preset.Add( "strict", SuperuserLocale.Text( "Strict" ), "", SuperuserLocale.Text( "Low limits and lasting strikes: more flags, more false alarms." ) );
		_preset.Add( "", SuperuserLocale.Text( "Custom" ), "", SuperuserLocale.Text( "Settings differ from every preset; pick one to put them all back." ) ).AddClass( "ac-custom" );
		System.Action<string> preset = Preset;
		_preset.Changed = preset;
		_dry = Switch( bar, SuperuserLocale.Text( "Dry run" ), SuperuserLocale.Text( "Flags are recorded and staff alerted; nothing is done to anyone." ), "canticheat.dryrun", "Dry run" );
		_silent = Switch( bar, SuperuserLocale.Text( "Silent" ), SuperuserLocale.Text( "Players aren't told why they were stopped, kicked or banned." ), "canticheat.silent", "Silent" );
		_action = bar.AddChild( new SuperuserDropdown() );
		_action.AddClass( "ac-action" );
		_action.Tooltip = SuperuserLocale.Text( "Default action: what a flag does when its check has none of its own." );
		foreach ( var action in CAnticheatActions.All.Split( ',' ) ) _action.Add( action, SuperuserLocale.Text( CAnticheatActions.Title( action ) ) );
		System.Action<string> act = value => { Set( "canticheat.action", value, _action.Default, "Default action: " + SuperuserLocale.Text( CAnticheatActions.Title( value ) ) ); };
		_action.Changed = act;
		bar.AddChild<Sandbox.UI.Panel>( "ac-spacer" );
		_flags = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_flags.AddClass( "ac-count" );
		System.Action options = OpenOptions;
		bar.AddChild( new SuperuserButton( SuperuserLocale.Text( "Options" ), "secondary", options ) ).Tooltip = SuperuserLocale.Text( "Strikes, alerts, exemptions, export and import." );
	}

	SuperuserToggle Switch( Sandbox.UI.Panel bar, string label, string tip, string key, string what )
	{
		var holder = bar.AddChild<Sandbox.UI.Panel>( "ac-switch" );
		holder.Tooltip = tip;
		var toggle = holder.AddChild( new SuperuserToggle() );
		holder.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "ac-switch-label" );
		System.Action<bool> changed = on => { Set( key, on ? "true" : "false", on ? "false" : "true", what + (on ? " on" : " off") ); };
		toggle.Changed = changed;
		System.Action flip = () => { toggle.Flip(); };
		holder.AddEventListener( "onclick", flip );
		return toggle;
	}

	void Set( string key, string value, string old, string done )
	{
		_waiting = SuperuserMenuSections.Change( _body, $"set {key} {value}", done, old == "" ? "" : $"set {key} {old}" );
	}

	void Preset( string preset )
	{
		if ( preset == "" ) return;
		_waiting = SuperuserMenuSections.Change( _body, "preset load canticheat " + preset, "Preset: " + CAnticheatUi.Preset( preset ), "preset load canticheat previous" );
	}

	public override void Shown()
	{
		_version = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		if ( _waiting != 0 )
		{
			var result = data.Result( _waiting );
			if ( result is null || result.State != "pending" )
			{
				_waiting = 0;
				_summaryStamp = -1;
			}
		}

		if ( data.Version() != _version )
		{
			_version = data.Version();
			ShowSummary( data.Page( _summary ), data );
			ShowChecks( data.Page( _checks ) );
		}

		for ( int i = _windows.Count - 1; i >= 0; i-- )
			if ( !_windows[i].IsValid() ) _windows.RemoveAt( i );
	}

	void ShowSummary( SuperuserMenuPage page, SuperuserMenuData data )
	{
		if ( page.Stamp == _summaryStamp ) return;
		_summaryStamp = page.Stamp;
		var item = CAnticheatUi.Item( page, 0 );
		if ( item is null ) return;
		_on.Set( CAnticheatUi.Flag( item, "on" ), false );
		_dry.Set( CAnticheatUi.Flag( item, "dryRun" ), false );
		_silent.Set( CAnticheatUi.Flag( item, "silent" ), false );
		var action = CAnticheatUi.Text( item, "action" );
		_action.Default = action;
		_action.Set( action, false );
		_preset.Set( CAnticheatUi.Text( item, "preset" ), false );
		var canPreset = data.Has( "admin.settings.presets" );
		_preset.SetClass( "disabled", !canPreset );
		_preset.Tooltip = canPreset ? "" : SuperuserLocale.Text( "Loading a preset needs admin.settings.presets." );
		var flags = (int)CAnticheatUi.Number( item, "flags24h" );
		_flags.Text = flags == 1 ? SuperuserLocale.Text( "1 flag in 24 h" ) : SuperuserLocale.Format( "{0} flags in 24 h", flags.ToString(), null, null );
		_flags.SetClass( "warn", flags > 0 );
		Notice( CAnticheatUi.Text( item, "lastId" ), CAnticheatUi.Text( item, "lastText" ) );
	}

	// A flag newer than the last one seen while CAnticheat is on screen: a toast with a way to its evidence
	void Notice( string id, string text )
	{
		var seen = _lastFlag;
		_lastFlag = id;
		if ( seen is null || id == "" || id == seen ) return;
		System.Action open = () => { CAnticheatEvidencePanel.Show( _body, id ); };
		SuperuserToasts.Show( _body, "CAnticheat: " + text, "warn", SuperuserLocale.Text( "Evidence" ), open );
	}

	void ShowChecks( SuperuserMenuPage page )
	{
		if ( page.Stamp == _checksStamp ) return;
		_checksStamp = page.Stamp;
		if ( page.State == "failed" ) _table.Empty = "The server didn't send its checks: " + page.Problem;
		_rows.Clear();
		for ( int i = 0; i < page.Items.Count; i++ )
		{
			var item = page.Items[i] as JsonObject;
			if ( item is not null ) _rows.Add( Row( item ) );
		}

		_table.SetRows( _rows );
		for ( int i = 0; i < _windows.Count; i++ ) _windows[i].Take( page );
	}

	SuperuserTableRow Row( JsonObject item )
	{
		var row = new SuperuserTableRow();
		row.Key = CAnticheatUi.Text( item, "id" );
		var on = CAnticheatUi.Flag( item, "on" );
		var flags = (long)CAnticheatUi.Number( item, "flags24h" );
		var last = (long)CAnticheatUi.Number( item, "lastAt" );
		var lastName = CAnticheatUi.Text( item, "lastName" );
		var fallback = _action is null ? CAnticheatActions.Log : _action.Default;
		row.Cells = new List<string> { SuperuserLocale.Text( on ? "On" : "Off" ), SuperuserLocale.Text( CAnticheatUi.Text( item, "title" ) ), CAnticheatUi.Action( CAnticheatUi.Text( item, "action" ), fallback ),
			CAnticheatUi.Preset( CAnticheatUi.Text( item, "sensitivity" ) ), flags.ToString(), CAnticheatUi.Ago( last ) };
		row.SortKeys = new List<string> { on ? "1" : "0", null, null, null, flags.ToString().PadLeft( 8, '0' ), last.ToString().PadLeft( 12, '0' ) };
		row.Tones = new List<string> { on ? "ok" : "muted", "", "", "", flags > 0 ? "warn" : "muted", last > 0 ? "" : "muted" };
		row.Tips = new List<string> { "", CAnticheatUi.Text( item, "description" ), "", "", "", last > 0 ? lastName + "\n" + CAnticheatUi.Exact( last ) : "" };
		return row;
	}

	// A click on a check opens its window (or brings it forward); the selection is only the click
	void Picked( string key )
	{
		if ( key == "" ) return;
		_table.Select( "" );
		Open( key );
	}

	/// <summary>Opens the window of check <paramref name="key"/>, or with "flag:&lt;id&gt;" that flag's evidence ("" just shows the section).</summary>
	public override void Open( string key )
	{
		if ( _body is null || (key ?? "") == "" ) return;
		if ( key.StartsWith( "flag:" ) )
		{
			CAnticheatEvidencePanel.Show( _body, key.Substring( 5 ) );
			return;
		}

		for ( int i = 0; i < _windows.Count; i++ )
		{
			if ( !_windows[i].IsValid() || _windows[i].Check != key ) continue;
			_windows[i].Front();
			return;
		}

		if ( _windows.Count >= MostWindows ) _windows[0].Close();
		var panel = CAnticheatCheckPanel.Open( _body, key );
		if ( panel is not null ) _windows.Add( panel );
		panel?.Take( SuperuserMenuSections.Data( _body ).Page( _checks ) );
	}

	void OpenOptions()
	{
		if ( _options is not null && _options.IsValid() )
		{
			_options.Front();
			return;
		}

		_options = CAnticheatOptionsPanel.Open( _body );
	}
}

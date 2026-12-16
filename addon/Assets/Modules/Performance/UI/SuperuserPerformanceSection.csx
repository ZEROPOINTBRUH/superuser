/// <summary>Only the visible tab requests its detailed data. All windows share the same host readings.</summary>
public sealed class SuperuserPerformanceSection : SuperuserMenuSection
{
	public const string Styles = "/Modules/Performance/UI/SuperuserPerformance.scss";
	Sandbox.UI.Panel _body;
	SuperuserMenuData _data;
	SuperuserSegmented _tabs;
	Sandbox.UI.Panel _main;
	Sandbox.UI.Panel _diagnostics;
	Sandbox.UI.Panel _resources;
	Sandbox.UI.Panel _npcs;
	Sandbox.UI.Panel _timeline;
	SuperuserPerformanceOverview _overview = new SuperuserPerformanceOverview();
	SuperuserPerformanceProps _props = new SuperuserPerformanceProps();
	SuperuserPerformanceActivity _activity = new SuperuserPerformanceActivity();
	SuperuserPerformanceFeed _stats = new SuperuserPerformanceFeed( SuperuserPerformanceModule.Stats, 0.95f );
	SuperuserWindow _overlay;
	SuperuserIconButton _settings;
	SuperuserButton _export;
	float _exportUntil;
	int _version = -1;
	float _next;

	public override string Id() => "performance";
	public override string Title() => SuperuserLocale.Text( "Performance" );
	public override string Icon() => "timer";
	public override int Order() => 46;
	public override string Permission() => SuperuserPerformanceModule.View;
	public override string Module() => "performance";
	public override float PopWidth() => 850f;
	public override float PopHeight() => 620f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "server-performance" );
		body.StyleSheet.Load( Styles );
		var header = body.AddChild<Sandbox.UI.Panel>( "perf-tools" );
		_tabs = header.AddChild( new SuperuserSegmented() );
		_tabs.Add( "overview", "Overview", "", "Live server performance and history" );
		_tabs.Add( "props", "Props", "", "Players, models and cleanup" );
		_tabs.Add( "npcs", "NPCs", "", "Live NPCs by prefab or class" );
		_tabs.Add( "resources", "Add-ons", "", "Entity types and estimated add-on footprint" );
		_tabs.Add( "timeline", "Timeline", "", "Frame spikes, spawns and cleanups" );
		_tabs.Set( "overview", false );
		System.Action<string> change = Choose;
		_tabs.Changed = change;
		var actions = header.AddChild<Sandbox.UI.Panel>( "perf-actions" );
		System.Action pin = Pin;
		actions.AddChild( new SuperuserButton( "Overlay", "secondary", pin ) ).Tooltip = "Pin a compact monitor while playing";
		System.Action export = Export;
		_export = actions.AddChild( new SuperuserButton( "Export", "secondary", export ) );
		_export.Tooltip = "Save a JSON report to your local data folder";
		System.Action settings = () => { SuperuserMenuSections.Go( _body, "modules", "performance" ); };
		_settings = actions.AddChild( new SuperuserIconButton( "settings", "Performance alerts and thresholds", "", settings ) );
		_main = body.AddChild<Sandbox.UI.Panel>( "perf-page" );
		_diagnostics = body.AddChild<Sandbox.UI.Panel>( "perf-page" );
		_resources = body.AddChild<Sandbox.UI.Panel>( "perf-page" );
		_npcs = body.AddChild<Sandbox.UI.Panel>( "perf-page" );
		_timeline = body.AddChild<Sandbox.UI.Panel>( "perf-page" );
		_overview.Build( _main );
		_props.Build( _diagnostics );
		_activity.Build( _resources, _timeline, _npcs, _props );
		Choose( "overview" );
	}

	void Choose( string tab )
	{
		_main.SetClass( "hidden", tab != "overview" );
		_diagnostics.SetClass( "hidden", tab != "props" );
		_resources.SetClass( "hidden", tab != "resources" );
		_npcs.SetClass( "hidden", tab != "npcs" );
		_timeline.SetClass( "hidden", tab != "timeline" );
		if ( tab == "props" ) _props.Shown();
		else _props.Hidden();
		_next = 0f;
	}

	public override void Shown()
	{
		_data = SuperuserMenuSections.Data( _body );
		_version = -1;
		_stats.Reset( "" );
		Choose( _tabs.Value );
	}

	public override void Hidden()
	{
		_props.Hidden();
		if ( _exportUntil > 0f ) EndExport( "Export cancelled: Performance closed.", false );
	}

	public override void Update()
	{
		var tab = _tabs.Value;
		if ( tab == "props" ) _props.Update();
		if ( _version == _data.Version() && RealTime.Now < _next ) return;
		_version = _data.Version();
		_next = RealTime.Now + 0.25f;
		var root = SuperuserMenuSections.Root( _body );
		_settings.SetClass( "hidden", !root.Slots.Any( s => s.Id == "modules" && s.Allowed ) );
		var exporting = _exportUntil > 0f;
		var owners = _data.Has( "propprotection.owner" ) && SuperuserPerformanceFeed.Running( _data, "propprotection" );
		_props.CleanupAccess( owners && _data.Has( "propprotection.clean" ) );
		if ( tab != "props" || exporting )
		{
			if ( _stats.Update( _data ) )
			{
				_overview.Show( _stats );
				_activity.Npcs( _stats );
			}
			if ( tab == "overview" || exporting ) _overview.Update( _data, owners );
		}
		if ( tab == "resources" || exporting ) _activity.Resources( _data );
		if ( tab == "timeline" || exporting ) _activity.Timeline( _data, owners, _stats.First );
		if ( exporting ) Save( owners );
	}

	void Pin()
	{
		if ( _overlay is not null && _overlay.IsValid() )
		{
			if ( _overlay.IsMinimised ) _overlay.ToggleMinimised();
			_overlay.SetPinned( true );
			var root = SuperuserMenuSections.Root( _body );
			root.SetChildIndex( _overlay, root.ChildrenCount - 1 );
			return;
		}
		_overlay = new SuperuserWindow( "Performance", "superuser/windows/perf-overlay.json", 300, 104, 320, 114, false );
		System.Action close = () => { _overlay.Delete( true ); };
		_overlay.AddClose( close );
		_overlay.Body.AddChild( new SuperuserPerformanceOverlay( _overlay, _data ) );
		SuperuserMenuSections.Adopt( _body, _overlay );
		_overlay.SetPinned( true );
	}

	void Export()
	{
		_exportUntil = RealTime.Now + 12f;
		_export.SetEnabled( false, "Collecting host diagnostics" );
		_next = 0f;
	}

	void Save( bool owners )
	{
		if ( !_data.Has( SuperuserPerformanceModule.View ) ) { EndExport( "Performance access was revoked.", false ); return; }
		if ( _stats.First is null || !_overview.Ready( owners ) || !_activity.Ready( owners ) )
		{
			if ( RealTime.Now > _exportUntil ) EndExport( "The host did not return all diagnostics in time.", false );
			return;
		}
		var report = new JsonObject();
		report["server"] = JsonValue.Create( _data.Server().Name );
		report["map"] = JsonValue.Create( _data.Server().Map );
		report["host"] = JsonNode.Parse( _stats.First.ToJsonString() );
		report["notes"] = JsonValue.Create( "UTC seconds. History newest first: [average FPS, worst frame ms, peak awake]. Loss counts unreliable round trips without a response in one sample. Component prefixes estimate footprint, not CPU or memory." );
		_overview.Report( report, owners );
		_activity.Report( report, owners );
		if ( owners ) report["viewedPropPages"] = _props.Report();
		var path = "superuser/performance/" + DateTime.UtcNow.ToString( "yyyyMMdd-HHmmss-fff" ) + ".json";
		try
		{
			FileSystem.Data.CreateDirectory( "superuser/performance" );
			FileSystem.Data.WriteAllText( path, report.ToJsonString() );
			EndExport( "Saved to data/" + path, true );
		}
		catch ( Exception e ) { EndExport( "Couldn't save report: " + e.Message, false ); }
	}

	void EndExport( string text, bool ok )
	{
		_exportUntil = 0f;
		_export.SetEnabled( true, "" );
		SuperuserToasts.Show( _body, text, ok ? "ok" : "error", "", null );
	}
}

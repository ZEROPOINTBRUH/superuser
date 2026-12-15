/// <summary>
/// The evidence of one flag, fetched only when opened: who, which check, why, what was done; what the check saw; the
/// player's last 30 seconds in numbers (distance, top speed, the sharpest turn of aim) and as rows (time, position,
/// aim), and the hits they claimed. One window, reused for the next flag opened.
/// </summary>
public sealed class CAnticheatEvidencePanel : Sandbox.UI.Panel
{
	const double SampleGap = 0.25;

	SuperuserWindow _window;
	Sandbox.UI.Label _who;
	Sandbox.UI.Label _what;
	Sandbox.UI.Label _outcome;
	Sandbox.UI.Panel _shotRow;
	Sandbox.UI.Label _shotStatus;
	SuperuserButton _shotButton;
	Sandbox.UI.Label _detail;
	Sandbox.UI.Label _facts;
	Sandbox.UI.Label _numbers;
	Sandbox.UI.Label _shotsHeading;
	SuperuserTable _shots;
	SuperuserTable _samples;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	List<SuperuserTableRow> _shotRows = new List<SuperuserTableRow>();
	List<SuperuserTableRow> _sampleRows = new List<SuperuserTableRow>();
	int _version = -1;
	int _stamp = -1;
	string _steamId = "";
	string _screenshotId = "";
	/// <summary>Shows flag <paramref name="flagId"/>'s evidence in the evidence window (opened on the menu the first time).</summary>
	public static void Show( Sandbox.UI.Panel anyPanel, string flagId )
	{
		var root = SuperuserMenuSections.Root( anyPanel );
		if ( root is null ) return;
		var panel = Find( root );
		if ( panel is null )
		{
			var window = new SuperuserWindow( SuperuserLocale.Text( "Evidence" ), "superuser/windows/canticheat-evidence.json", 480, 360, 640, 600, true );
			window.StyleSheet.Load( CAnticheatUi.StyleSheet );
			window.AddClass( "canticheat" );
			window.AddClass( "ac-evidence-window" );
			panel = window.Body.AddChild( new CAnticheatEvidencePanel( window ) );
			System.Action close = () => { window.Delete( true ); };
			window.AddClose( close );
			SuperuserMenuSections.Adopt( anyPanel, window );
		}

		panel.Load( flagId );
	}

	static CAnticheatEvidencePanel Find( Sandbox.UI.Panel root )
	{
		foreach ( var child in root.Children )
		{
			if ( !child.HasClass( "ac-evidence-window" ) ) continue;
			var window = child as SuperuserWindow;
			if ( window is null ) continue;
			foreach ( var inner in window.Body.Children )
				if ( inner is CAnticheatEvidencePanel found ) return found;
		}

		return null;
	}

	CAnticheatEvidencePanel( SuperuserWindow window )
	{
		_window = window;
		AddClass( "ac-evidence" );
		_query.List = "canticheat.evidence";
		var scroll = AddChild<Sandbox.UI.Panel>( "ac-scroll" );
		_who = Line( scroll, "ac-who" );
		_what = Line( scroll, "ac-text" );
		_outcome = Line( scroll, "ac-state" );
		_shotRow = scroll.AddChild<Sandbox.UI.Panel>( "ac-shot-row" );
		_shotStatus = Line( _shotRow, "ac-state" );
		System.Action openShot = OpenScreenshot;
		_shotButton = _shotRow.AddChild( new SuperuserButton( SuperuserLocale.Text( "Open screenshot" ), "secondary", openShot ) );
		_shotRow.AddClass( "hidden" );
		_detail = Line( scroll, "ac-text" );
		_facts = Line( scroll, "ac-state" );
		_numbers = Line( scroll, "ac-state" );
		_shotsHeading = Line( scroll, "ac-heading" );
		_shotsHeading.Text = SuperuserLocale.Text( "Hits claimed" );
		_shots = scroll.AddChild( new SuperuserTable() );
		_shots.AddColumn( SuperuserLocale.Text( "When" ), 90, false, true );
		_shots.AddColumn( SuperuserLocale.Text( "Hit" ), 0, false, false );
		_shots.AddColumn( SuperuserLocale.Text( "Distance" ), 110, false, true );
		Line( scroll, "ac-heading" ).Text = SuperuserLocale.Text( "Last 30 seconds" );
		_samples = scroll.AddChild( new SuperuserTable() );
		_samples.AddColumn( SuperuserLocale.Text( "When" ), 80, false, true );
		_samples.AddColumn( "X", 0, false, true );
		_samples.AddColumn( "Y", 0, false, true );
		_samples.AddColumn( "Z", 0, false, true );
		_samples.AddColumn( SuperuserLocale.Text( "Pitch" ), 80, false, true );
		_samples.AddColumn( SuperuserLocale.Text( "Yaw" ), 80, false, true );
		_samples.Empty = SuperuserLocale.Text( "No movement was recorded" );
	}

	static Sandbox.UI.Label Line( Sandbox.UI.Panel parent, string kind )
	{
		var label = parent.AddChild( new Sandbox.UI.Label( "" ) );
		label.AddClass( kind );
		return label;
	}

	void Load( string flagId )
	{
		_query.Key = flagId;
		_version = -1;
		_stamp = -1;
		_steamId = "";
		_screenshotId = "";
		_shotRow.SetClass( "hidden", true );
		_who.Text = SuperuserLocale.Text( "Loading evidence..." );
		var parent = _window.Parent;
		if ( parent is not null ) parent.SetChildIndex( _window, parent.ChildrenCount - 1 );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _query.Key == "" ) return;
		var data = SuperuserMenuSections.Data( this );
		if ( data.Version() == _version ) return;
		_version = data.Version();
		var page = data.Page( _query );
		if ( page.Stamp == _stamp ) return;
		_stamp = page.Stamp;
		if ( page.State == "failed" ) _who.Text = "The server didn't send the evidence: " + page.Problem;
		var flag = CAnticheatUi.Item( page, 0 );
		if ( page.State == "ok" && flag is null ) _who.Text = "That flag is no longer kept.";
		if ( flag is not null ) ShowFlag( flag, data );
	}

	void ShowFlag( JsonObject flag, SuperuserMenuData data )
	{
		var at = (long)CAnticheatUi.Number( flag, "at" );
		var action = CAnticheatUi.Text( flag, "action" );
		var dry = CAnticheatUi.Flag( flag, "dryRun" );
		_window.Title = "Evidence: " + CAnticheatUi.Text( flag, "name" );
		_who.Text = $"{CAnticheatUi.Text( flag, "name" )}  {CAnticheatUi.Text( flag, "steamId" )}";
		_what.Text = $"{CAnticheatUi.Text( flag, "checkTitle" )}: {CAnticheatUi.Text( flag, "reason" )}";
		var failed = CAnticheatUi.Text( flag, "failed" );
		_outcome.Text = $"{(failed == "" ? CAnticheatUi.Outcome( action, dry, "" ) : failed)}, {CAnticheatUi.Strikes( flag )}, {CAnticheatUi.Exact( at )}";
		_outcome.SetClass( "error", CAnticheatUi.Tone( action, dry ) == "error" );
		_outcome.SetClass( "warn", CAnticheatUi.Tone( action, dry ) == "warn" );
		ShowScreenshot( flag, data );
		var bundle = flag["bundle"] as JsonObject;
		_detail.Text = bundle is null ? "Its evidence is gone: only the newest flags keep it." : CAnticheatUi.Text( bundle, "detail" );
		_facts.Text = bundle is null ? "" : CAnticheatFacts.Line( bundle["facts"] as JsonArray );
		ShowSamples( bundle is null ? null : bundle["samples"] as JsonArray );
		ShowShots( bundle is null ? null : bundle["shots"] as JsonArray );
	}

	void ShowScreenshot( JsonObject flag, SuperuserMenuData data )
	{
		_steamId = CAnticheatUi.Text( flag, "steamId" );
		_screenshotId = CAnticheatUi.Text( flag, "screenshot" );
		if ( _screenshotId == "" || !data.Has( SuperuserPermissions.Screenshot ) )
		{
			_shotRow.SetClass( "hidden", true );
			return;
		}

		var status = CAnticheatUi.Text( flag, "screenshotStatus" );
		_shotRow.SetClass( "hidden", false );
		_shotStatus.Text = ScreenshotLabel( status );
		_shotStatus.SetClass( "ok", status == SuperuserScreenshotRecord.Ok );
		_shotStatus.SetClass( "warn", status == SuperuserScreenshotRecord.NoAnswer || status == SuperuserScreenshotRecord.Left );
		_shotStatus.SetClass( "error", status == SuperuserScreenshotRecord.Failed );
		var missing = status == "";
		var ready = !missing && status != "waiting";
		_shotButton.SetClass( "hidden", missing );
		_shotButton.SetEnabled( ready, "Still waiting for the player's screenshot to arrive." );
		if ( ready ) _shotButton.Tooltip = status == SuperuserScreenshotRecord.Ok ? "Open this flag's screenshot in the viewer" : "Open the screenshot record in the viewer";
	}

	static string ScreenshotLabel( string status )
	{
		if ( status == SuperuserScreenshotRecord.Ok ) return SuperuserLocale.Text( "Screenshot captured" );
		if ( status == "waiting" ) return SuperuserLocale.Text( "Screenshot: waiting for player's game…" );
		if ( status == SuperuserScreenshotRecord.NoAnswer ) return SuperuserLocale.Text( "Screenshot: no answer" );
		if ( status == SuperuserScreenshotRecord.Left ) return SuperuserLocale.Text( "Screenshot: player left first" );
		if ( status == SuperuserScreenshotRecord.Failed ) return SuperuserLocale.Text( "Screenshot: capture failed" );
		return SuperuserLocale.Text( "Screenshot: no longer kept" );
	}

	void OpenScreenshot()
	{
		if ( _steamId == "" || _screenshotId == "" ) return;
		var data = SuperuserMenuSections.Data( this );
		if ( !data.Has( SuperuserPermissions.Screenshot ) ) return;
		SuperuserScreenshotViewer.Open( this, _steamId, _screenshotId );
	}

	// The rows, plus what they add up to: distance covered, top speed between samples, the sharpest turn of aim
	void ShowSamples( JsonArray samples )
	{
		_sampleRows.Clear();
		var distance = 0.0;
		var speed = 0.0;
		var turn = 0.0;
		for ( int i = 0; samples is not null && i < samples.Count && i < CAnticheatHistory.MostSamples; i++ )
		{
			var sample = samples[i] as JsonArray;
			if ( sample is null || sample.Count < 6 ) continue;
			var row = new SuperuserTableRow();
			row.Key = i.ToString();
			row.Cells = new List<string>();
			row.Cells.Add( $"{Value( sample, 0 ):0.00} s" );
			for ( int c = 1; c < 6; c++ ) row.Cells.Add( $"{Value( sample, c ):0.0}" );
			_sampleRows.Add( row );
			var last = i == 0 ? null : samples[i - 1] as JsonArray;
			if ( last is null || last.Count < 6 ) continue;
			var seconds = Math.Max( 0.01, Value( sample, 0 ) - Value( last, 0 ) );
			var step = new Vector3( (float)(Value( sample, 1 ) - Value( last, 1 )), (float)(Value( sample, 2 ) - Value( last, 2 )), (float)(Value( sample, 3 ) - Value( last, 3 )) ).Length;
			distance += step;
			if ( seconds <= SampleGap * 2 ) speed = Math.Max( speed, step / seconds );
			var yaw = Math.Abs( ((Value( sample, 5 ) - Value( last, 5 ) + 540.0) % 360.0) - 180.0 );
			turn = Math.Max( turn, Math.Abs( Value( sample, 4 ) - Value( last, 4 ) ) + yaw );
		}

		_samples.SetRows( _sampleRows );
		_numbers.Text = _sampleRows.Count == 0 ? "" : $"{_sampleRows.Count} samples: {distance:0} units moved, top speed {speed:0} units/s, sharpest aim turn {turn:0} degrees between samples";
	}

	void ShowShots( JsonArray shots )
	{
		_shotRows.Clear();
		for ( int i = 0; shots is not null && i < shots.Count && i < CAnticheatHistory.MostFires; i++ )
		{
			var shot = shots[i] as JsonArray;
			if ( shot is null || shot.Count < 3 ) continue;
			var row = new SuperuserTableRow();
			row.Key = i.ToString();
			row.Cells = new List<string> { $"{Value( shot, 0 ):0.00} s", shot[1].GetValue<string>(), $"{Value( shot, 2 ):0} units" };
			_shotRows.Add( row );
		}

		_shots.SetRows( _shotRows );
		_shots.SetClass( "hidden", _shotRows.Count == 0 );
		_shotsHeading.SetClass( "hidden", _shotRows.Count == 0 );
	}

	static double Value( JsonArray row, int index )
	{
		try
		{
			return row[index].GetValue<double>();
		}
		catch ( Exception )
		{
			return 0;
		}
	}
}

public sealed class SuperuserPerformanceOverview
{
	const int Points = 60;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _network;
	Sandbox.UI.Label _range;
	Sandbox.UI.Label _hint;
	List<Sandbox.UI.Label> _numbers = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Label> _notes = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Panel> _bars = new List<Sandbox.UI.Panel>();
	SuperuserSegmented _metric;
	SuperuserPerformanceFeed _history = new SuperuserPerformanceFeed( SuperuserPerformanceModule.History, 0.95f );
	SuperuserPerformanceFeed _owners = new SuperuserPerformanceFeed( "propprotection.owners", 1.9f );
	SuperuserTable _table;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();

	public void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		var meters = body.AddChild<Sandbox.UI.Panel>( "meters" );
		Meter( meters, "Host FPS", "Host frames per real second. The average covers up to the last minute." );
		Meter( meters, "Frame time", "Average frame interval this second and longest frame in the last minute." );
		Meter( meters, "Ticks / target", "Physics updates per real second / configured fixed update frequency. Not network send rate." );
		Meter( meters, "Awake / dynamic", "Awake physics bodies / enabled bodies that allow motion. Entities include active child objects." );
		_network = body.AddChild( new Sandbox.UI.Label( "Waiting for host", "perf-network" ) );
		_network.TooltipClass = "superuser-tooltip";
		_network.Tooltip = "Total host traffic and average peer ping. Probe loss: unreliable round trips missed within one sample over the past minute. Breen does not expose process RAM.";
		var tools = body.AddChild<Sandbox.UI.Panel>( "perf-tools" );
		_metric = tools.AddChild( new SuperuserSegmented() );
		_metric.Add( "fps", "FPS", "", "Average frames per second" );
		_metric.Add( "ms", "Frame time", "", "Longest frame per interval" );
		_metric.Add( "awake", "Physics", "", "Peak awake body count" );
		_metric.Set( "fps", false );
		System.Action<string> metric = value => { Plot(); };
		_metric.Changed = metric;
		_range = tools.AddChild( new Sandbox.UI.Label( "", "perf-note" ) );
		var spans = tools.AddChild( new SuperuserSegmented() );
		spans.Add( "1", "1m", "", "One minute" );
		spans.Add( "5", "5m", "", "Five minutes" );
		spans.Add( "15", "15m", "", "Fifteen minutes" );
		spans.Set( "1", false );
		System.Action<string> span = key => { _history.Reset( key ); Plot(); };
		spans.Changed = span;
		_history.Reset( "1" );
		var chart = body.AddChild<Sandbox.UI.Panel>( "history" );
		for ( int i = 0; i < Points; i++ ) _bars.Add( chart.AddChild<Sandbox.UI.Panel>( "sample" ) );
		var title = body.AddChild<Sandbox.UI.Panel>( "perf-heading" );
		title.AddChild( new Sandbox.UI.Label( "Top prop owners" ) );
		_hint = title.AddChild( new Sandbox.UI.Label( "", "perf-note" ) );
		_table = body.AddChild( new SuperuserTable() );
		_table.AddColumn( "#", 46f, false, true );
		_table.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 0f, false );
		_table.AddColumn( "Props", 90f, false, true );
		_table.ActivateOnClick = true;
	}

	void Meter( Sandbox.UI.Panel parent, string label, string tip )
	{
		var tile = parent.AddChild<Sandbox.UI.Panel>( "meter" );
		tile.TooltipClass = "superuser-tooltip";
		tile.Tooltip = tip;
		tile.AddChild( new Sandbox.UI.Label( label, "perf-note" ) );
		_numbers.Add( tile.AddChild( new Sandbox.UI.Label( "–", "reading" ) ) );
		_notes.Add( tile.AddChild( new Sandbox.UI.Label( "", "perf-note" ) ) );
	}

	public void Show( SuperuserPerformanceFeed stats )
	{
		var item = stats.First;
		if ( item is null )
		{
			foreach ( var label in _numbers ) label.Text = "–";
			foreach ( var note in _notes ) note.Text = "";
			_network.Text = stats.Problem == "" ? "Collecting first sample" : stats.Problem;
			return;
		}
		_numbers[0].Text = item["fps"].ToString();
		_notes[0].Text = "60s avg  " + item["average"].ToString();
		_numbers[1].Text = item["ms"].ToString() + " ms";
		_notes[1].Text = "60s worst  " + item["worst"].ToString() + " ms";
		_numbers[2].Text = item["ticks"].ToString() + " / " + item["target"].ToString();
		_notes[2].Text = "Physics ticks/s";
		_numbers[3].Text = item["awake"].ToString() + " / " + item["dynamic"].ToString();
		_notes[3].Text = item["entities"].ToString() + " entities / " + item["npcs"].ToString() + " NPCs";
		var threshold = item["alertBodies"].GetValue<int>();
		_numbers[0].SetClass( "bad", item["fps"].GetValue<int>() < item["alertFps"].GetValue<int>() );
		_numbers[3].SetClass( "bad", threshold > 0 && item["awake"].GetValue<int>() > threshold );
		var sent = item["probes"].GetValue<int>();
		var loss = sent > 0 ? Math.Round( 100.0 * item["lost"].GetValue<int>() / sent, 1 ) + "%" : "–";
		var ping = item["peers"].GetValue<int>() == 0 ? "No remote peers" : "Ping  " + item["ping"].ToString() + " ms";
		_network.Text = "In  " + Rate( item, "inBps" ) + "     Out  " + Rate( item, "outBps" ) + "     " + ping + "     Probe loss  " + loss;
	}

	static string Rate( JsonObject item, string name ) => Math.Round( item[name].GetValue<int>() / 1024.0, 1 ) + " KiB/s";

	void Plot()
	{
		var chart = _history.First;
		var values = chart is null ? null : chart["buckets"] as JsonArray;
		var count = values is null ? 0 : Math.Min( values.Count, Points );
		var index = _metric.Value == "fps" ? 0 : _metric.Value == "ms" ? 1 : 2;
		var unit = index == 0 ? " FPS" : index == 1 ? " ms" : " awake";
		var high = 0;
		var low = int.MaxValue;
		for ( int i = 0; i < count; i++ )
		{
			var point = values[i] as JsonArray;
			if ( point.Count == 0 ) continue;
			var value = point[index].GetValue<int>();
			low = Math.Min( low, value );
			high = Math.Max( high, value );
		}
		_range.Text = count == 0 ? _history.Problem : low + " – " + high + unit;
		for ( int i = 0; i < Points; i++ )
		{
			var bar = _bars[Points - i - 1];
			var point = i < count ? values[i] as JsonArray : null;
			if ( point is null || point.Count == 0 )
			{
				bar.Style.Height = Sandbox.UI.Length.Pixels( 0f );
				bar.Tooltip = "";
				continue;
			}
			var value = point[index].GetValue<int>();
			bar.Style.Height = Sandbox.UI.Length.Percent( Math.Max( 2f, 100f * value / Math.Max( 1, high ) ) );
			bar.Tooltip = (i * chart["seconds"].GetValue<int>()) + "s ago: " + value + unit;
		}
	}

	public void Update( SuperuserMenuData data, bool owners )
	{
		if ( _history.Update( data ) ) Plot();
		if ( !owners )
		{
			_owners.Reset( "" );
			_table.Empty = SuperuserPerformanceFeed.Running( data, "propprotection" ) ? "You can't see prop owners." : "Prop Protection is off.";
			_rows.Clear();
			_table.SetRows( _rows );
			_hint.Text = "";
			return;
		}
		var root = SuperuserMenuSections.Root( _body );
		var profiles = root.Slots.Any( s => s.Id == "players" && s.Allowed );
		if ( profiles != (_table.RowActivated is not null) )
		{
			System.Action<string> open = id => { SuperuserMenuSections.PlayerWindow( _body, id ); };
			_table.RowActivated = profiles ? open : null;
			_table.SetClass( "open-profiles", profiles );
		}
		if ( _owners.Update( data ) ) Fill();
		_hint.Text = profiles && _rows.Count > 0 ? "Click a player to open their profile" : "";
	}

	void Fill()
	{
		var page = _owners.Page;
		_table.Empty = page is null ? _owners.Problem : "No player-owned props";
		var count = page is null ? 0 : page.Items.Count;
		for ( int i = 0; i < count; i++ )
		{
			var item = page.Items[i] as JsonObject;
			if ( i == _rows.Count )
			{
				var row = new SuperuserTableRow();
				row.Cells.Add( (i + 1).ToString() );
				row.Cells.Add( "" );
				row.Cells.Add( "" );
				row.SteamIds.Add( "" );
				row.SteamIds.Add( "" );
				_rows.Add( row );
			}
			var current = _rows[i];
			current.Key = item["id"].ToString();
			current.SteamIds[1] = current.Key;
			current.Cells[1] = item["name"].ToString();
			current.Cells[2] = item["props"].ToString();
		}
		while ( _rows.Count > count ) _rows.RemoveAt( _rows.Count - 1 );
		_table.SetRows( _rows );
	}

	public bool Ready( bool owners ) => _history.First is not null && (!owners || _owners.Page is not null);

	public void Report( JsonObject report, bool owners )
	{
		report["history"] = JsonNode.Parse( _history.First.ToJsonString() );
		if ( owners ) report["topOwners"] = _owners.Rows();
	}
}

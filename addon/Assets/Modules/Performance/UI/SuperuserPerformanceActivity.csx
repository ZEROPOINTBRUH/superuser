public sealed class SuperuserPerformanceActivity
{
	SuperuserPerformanceFeed _resources = new SuperuserPerformanceFeed( SuperuserPerformanceModule.Resources, 2f );
	SuperuserPerformanceFeed _spikes = new SuperuserPerformanceFeed( SuperuserPerformanceModule.Spikes, 2f );
	SuperuserPerformanceFeed _events = new SuperuserPerformanceFeed( "propprotection.events", 2f );
	SuperuserTable _groups;
	SuperuserTable _log;
	Sandbox.UI.Label _census;
	Sandbox.UI.Label _npcCount;
	Sandbox.UI.Label _npcSummary;
	Sandbox.UI.Panel _npcBody;
	Sandbox.UI.Label _empty;
	SuperuserButton _clearNpcs;
	SuperuserPerformanceProps _cleanup;
	List<Sandbox.UI.Panel> _kinds = new List<Sandbox.UI.Panel>();
	List<string> _sources = new List<string>();
	List<Sandbox.UI.Label> _names = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Label> _paths = new List<Sandbox.UI.Label>();
	List<Sandbox.UI.Label> _counts = new List<Sandbox.UI.Label>();
	List<SuperuserButton> _clear = new List<SuperuserButton>();
	Sandbox.UI.Label _info;
	SuperuserButton _purge;
	int _purgeRequest;
	List<SuperuserTableRow> _addons = new List<SuperuserTableRow>();
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	bool _owners;

	public void Build( Sandbox.UI.Panel resources, Sandbox.UI.Panel timeline, Sandbox.UI.Panel npcs, SuperuserPerformanceProps cleanup )
	{
		_cleanup = cleanup;
		var tools = npcs.AddChild<Sandbox.UI.Panel>( "perf-tools" );
		_npcCount = tools.AddChild( new Sandbox.UI.Label( "Waiting for host", "perf-network perf-summary" ) );
		System.Action clear = () => cleanup.Category( "npcs", "", "NPCs" );
		_clearNpcs = tools.AddChild( new SuperuserButton( "Clear NPCs", "destructive", clear ) );
		_clearNpcs.AddClass( "hidden" );
		var table = npcs.AddChild<Sandbox.UI.Panel>( "superuser-table npc-table" );
		var header = table.AddChild<Sandbox.UI.Panel>( "table-header" );
		header.AddChild( new Sandbox.UI.Label( "NPC type", "header-cell grow" ) );
		header.AddChild( new Sandbox.UI.Label( "Prefab or class", "header-cell grow" ) );
		header.AddChild( new Sandbox.UI.Label( "Active", "header-cell npc-number" ) );
		header.AddChild<Sandbox.UI.Panel>( "npc-action" );
		_npcBody = table.AddChild<Sandbox.UI.Panel>( "table-body superuser-scroll" );
		_empty = _npcBody.AddChild( new Sandbox.UI.Label( "Waiting for host", "table-empty" ) );
		var totals = resources.AddChild<Sandbox.UI.Panel>( "perf-tools" );
		_npcSummary = totals.AddChild( new Sandbox.UI.Label( "", "perf-network" ) );
		_census = totals.AddChild( new Sandbox.UI.Label( "Scanning active components…", "perf-network perf-summary" ) );
		_census.TooltipClass = "superuser-tooltip";
		_groups = resources.AddChild( new SuperuserTable() );
		_groups.AddColumn( "Add-on footprint", 0f, true, false );
		_groups.AddColumn( "Components", 128f, true, true );
		_groups.AddColumn( "Objects", 98f, true, true );
		_groups.AddColumn( "Awake", 86f, true, true );
		resources.AddChild( new Sandbox.UI.Label( "Estimates use component prefixes. Shared objects can count toward multiple groups. CPU and RAM usage aren’t available.", "perf-note" ) );
		var actions = timeline.AddChild<Sandbox.UI.Panel>( "perf-tools" );
		_info = actions.AddChild( new Sandbox.UI.Label( "Waiting for host", "perf-note perf-summary" ) );
		System.Action purge = ConfirmPurge;
		_purge = actions.AddChild( new SuperuserButton( "Purge logs", "destructive", purge ) );
		_purge.AddClass( "hidden" );
		_log = timeline.AddChild( new SuperuserTable() );
		_log.AddColumn( "UTC", 0f, false, false );
		_log.AddColumn( "Spike (ms)", 92f, false, true );
		_log.AddColumn( "Awake", 76f, false, true );
		_log.AddColumn( "Entities", 86f, false, true );
		_log.AddColumn( "Spawned", 88f, false, true );
		_log.AddColumn( "Removed", 88f, false, true );
	}

	void AddKind( int index )
	{
		var row = _npcBody.AddChild<Sandbox.UI.Panel>( "table-row" );
		row.SetClass( "odd", index % 2 == 1 );
		_kinds.Add( row );
		_sources.Add( "" );
		_names.Add( row.AddChild( new Sandbox.UI.Label( "", "npc-text" ) ) );
		_paths.Add( row.AddChild( new Sandbox.UI.Label( "", "npc-text perf-note" ) ) );
		_counts.Add( row.AddChild( new Sandbox.UI.Label( "", "npc-number" ) ) );
		System.Action clean = () => _cleanup.Category( "npc", _sources[index], _names[index].Text );
		_clear.Add( row.AddChild( new SuperuserButton( "Clean up", "destructive ghost npc-action", clean ) ) );
	}

	public void Npcs( SuperuserPerformanceFeed stats )
	{
		var data = stats.First;
		_npcSummary.Text = data is null ? stats.Problem : "Active NPCs: " + data["npcs"].ToString();
		_npcCount.Text = _npcSummary.Text + "     /     Top 20 types";
		var types = data is null ? null : data["npcTypes"] as JsonArray;
		var count = types is null ? 0 : types.Count;
		_empty.Text = data is null ? stats.Problem : "No active NPCs";
		_empty.SetClass( "hidden", count != 0 );
		_clearNpcs.SetClass( "hidden", !_cleanup.CanClean );
		_clearNpcs.SetEnabled( count > 0, "No active NPCs" );
		for ( int i = 0; i < count; i++ )
		{
			if ( i == _kinds.Count ) AddKind( i );
			var source = types[i]["source"].ToString();
			if ( _sources[i] != source )
			{
				_sources[i] = source;
				var name = source.EndsWith( ".prefab" ) ? source.Substring( 0, source.Length - 7 ) : source;
				name = name.Substring( Math.Max( name.LastIndexOf( '/' ), name.LastIndexOf( '.' ) ) + 1 );
				_names[i].Text = name.Replace( '_', ' ' ).ToTitleCase();
				_paths[i].Text = source;
				_paths[i].Tooltip = source;
			}
			_counts[i].Text = types[i]["count"].ToString();
			_clear[i].SetClass( "hidden", !_cleanup.CanClean );
			_kinds[i].SetClass( "hidden", false );
		}
		for ( int i = count; i < _kinds.Count; i++ ) _kinds[i].SetClass( "hidden", true );
	}

	public void Resources( SuperuserMenuData data )
	{
		if ( !_resources.Update( data ) ) return;
		var result = _resources.First;
		_groups.Empty = "No add-on component groups found";
		_addons.Clear();
		if ( result is null )
		{
			_census.Text = _resources.Problem == "" ? "Scanning active components…" : _resources.Problem;
			_census.Tooltip = _census.Text;
			_groups.Empty = "";
		}
		else
		{
			_census.Text = "Props  " + result["props"] + "     Ragdolls  " + result["ragdolls"] + "     Vehicles  " + result["vehicles"] + "     Players  " + result["players"] + "     Components  " + result["components"] + (result["partial"].GetValue<bool>() ? " (partial)" : "");
			_census.Tooltip = _census.Text + "\nActive props and player controllers; other categories are estimates and can overlap.";
			foreach ( var node in result["groups"] as JsonArray )
			{
				var item = node as JsonObject;
				var row = new SuperuserTableRow();
				row.Key = item["group"].ToString();
				row.Cells.Add( row.Key );
				row.Cells.Add( item["components"].ToString() );
				row.Cells.Add( item["objects"].ToString() );
				row.Cells.Add( item["awake"].ToString() );
				row.SortKeys.Add( row.Key );
				for ( int i = 1; i < 4; i++ ) row.SortKeys.Add( row.Cells[i].PadLeft( 10, '0' ) );
				_addons.Add( row );
			}
		}
		_groups.SetRows( _addons );
	}

	void ConfirmPurge()
	{
		System.Action yes = () =>
		{
			_purgeRequest = SuperuserMenuSections.Change( _log, "purgetimeline confirm", "", "" );
			_purge.SetEnabled( false, "Waiting for host" );
		};
		SuperuserModal.Confirm( _log, "Purge timeline logs?", "Clear all recorded spikes, spawns and cleanups for everyone on this server? Graphs, player stats and moderation logs stay intact. This can't be undone.", "Purge logs", yes );
	}

	public void Timeline( SuperuserMenuData data, bool owners, JsonObject stats )
	{
		_purge.SetClass( "hidden", !data.Has( SuperuserPerformanceModule.Purge ) );
		if ( _purgeRequest != 0 )
		{
			var result = data.Result( _purgeRequest );
			if ( result is null || result.State != "pending" )
			{
				_purgeRequest = 0;
				if ( result is not null && result.State == "ok" )
				{
					data.ForgetPages( SuperuserPerformanceModule.Spikes );
					data.ForgetPages( "propprotection.events" );
				}
			}
		}
		_purge.SetEnabled( _purgeRequest == 0, "Waiting for host" );
		var changed = _spikes.Update( data );
		if ( owners && _events.Update( data ) ) changed = true;
		if ( owners != _owners ) changed = true;
		_owners = owners;
		if ( !owners ) _events.Reset( "" );
		var threshold = stats is null ? "" : " ≥ " + stats["spikeMs"].ToString() + " ms";
		_info.Text = "Last 15 min  /  Latest 20 spikes" + threshold + (owners ? " and 20 seconds of prop activity. Matched by UTC second." : ". Prop activity requires Prop Protection and owner access.");
		_info.Tooltip = _info.Text;
		if ( !changed ) return;
		_rows.Clear();
		var spikes = _spikes.Page;
		var events = _events.Page;
		var a = 0;
		var b = 0;
		while ( _rows.Count < 40 )
		{
			var spike = spikes is not null && a < spikes.Items.Count ? spikes.Items[a] as JsonObject : null;
			var batch = events is not null && b < events.Items.Count ? events.Items[b] as JsonObject : null;
			if ( spike is null && batch is null ) break;
			var left = SuperuserMenuHostRows.Long( spike, "time" );
			var right = SuperuserMenuHostRows.Long( batch, "time" );
			var time = Math.Max( left, right );
			if ( left == time ) a++;
			else spike = null;
			if ( right == time ) b++;
			else batch = null;
			var row = new SuperuserTableRow();
			row.Key = time.ToString();
			row.Cells.Add( new DateTime( 621355968000000000L + time * 10000000L ).ToString( "HH:mm:ss" ) );
			row.Cells.Add( spike is null ? "–" : spike["worst"].ToString() );
			row.Cells.Add( spike is null ? "–" : spike["awake"].ToString() );
			row.Cells.Add( spike is null ? "–" : spike["entities"].ToString() );
			row.Cells.Add( batch is null ? "–" : batch["spawns"].ToString() );
			row.Cells.Add( batch is null ? "–" : batch["removed"].ToString() );
			row.Tones.Add( "" );
			row.Tones.Add( spike is null ? "" : "warn" );
			_rows.Add( row );
		}
		_log.Empty = _spikes.Problem != "" ? _spikes.Problem : owners && _events.Problem != "" ? _events.Problem : "No recent timeline activity";
		_log.SetRows( _rows );
	}

	public bool Ready( bool owners ) => _resources.First is not null && _spikes.Page is not null && (!owners || _events.Page is not null);

	public void Report( JsonObject report, bool owners )
	{
		report["resources"] = JsonNode.Parse( _resources.First.ToJsonString() );
		report["spikes"] = _spikes.Rows();
		if ( owners ) report["activity"] = _events.Rows();
	}
}

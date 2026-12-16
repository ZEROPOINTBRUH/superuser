/// <summary>Frame counters are host-only. A client echoes one unreliable probe, never a claimed performance value.</summary>
public sealed class SuperuserPerformanceTracker : Component
{
	SuperuserPerformanceHistory _history;
	SuperuserPerformanceResources _resources;
	double _started;
	double _last;
	double _worst;
	int _frames;
	int _ticks;
	int _awake;
	int _dynamic;
	int _entities;
	int _npcCount;
	Dictionary<string, int> _npcs = new Dictionary<string, int>();
	int _fps;
	int _rate;
	double _ms;
	int _ping;
	int _peers;
	int _in;
	int _out;
	int _sequence;
	HashSet<Guid> _pending = new HashSet<Guid>();
	int _sent;
	int _slow;
	int _busy;
	double _alerted = -60.0;
	bool _alerts;
	int _lowFps;
	int _highPhysics;
	int _spike;
	long _time;
	Dictionary<int, string> _charts = new Dictionary<int, string>();
	string _stats;
	string _spikes;

	public void Begin( SuperuserPerformanceResources resources )
	{
		_resources = resources;
		_history = new SuperuserPerformanceHistory();
		_started = RealTime.NowDouble;
		_last = _started;
		Settings();
	}

	public void Settings()
	{
		_alerts = Superuser.SettingBool( "performance.alerts" );
		_lowFps = (int)Superuser.SettingNumber( "performance.fps" );
		_highPhysics = (int)Superuser.SettingNumber( "performance.awake" );
		_spike = (int)Superuser.SettingNumber( "performance.spike" );
		_slow = 0;
		_busy = 0;
	}

	protected override void OnFixedUpdate()
	{
		if ( _history is not null ) _ticks++;
	}

	protected override void OnUpdate()
	{
		if ( _history is null || !SuperuserHost.IsHostMachine() ) return;
		var now = RealTime.NowDouble;
		_worst = Math.Max( _worst, now - _last );
		_last = now;
		_frames++;
		_resources.Step( Scene );
		var seconds = now - _started;
		if ( seconds < 1.0 ) return;
		_fps = (int)Math.Round( _frames / seconds );
		_rate = (int)Math.Round( _ticks / seconds );
		_ms = Math.Round( seconds * 1000.0 / _frames, 1 );
		_time = SuperuserUtc.Seconds( DateTime.UtcNow );
		// Destroy() marks a hierarchy now but doesn't unlink it until the next frame.
		var previous = _entities;
		_entities = 0;
		foreach ( var go in Scene.GetAllObjects( true ) )
			if ( go.IsValid() && go.Parent is not null && go.Active && !go.IsDestroyed && !go.Root.IsDestroyed ) _entities++;
		if ( _entities < previous ) _resources.ObjectsRemoved();
		_npcs.Clear();
		_npcCount = 0;
		foreach ( var npc in Scene.GetAllComponents<BaseNpc>() )
		{
			if ( !npc.IsValid() || !npc.Active || npc.GameObject.IsDestroyed || npc.GameObject.Root.IsDestroyed ) continue;
			var type = npc.GameObject.PrefabInstanceSource;
			if ( string.IsNullOrEmpty( type ) ) type = npc.ToString();
			_npcs[type] = _npcs.ContainsKey( type ) ? _npcs[type] + 1 : 1;
			_npcCount++;
		}
		_dynamic = 0;
		_awake = 0;
		foreach ( var body in Scene.PhysicsWorld.Bodies )
		{
			if ( !body.Enabled || !body.MotionEnabled ) continue;
			var go = body.GameObject;
			if ( !go.IsValid() || go.IsDestroyed || go.Root.IsDestroyed ) continue;
			_dynamic++;
			if ( !body.Sleeping ) _awake++;
		}
		_history.Record( _time, _frames, seconds, (int)Math.Round( _worst * 1000.0 ), _awake, _entities, _sent, _pending.Count );
		_started = now;
		_frames = 0;
		_ticks = 0;
		_worst = 0.0;
		_stats = null;
		_spikes = null;
		_charts.Clear();
		NetworkSample();
		if ( _alerts ) Alert( now );
	}

	void NetworkSample()
	{
		var inbound = 0f;
		var outbound = 0f;
		var ping = 0;
		_peers = 0;
		_pending.Clear();
		foreach ( var peer in Connection.All )
		{
			if ( peer.IsHost || !peer.IsActive ) continue;
			ping += (int)peer.Ping;
			_peers++;
			_pending.Add( peer.Id );
			// The approved stats value is serializable, but ConnectionStats members aren't individually scriptable.
			var stats = JsonNode.Parse( Json.Serialize( peer.Stats ) ) as JsonObject;
			inbound += stats["InBytesPerSecond"].GetValue<float>();
			outbound += stats["OutBytesPerSecond"].GetValue<float>();
		}
		_ping = _peers > 0 ? ping / _peers : 0;
		_in = (int)Math.Round( inbound );
		_out = (int)Math.Round( outbound );
		_sent = _pending.Count;
		if ( _sent > 0 ) Probe( ++_sequence );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Unreliable )]
	public void Probe( int sequence )
	{
		if ( Networking.IsHost || Rpc.Caller is null || !Rpc.Caller.IsHost ) return;
		Echo( sequence );
	}

	[Rpc.Host( NetFlags.Unreliable )]
	public void Echo( int sequence )
	{
		if ( _history is not null && sequence == _sequence && Rpc.Caller is not null ) _pending.Remove( Rpc.Caller.Id );
	}

	void Alert( double now )
	{
		_slow = _fps < _lowFps ? _slow + 1 : 0;
		_busy = _awake > _highPhysics ? _busy + 1 : 0;
		if ( (_slow < 3 && _busy < 3) || now - _alerted < 60.0 ) return;
		_alerted = now;
		var reason = _slow >= 3 ? "Low host FPS" : "High physics activity";
		var text = reason + ": " + _fps + " FPS, " + _awake + " awake bodies. See Performance.";
		foreach ( var peer in Connection.All )
			if ( Superuser.Has( peer, SuperuserPerformanceModule.View ) ) Superuser.Notify( peer, text );
	}

	public void PurgeSpikes()
	{
		_history.PurgeSpikes();
		_spikes = null;
	}

	public string Answer( string list, string key )
	{
		if ( _time == 0 ) return SuperuserPerformanceModule.Page( new JsonArray() );
		if ( list == SuperuserPerformanceModule.Spikes )
		{
			_spikes ??= SuperuserPerformanceModule.Page( _history.Spikes( _spike ) );
			return _spikes;
		}
		if ( list == SuperuserPerformanceModule.History )
		{
			var span = key == "15" ? 15 : key == "5" ? 5 : 1;
			if ( _charts.ContainsKey( span ) ) return _charts[span];
			var chart = new JsonObject();
			chart["time"] = JsonValue.Create( _time );
			chart["seconds"] = JsonValue.Create( span );
			chart["buckets"] = _history.Chart( span );
			_charts[span] = SuperuserPerformanceModule.One( chart );
			return _charts[span];
		}
		if ( _stats is not null ) return _stats;
		var item = new JsonObject();
		item["time"] = JsonValue.Create( _time );
		item["fps"] = JsonValue.Create( _fps );
		item["ms"] = JsonValue.Create( _ms );
		item["average"] = JsonValue.Create( _history.Average );
		item["worst"] = JsonValue.Create( _history.Worst );
		item["ticks"] = JsonValue.Create( _rate );
		item["target"] = JsonValue.Create( (int)Math.Round( Scene.FixedUpdateFrequency ) );
		item["entities"] = JsonValue.Create( _entities );
		item["npcs"] = JsonValue.Create( _npcCount );
		var kinds = new JsonArray();
		var names = _npcs.Keys.ToList();
		names.Sort( ( a, b ) => _npcs[a] == _npcs[b] ? string.CompareOrdinal( a, b ) : _npcs[b] - _npcs[a] );
		for ( int i = 0; i < names.Count && i < 20; i++ )
		{
			var row = new JsonObject();
			row["source"] = JsonValue.Create( names[i] );
			row["count"] = JsonValue.Create( _npcs[names[i]] );
			kinds.Add( row );
		}
		item["npcTypes"] = kinds;
		item["awake"] = JsonValue.Create( _awake );
		item["dynamic"] = JsonValue.Create( _dynamic );
		item["ping"] = JsonValue.Create( _ping );
		item["peers"] = JsonValue.Create( _peers );
		item["inBps"] = JsonValue.Create( _in );
		item["outBps"] = JsonValue.Create( _out );
		item["probes"] = JsonValue.Create( _history.Probes );
		item["lost"] = JsonValue.Create( _history.Lost );
		item["spikeMs"] = JsonValue.Create( _spike );
		item["alertFps"] = JsonValue.Create( _alerts ? _lowFps : 0 );
		item["alertBodies"] = JsonValue.Create( _alerts ? _highPhysics : 0 );
		_stats = SuperuserPerformanceModule.One( item );
		return _stats;
	}
}

/// <summary>
/// ESP / wallhack behaviour (review only, never acts). A few times a second, for each player it looks at and every
/// other player they can't see (a line from their eyes to the other's head and chest is blocked), it asks whether the
/// crosshair is on where that player is now, or on where they were a moment ago. Game sense, sound and memory aim a
/// player at where an unseen enemy was as well as where they are; only seeing through walls favours the present. The
/// samples on one but not the other are counted and compared (McNemar: z = (now − past) / √(now + past)), and the
/// player must also stand out from everyone else on the server the same way.
/// Method and numbers from OSAntiCheat's NullTestDetector (MIT): 1.5 s past, at least 400 such samples (the samples of
/// one engagement run together), z of 3 or more against both the absolute test and the population, a flag each time z
/// reaches a new whole number. Its live data had one review session in five days, the confirmed cheater.
/// </summary>
public sealed class CAnticheatWallhackCheck : CAnticheatCheck
{
	const double Past = 1.5;
	// The crosshair counts as on a body within this many degrees of it
	const double Cone = 2;
	const double Range = 4000;
	const double Radius = 16;
	const double Height = 72;
	// Looker-other pairs judged a tick (each: two seeks, at most two traces)
	const int MostPairs = 32;

	CAnticheatAimSight _sight = new CAnticheatAimSight();
	Dictionary<string, int> _now = new Dictionary<string, int>();
	Dictionary<string, int> _past = new Dictionary<string, int>();
	Dictionary<string, int> _band = new Dictionary<string, int>();
	long _allNow;
	long _allPast;
	// Where the pair walk stands, and the looker it is on
	int _looker;
	int _other;
	bool _lookerReady;
	bool _lookerOk;
	CAnticheatHistory _history;
	PlayerController _controller;
	Vector3 _eye;
	double _pitch;
	double _yaw;
	double _at;
	string _id = "";

	public override string Id() => "wallhack";
	public override string Title() => "ESP / wallhack";
	public override string Description() => "A crosshair that follows players behind walls where they are now, more than where they were and more than everyone else's does. For review only: it never acts.";
	public override string Actions() => "log";
	public override bool StartsOn() => false;
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "z", "number", "Score to flag (z)", "How far the crosshair's lean towards unseen players' present must stand out (standard deviations).", 2, 10, "4", "3", "2.5", false );
		Setting( "samples", "integer", "Samples needed", "Moments on one position but not the other before the score is trusted.", 100, 5000, "600", "400", "300", false );
		Setting( "population", "integer", "Samples for the server's baseline", "Everyone else's samples needed before the player is also compared with them.", 50, 5000, "200", "200", "200", true );
	}

	public override void OnTick( int budget )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is null || !module.AimReady ) return;
		// A pair walk can span a stall. Discard the cached view and require both target positions after it.
		var since = module.AimHealth.Since;
		if ( _at - Past < since ) _lookerReady = false;
		var now = RealTime.Now;
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		_sight.Refresh( scene, now );
		var players = Connection.All;
		var count = players.Count;
		if ( count < 2 ) return;
		// A budget of pairs (looker, other), not of lookers: the work grows with the square of the players, so each tick
		// takes the next MostPairs pairs and the next tick resumes where this one stopped
		var pairs = 0;
		for ( int visited = 0; visited < count * count && pairs < MostPairs; visited++ )
		{
			if ( _other >= count )
			{
				_other = 0;
				_looker++;
				_lookerReady = false;
			}

			if ( _looker >= count )
			{
				_looker = 0;
				_lookerReady = false;
			}

			var other = players[_other++];
			var player = players[_looker];
			if ( other.Id == player.Id ) continue;
			if ( !_lookerReady )
			{
				_lookerReady = true;
				_lookerOk = Prepare( player ) && _at - Past >= since;
			}

			if ( !_lookerOk ) continue;
			pairs++;
			Pair( scene, player, other );
		}
	}

	// The looker's eyes, view and the moment of what they saw, kept while their pairs are judged
	bool Prepare( Connection player )
	{
		if ( !Watching( player ) ) return false;
		_history = History( player ) as CAnticheatHistory;
		_controller = _sight.Controller( player );
		if ( _history is null || _history.Ticks == 0 || _controller is null || _sight.Seated( _controller ) ) return false;
		_eye = new Vector3( _history.TickX( 0 ), _history.TickY( 0 ), _history.TickZ( 0 ) + (float)_sight.EyeHeight( _controller ) );
		_pitch = _history.TickPitch( 0 );
		_yaw = _history.TickYaw( 0 );
		// The view is the player's a moment ago; what they saw of others is that much older again
		_at = _history.TickTime( 0 ) - CAnticheatAimSight.Lag - player.Ping / 1000.0;
		_id = player.SteamId.ToString();
		return true;
	}

	void Pair( Scene scene, Connection player, Connection other )
	{
		var target = History( other ) as CAnticheatHistory;
		var body = _sight.Controller( other );
		if ( target is null || body is null || !target.Seek( _at ) ) return;
		var nowX = target.SeekX;
		var nowY = target.SeekY;
		var nowZ = target.SeekZ;
		var eye = _eye;
		var onNow = CAnticheatAim.Beside( eye.x, eye.y, eye.z, _pitch, _yaw, nowX, nowY, nowZ, Radius, Height ) <= Cone;
		var onPast = target.Seek( _at - Past ) && CAnticheatAim.Beside( eye.x, eye.y, eye.z, _pitch, _yaw, target.SeekX, target.SeekY, target.SeekZ, Radius, Height ) <= Cone;
		if ( onNow == onPast ) return;
		var feet = new Vector3( nowX, nowY, nowZ );
		if ( eye.Distance( feet ) > Range || Seen( scene, _controller, body, eye, feet ) ) return;
		Count( player, _id, onNow );
	}

	// A clear line from the eyes to the other's head or chest
	static bool Seen( Scene scene, PlayerController looker, PlayerController other, Vector3 eye, Vector3 feet )
	{
		var root = other.GameObject.Root;
		for ( int i = 0; i < 2; i++ )
		{
			var trace = scene.Trace.Ray( eye, feet + Vector3.Up * (i == 0 ? 64f : 40f) )
				.IgnoreGameObjectHierarchy( looker.GameObject.Root )
				.WithoutTags( "trigger", "playerclip", "ragdoll" )
				.Run();
			if ( !trace.Hit || (trace.GameObject is not null && trace.GameObject.Root.Id == root.Id) ) return true;
		}

		return false;
	}

	void Count( Connection player, string id, bool onNow )
	{
		var b = (_now.ContainsKey( id ) ? _now[id] : 0) + (onNow ? 1 : 0);
		var c = (_past.ContainsKey( id ) ? _past[id] : 0) + (onNow ? 0 : 1);
		_now[id] = b;
		_past[id] = c;
		if ( onNow ) _allNow++;
		else _allPast++;
		var n = b + c;
		if ( n < Number( "samples" ) ) return;
		var z = (b - c) / Math.Sqrt( n );
		var restNow = _allNow - b;
		var rest = restNow + _allPast - c;
		var share = (double)b / n;
		var restShare = rest > 0 ? (double)restNow / rest : 0;
		var relative = z;
		if ( rest >= Number( "population" ) )
		{
			var pooled = (double)(b + restNow) / (n + rest);
			var error = Math.Sqrt( pooled * (1 - pooled) * (1.0 / n + 1.0 / rest) );
			relative = error > 0 ? (share - restShare) / error : 0;
		}

		var score = Math.Min( z, relative );
		var band = (int)Math.Floor( score );
		if ( score < Number( "z" ) || band <= (_band.ContainsKey( id ) ? _band[id] : 0) ) return;
		_band[id] = band;
		var reason = $"their crosshair was on players behind walls where they were now {b} times and where they had been {c} times (z {Math.Round( score, 1 )}; {Math.Round( share * 100 )}% now, everyone else {Math.Round( restShare * 100 )}%)";
		var facts = new CAnticheatFacts();
		facts.Add( "on the present only", b );
		facts.Add( "on the past only", c );
		facts.Add( "z (own)", Math.Round( z, 2 ) );
		facts.Add( "z (against everyone else)", Math.Round( relative, 2 ) );
		facts.Add( "everyone else's samples", rest );
		Note( player, reason, facts.Json() );
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		_now.Remove( id );
		_past.Remove( id );
		_band.Remove( id );
	}

	public override void OnStop()
	{
		_now.Clear();
		_past.Clear();
		_band.Clear();
		_history = null;
		_controller = null;
		_lookerReady = false;
		_allNow = 0;
		_allPast = 0;
	}
}

/// <summary>
/// Cameras: where each player's game draws its view from (reported on <see cref="CAnticheatBeat"/>) against their
/// recent eye trajectory on the host. A view far from the eyes is Sandbox's own in a seat or vehicle, while driving a
/// prop (plus its post-destroy hold), noclipping when allowed, thrown by a blast, dead, through a camera entity, or in
/// Sandbox's free camera (which takes the controls, so the player stands still). A view that stays far away across
/// reports after the player turns or fires is a free camera or third-person cheat used to see around walls.
/// </summary>
public sealed class CAnticheatCameraCheck : CAnticheatCheck
{
	const double AskSeconds = 1;
	const double CameraEntityReach = 96;
	const double DriveGraceSeconds = 2;
	const double TurnNoise = 1;
	const int MostPlayers = 256;
	const int MostCameras = 256;

	Dictionary<Guid, double> _usedAt = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _askAt = new Dictionary<Guid, double>();
	Dictionary<Guid, int> _streak = new Dictionary<Guid, int>();
	Dictionary<Guid, int> _active = new Dictionary<Guid, int>();
	Dictionary<Guid, double> _streakAt = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _reportAt = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _turned = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _yaw = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _far = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _driveGrace = new Dictionary<Guid, double>();
	List<Player> _players = new List<Player>();
	int _next;

	public override string Id() => "camera";
	public override string Title() => "Cameras";
	public override string Description() => "A player's view drawn far from their eyes while they keep playing (turning, shooting), without a seat, vehicle, driven prop or camera entity: a free camera or third-person cheat to see around walls.";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "distance", "integer", "Distance from the eyes (units)", "A view this far from the player's eyes counts as away (third person sits about 100 behind).", 150, 5000, "600", "400", "250", false );
		Setting( "reports", "integer", "Reports in a row", "Views away in a row (about one a second) before a flag.", 1, 30, "5", "3", "2", false );
		Setting( "turn", "integer", "Turned while away (degrees)", "How far the player must turn while the view is away (or fire once) to count as still playing.", 5, 360, "45", "20", "10", true );
	}

	public override void OnTick( int budget )
	{
		var scene = Game.ActiveScene;
		var beat = CAnticheatBeat.Ensure( scene );
		var module = Runtime as CAnticheatModule;
		if ( beat is null || module is null ) return;
		beat.KeepView();
		if ( !module.Config.CheckOn( "heartbeat" ) && beat.Waiting > 0 ) beat.Take( beat.Waiting );
		_players.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( _players.Count >= MostPlayers ) break;
			if ( player.Network.Owner is not null && Watching( player.Network.Owner ) ) _players.Add( player );
		}

		if ( _players.Count == 0 ) return;
		var now = (double)RealTime.Now;
		var looked = Math.Min( budget, _players.Count );
		for ( int i = 0; i < looked; i++ ) Look( beat, _players[(_next + i) % _players.Count], now );
		_next = (_next + looked) % _players.Count;
	}

	void Look( CAnticheatBeat beat, Player player, double now )
	{
		var owner = player.Network.Owner;
		var id = owner.Id;
		if ( !_askAt.ContainsKey( id ) || now >= _askAt[id] )
		{
			_askAt[id] = now + AskSeconds;
			beat.SendAskView( owner );
		}

		var at = beat.ViewAt( owner );
		if ( at < 0 || (_usedAt.ContainsKey( id ) && at <= _usedAt[id]) ) return;
		_usedAt[id] = at;
		var view = beat.View( owner );
		var eyes = player.Controller is null ? player.WorldPosition : player.Controller.EyePosition;
		var history = History( owner ) as CAnticheatHistory;
		var far = Distance( history, player, owner, view, eyes, at, now );
		if ( far < Number( "distance" ) || Excused( player, owner, view, history, now ) )
		{
			ResetStreak( id );
			return;
		}

		Advance( id, owner, player, history, view, eyes, far, at );
	}

	void Advance( Guid id, Connection owner, Player player, CAnticheatHistory history, Vector3 view, Vector3 eyes, double far, double at )
	{
		var sampleAt = at - Math.Clamp( owner.Ping / 2000.0, 0.0, 0.5 );
		var streak = (_streak.ContainsKey( id ) ? _streak[id] : 0) + 1;
		_streak[id] = streak;
		_far[id] = Math.Max( far, streak == 1 || !_far.ContainsKey( id ) ? 0 : _far[id] );
		var yaw = YawAt( history, player, sampleAt );
		if ( streak == 1 )
		{
			_streakAt[id] = sampleAt;
			_reportAt[id] = sampleAt;
			_turned[id] = 0;
			_active[id] = 0;
			_yaw[id] = yaw;
			return;
		}

		var step = TurnedBetween( history, _reportAt[id], sampleAt, _yaw[id], yaw );
		var firedStep = FiredBetween( history, _reportAt[id], sampleAt );
		var fired = FiredBetween( history, _streakAt[id], sampleAt );
		_reportAt[id] = sampleAt;
		_yaw[id] = yaw;
		if ( step >= TurnNoise || firedStep > 0 )
		{
			_turned[id] += step;
			_active[id]++;
		}
		else if ( _turned[id] >= Number( "turn" ) || fired > 0 ) _active[id]++;
		else
		{
			_turned[id] = 0;
			_active[id] = 0;
		}

		var need = (int)Number( "reports" );
		if ( streak < need || _active[id] < Math.Min( 2, need ) ) return;
		if ( _turned[id] < Number( "turn" ) && fired == 0 ) return;
		var facts = new CAnticheatFacts()
			.Add( "view from the eyes (units)", Math.Round( far ) )
			.Add( "farthest this run (units)", Math.Round( _far[id] ) )
			.Add( "reports away in a row", streak )
			.Add( "turned while away (degrees)", Math.Round( _turned[id] ) )
			.Add( "shots while away", fired )
			.Text( "view", $"{Math.Round( view.x )}, {Math.Round( view.y )}, {Math.Round( view.z )}" )
			.Text( "eyes", $"{Math.Round( eyes.x )}, {Math.Round( eyes.y )}, {Math.Round( eyes.z )}" );
		FlagWith( owner, $"view {Math.Round( far )} units from their eyes for {streak} reports while still playing (turned {Math.Round( _turned[id] )}°, {fired} shots)", facts.Json() );
		ResetStreak( id );
	}

	// Closest distance from the reported view to the player's recent eye trajectory, minus fast-movement prediction slack
	static double Distance( CAnticheatHistory history, Player player, Connection owner, Vector3 view, Vector3 eyes, double at, double now )
	{
		var best = (double)view.Distance( eyes );
		var rtt = Math.Clamp( owner.Ping / 1000.0, 0.0, 1.0 );
		if ( history is not null )
		{
			var from = at - rtt - 0.35;
			var offset = eyes - player.WorldPosition;
			for ( int back = 0; back < history.Ticks && back < CAnticheatHistory.MostTicks; back++ )
			{
				var t = history.TickTime( back );
				if ( t > now ) continue;
				if ( t < from ) break;
				var past = new Vector3( history.TickX( back ), history.TickY( back ), history.TickZ( back ) ) + offset;
				var d = (double)view.Distance( past );
				if ( d < best ) best = d;
			}
		}

		var speed = player.Controller is null ? 0.0 : (double)player.Controller.Velocity.Length;
		var slack = Math.Min( speed * (rtt * 0.5 + 0.1), 400.0 );
		return Math.Max( 0.0, best - slack );
	}

	// Sandbox's own reasons for a view away from the eyes, as the host sees them
	bool Excused( Player player, Connection owner, Vector3 view, CAnticheatHistory history, double now )
	{
		if ( player.Health <= 0 || player.Controller is null ) return true;
		var driving = player.Driving is not null && player.Driving.IsValid();
		var seated = player.GameObject.Root != player.GameObject || driving || player.Controller.Mode is Sandbox.Movement.SitMoveMode;
		if ( seated )
		{
			_driveGrace[owner.Id] = now + DriveGraceSeconds;
			return true;
		}

		if ( _driveGrace.ContainsKey( owner.Id ) && now < _driveGrace[owner.Id] ) return true;
		if ( player.IsNoclipping && ServerSettings.CanNoclip( owner ) ) return true;
		if ( history is not null && now < history.ExcusedUntil ) return true;
		return NearCamera( owner, view );
	}

	static bool NearCamera( Connection owner, Vector3 view )
	{
		var rtt = Math.Clamp( owner.Ping / 1000.0, 0.0, 0.5 );
		var scanned = 0;
		foreach ( var camera in Game.ActiveScene.GetAllComponents<CameraEntity>() )
		{
			if ( ++scanned > MostCameras ) break;
			if ( !camera.Active ) continue;
			var body = camera.GameObject.Root.Components.Get<Rigidbody>();
			var speed = body is null ? 0.0 : (double)body.Velocity.Length;
			var reach = CameraEntityReach + Math.Min( speed * (rtt + 0.25), 500.0 );
			if ( camera.ViewTransform.Position.Distance( view ) < reach || camera.WorldPosition.Distance( view ) < reach ) return true;
		}

		return false;
	}

	static double YawAt( CAnticheatHistory history, Player player, double at )
	{
		if ( history is not null && history.Seek( at ) ) return (double)history.SeekYaw;
		return player.Controller is null ? 0.0 : (double)player.Controller.EyeAngles.yaw;
	}

	static double TurnedBetween( CAnticheatHistory history, double from, double to, double prevYaw, double endYaw )
	{
		if ( history is null || history.Ticks < 2 ) return YawStep( prevYaw, endYaw );
		var total = 0.0;
		var hasLast = false;
		var lastYaw = 0.0;
		for ( int back = 0; back < history.Ticks && back < CAnticheatHistory.MostTicks; back++ )
		{
			var t = history.TickTime( back );
			if ( t > to ) continue;
			var yaw = (double)history.TickYaw( back );
			if ( hasLast ) total += YawStep( yaw, lastYaw );
			lastYaw = yaw;
			hasLast = true;
			if ( t <= from ) break;
		}

		return hasLast ? total : YawStep( prevYaw, endYaw );
	}

	static double YawStep( double a, double b )
	{
		var step = Math.Abs( b - a ) % 360.0;
		return step > 180.0 ? 360.0 - step : step;
	}

	static int FiredBetween( CAnticheatHistory history, double from, double to )
	{
		if ( history is null ) return 0;
		var count = 0;
		for ( int back = 0; back < history.Fires && back < CAnticheatHistory.MostFires; back++ )
		{
			var t = history.FireTime( back );
			if ( t > to ) continue;
			if ( t < from ) break;
			count++;
		}

		return count;
	}

	void ResetStreak( Guid id )
	{
		_streak[id] = 0;
		_active[id] = 0;
		_turned[id] = 0;
	}

	public override void OnLeave( Connection player )
	{
		var id = player.Id;
		_usedAt.Remove( id );
		_askAt.Remove( id );
		_streak.Remove( id );
		_active.Remove( id );
		_streakAt.Remove( id );
		_reportAt.Remove( id );
		_turned.Remove( id );
		_yaw.Remove( id );
		_far.Remove( id );
		_driveGrace.Remove( id );
	}

	public override void OnStop()
	{
		CAnticheatBeat.Remove( Game.ActiveScene );
		_streak.Clear();
		_active.Clear();
		_turned.Clear();
		_driveGrace.Clear();
	}
}

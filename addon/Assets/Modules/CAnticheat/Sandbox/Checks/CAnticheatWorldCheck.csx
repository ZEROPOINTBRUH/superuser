/// <summary>
/// Out of world: a player's own machine says where they are, so a game that ignores collision can stand outside the
/// map or put its eyes inside the walls to look through them. This check flags a player beyond the map's bounds (the
/// map's own extent unioned with its static scene geometry) for a while, and eyes inside the map's static walls (never
/// props, even frozen ones) for a while, unless Sandbox allows them noclip or something moves them (a seat, a physgun,
/// an explosion, a staff command).
/// </summary>
public sealed class CAnticheatWorldCheck : CAnticheatMotionCheck
{
	const int MostMaps = 64;
	const int MostColliders = 8192;
	const int MostTraceHits = 16;
	const double BoundsSeconds = 60;
	const double RetrySeconds = 5;
	// A staff command putting a player somewhere odd (bring, goto, send) is forgiven for this long
	const double StaffSeconds = 5;
	const float EyeRadius = 2f;

	Vector3 _mins;
	Vector3 _maxs;
	bool _hasBounds;
	bool _mapReady;
	double _boundsAt = -1000;
	Scene _boundsScene;
	Dictionary<Guid, double> _outSince = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _insideSince = new Dictionary<Guid, double>();

	public override string Id() => "world";
	public override string Title() => "Out of world";
	public override string Description() => "A player outside the map's bounds, or with their eyes inside the map's walls, for a while without noclip. Log only out of the box: holes in a map can drop honest players out of it.";
	public override string DefaultAction() => "log";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "margin", "integer", "Outside the bounds (units)", "How far beyond the map's bounds (sides and floor) a player may be.", 64, 8192, "1024", "512", "256", false );
		Setting( "sky", "integer", "Above the bounds (units)", "How far above the map's top a player may be (explosions and jump pads throw players high).", 256, 16384, "4096", "2048", "1024", true );
		Setting( "seconds", "number", "Time outside (s)", "How long a player may stay outside before it is flagged.", 0.5, 30, "3", "2", "1", false );
		Setting( "inside", "number", "Time with eyes in walls (s)", "How long a player's eyes may stay inside the map's walls.", 0.2, 30, "2", "1", "0.5", false );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var owner = body.Components.Get<Player>();
		if ( owner is null || fresh || excused || NoclipAllowed( body ) || MovedLately( player.Id, now, StaffSeconds ) )
		{
			Forget( player );
			return;
		}

		Bounds( body.Scene, now );
		Outside( player, body.WorldPosition, now );
		Inside( player, owner, now );
	}

	void Outside( Connection player, Vector3 at, double now )
	{
		var id = player.Id;
		var beyond = _hasBounds ? Beyond( at, (float)Number( "sky" ) ) : 0f;
		if ( beyond <= Number( "margin" ) )
		{
			_outSince.Remove( id );
			return;
		}

		if ( !_outSince.ContainsKey( id ) )
		{
			_outSince[id] = now;
			return;
		}

		var time = now - _outSince[id];
		if ( time < Number( "seconds" ) ) return;
		_outSince[id] = now;
		var facts = new CAnticheatFacts()
			.Add( "outside by (units)", Math.Round( beyond ) )
			.Add( "allowed (units)", Number( "margin" ) )
			.Add( "for (s)", Math.Round( time, 1 ) )
			.Text( "at", $"{Math.Round( at.x )}, {Math.Round( at.y )}, {Math.Round( at.z )}" );
		FlagWith( player, $"stayed {Math.Round( beyond )} units outside the map for {Math.Round( time, 1 )} s", facts.Json() );
	}

	// How far the point is beyond the bounds: past a side or under the floor, or more than the sky allowance over the top
	float Beyond( Vector3 at, float sky )
	{
		var x = Math.Max( Math.Max( _mins.x - at.x, at.x - _maxs.x ), 0f );
		var y = Math.Max( Math.Max( _mins.y - at.y, at.y - _maxs.y ), 0f );
		var below = Math.Max( _mins.z - at.z, 0f );
		var above = Math.Max( at.z - _maxs.z - sky, 0f );
		return Math.Max( Math.Max( x, y ), Math.Max( below, above ) );
	}

	void Inside( Connection player, Player owner, double now )
	{
		var id = player.Id;
		var wall = InsideMapWall( owner );
		if ( wall is null )
		{
			_insideSince.Remove( id );
			return;
		}

		if ( !_insideSince.ContainsKey( id ) )
		{
			_insideSince[id] = now;
			return;
		}

		var time = now - _insideSince[id];
		if ( time < Number( "inside" ) ) return;
		_insideSince[id] = now;
		var facts = new CAnticheatFacts().Text( "wall", wall ).Add( "for (s)", Math.Round( time, 1 ) );
		FlagWith( player, $"kept their eyes inside a wall ({wall}) for {Math.Round( time, 1 )} s", facts.Json() );
	}

	static string InsideMapWall( Player owner )
	{
		var eye = owner.EyeTransform.Position;
		var query = owner.Scene.Trace.Sphere( EyeRadius, eye, eye )
			.IgnoreDynamic()
			.WithoutTags( "player", "playercontroller", "trigger", "playerclip", "ragdoll", "camera_entity", "noclip", "superuser_jail" )
			.IgnoreGameObjectHierarchy( owner.GameObject.Root );
		var seen = 0;
		foreach ( var hit in query.RunAll() )
		{
			if ( ++seen > MostTraceHits ) break;
			if ( hit.StartedSolid && CAnticheatReach.IsMapSolid( hit.GameObject ) )
				return hit.GameObject is null ? "the world" : hit.GameObject.Name;
		}

		return null;
	}

	// The map's extent: map instances unioned with static non-prop scene colliders; retries quickly while a map loads
	void Bounds( Scene scene, double now )
	{
		var refresh = _mapReady ? BoundsSeconds : RetrySeconds;
		if ( scene == _boundsScene && now - _boundsAt < refresh ) return;
		_boundsScene = scene;
		_boundsAt = now;
		_hasBounds = false;
		_mapReady = false;
		var hasMap = false;
		var maps = 0;
		foreach ( var map in scene.GetAllComponents<MapInstance>() )
		{
			if ( ++maps > MostMaps ) break;
			hasMap = true;
			var box = map.Bounds;
			if ( box.Size.Length > 1f )
			{
				Grow( box );
				_mapReady = true;
			}
		}

		var seen = 0;
		foreach ( var collider in scene.GetAllComponents<Collider>() )
		{
			if ( ++seen > MostColliders ) break;
			if ( collider.Static && CAnticheatReach.IsMapSolid( collider.GameObject ) ) Grow( collider.GetWorldBounds() );
		}

		if ( !hasMap && _hasBounds ) _mapReady = true;
	}

	void Grow( BBox box )
	{
		_mins = _hasBounds ? Vector3.Min( _mins, box.Mins ) : box.Mins;
		_maxs = _hasBounds ? Vector3.Max( _maxs, box.Maxs ) : box.Maxs;
		_hasBounds = true;
	}

	public override void Forget( Connection player )
	{
		_outSince.Remove( player.Id );
		_insideSince.Remove( player.Id );
	}
}

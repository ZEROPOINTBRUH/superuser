/// <summary>
/// Players' bodies on the host: finding a connection and its Sandbox player by Steam ID, where they stand and look,
/// and a clear place for a body near a point (nothing in the way of a standing player's hull).
/// </summary>
public static class SuperuserPlayerCommandsBodies
{
	const int Rings = 4;
	const int PerRing = 8;
	const float RingStep = 40f;

	static BBox Hull() => new BBox( new Vector3( -16f, -16f, 0f ), new Vector3( 16f, 16f, 72f ) );

	/// <summary>The online connection with this Steam ID, or null.</summary>
	public static Connection Find( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return connection;
		return null;
	}

	public static string Id( Connection connection ) => connection is null ? "" : connection.SteamId.ToString();

	/// <summary>The connection's living body, or null while dead (or before their first spawn).</summary>
	public static Player Body( Connection connection )
	{
		if ( connection is null ) return null;
		var player = Player.FindForConnection( connection );
		return player is not null && player.IsValid() && player.Health > 0 ? player : null;
	}

	/// <summary>A clear spot for a standing player as close to <c>wanted</c> as possible (dropped to the floor); <c>ignore</c> is the body being moved.</summary>
	public static Vector3 ClearSpot( Vector3 wanted, GameObject ignore )
	{
		var hull = Hull();
		var floor = SpawnPlacement.DropToFloor( wanted, hull, 512f, ignore );
		if ( Fits( floor, ignore ) ) return floor;
		for ( var ring = 1; ring <= Rings; ring++ )
		{
			for ( var step = 0; step < PerRing; step++ )
			{
				var angle = step * (MathF.PI * 2f / PerRing);
				var candidate = wanted + new Vector3( MathF.Cos( angle ), MathF.Sin( angle ), 0f ) * (ring * RingStep);
				var dropped = SpawnPlacement.DropToFloor( candidate, hull, 512f, ignore );
				if ( Fits( dropped, ignore ) ) return dropped;
			}
		}

		return floor;
	}

	/// <summary>Whether a standing player fits where this one stands (false: stuck in the world, a prop or another player).</summary>
	public static bool IsClear( Player player ) => Fits( player.WorldPosition, player.GameObject );

	/// <summary>Whether a standing player's hull, lifted off the floor a little, overlaps nothing solid at <c>feet</c>.</summary>
	public static bool Fits( Vector3 feet, GameObject ignore )
	{
		var body = new BBox( new Vector3( -15f, -15f, 2f ), new Vector3( 15f, 15f, 70f ) );
		var trace = Game.ActiveScene.Trace.Box( body, feet, feet + Vector3.Up ).WithoutTags( "trigger", "ragdoll" );
		if ( ignore is not null && ignore.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( ignore );
		var result = trace.Run();
		return !result.Hit && !result.StartedSolid;
	}

	/// <summary>Where the player looks: the first thing hit within 8192 units, stepped back off it; their eye when nothing is hit.</summary>
	public static Vector3 LookPoint( Player player )
	{
		var eye = player.EyeTransform;
		var end = eye.Position + eye.Rotation.Forward * 8192f;
		var trace = player.Scene.Trace.Ray( eye.Position, end ).IgnoreGameObjectHierarchy( player.GameObject ).WithoutTags( "trigger" ).Run();
		return trace.Hit ? trace.EndPosition + trace.Normal * 24f : eye.Position;
	}

	/// <summary>A spot a little in front of the player, where a brought player lands.</summary>
	public static Vector3 InFront( Player player )
	{
		var forward = player.EyeTransform.Rotation.Forward.WithZ( 0f ).Normal;
		return player.WorldPosition + forward * 64f;
	}

	/// <summary>The yaw that faces from <c>from</c> towards <c>to</c>.</summary>
	public static float YawTowards( Vector3 from, Vector3 to )
	{
		var direction = (to - from).WithZ( 0f );
		return direction.Length < 1f ? 0f : Rotation.LookAt( direction.Normal ).Yaw();
	}
}

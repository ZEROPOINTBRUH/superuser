/// <summary>
/// What a player can reach and see from where the host sees them, what is welded together, and what the server's rules
/// let them touch: shared by the prop checks. Only the map's static walls count as walls; props (moving or frozen),
/// ghosts, jail cages, players and triggers don't.
/// </summary>
public static class CAnticheatReach
{
	// Third-person cameras sit behind the eyes: the farthest believed, and the step looked along
	const float MostCameraReach = 512f;
	const float CameraStep = 32f;
	const int MostGuns = 256;
	const int MostTraceHits = 16;
	const int MostConnectedRoots = 64;
	const int MostBodyChecks = 128;
	const int MostJointChecks = 256;
	const float FootRadius = 12f;
	const float FloorDepth = 32f;
	const string JailTag = "superuser_jail";

	/// <summary>The player's Player (null for none, or one that left).</summary>
	public static Player PlayerOf( Connection connection ) => connection is null ? null : Player.FindForConnection( connection );

	/// <summary>The physgun a player's machine controls (null for none).</summary>
	public static Physgun PhysgunOf( Connection connection )
	{
		if ( connection is null ) return null;
		var player = PlayerOf( connection );
		var owned = player is null ? null : player.GameObject.Components.Get<Physgun>( FindMode.EverythingInSelfAndDescendants );
		if ( owned is not null ) return owned;
		var seen = 0;
		foreach ( var gun in Game.ActiveScene.GetAllComponents<Physgun>() )
		{
			if ( ++seen > MostGuns ) return null;
			if ( gun.Network.Owner == connection ) return gun;
		}

		return null;
	}

	/// <summary>Whether the physgun holds, pulls or hovers <paramref name="root"/> right now (its synced grab, as the host has it).</summary>
	public static bool Holds( Physgun gun, GameObject root )
	{
		if ( gun is null || root is null ) return false;
		var held = gun._state.GameObject;
		var hovered = gun._stateHovered.GameObject;
		return (held is not null && held.IsValid() && held.Root == root) || (hovered is not null && hovered.IsValid() && hovered.Root == root);
	}

	/// <summary>Whether the physgun actively holds or pulls <paramref name="root"/> (not a passive hover).</summary>
	public static bool ActivelyHolds( Physgun gun, GameObject root )
	{
		if ( gun is null || root is null ) return false;
		var held = gun._state.GameObject;
		if ( held is not null && held.IsValid() && held.Root == root ) return true;
		var hovered = gun._stateHovered;
		return hovered.Pulling && hovered.GameObject is not null && hovered.GameObject.IsValid() && hovered.GameObject.Root == root;
	}

	/// <summary>Whether a trace hit is static map geometry rather than a prop (even frozen), ghost, cage or player.</summary>
	public static bool IsMapSolid( GameObject go )
	{
		if ( go is null ) return true;
		if ( !go.IsValid() ) return false;
		if ( go.Tags.Has( "camera_entity" ) || go.Tags.Has( "noclip" ) || go.Tags.Has( JailTag ) ) return false;
		var root = go.Root;
		if ( root.Tags.Has( "camera_entity" ) || root.Tags.Has( "noclip" ) || root.Tags.Has( JailTag ) ) return false;
		if ( root.Tags.Has( "world" ) ) return true;
		if ( root.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants ) is not null ) return false;
		if ( root.Components.Get<Prop>( FindMode.EverythingInSelfAndDescendants ) is not null ) return false;
		if ( root.Components.Get<Ownable>( FindMode.EverythingInSelfAndDescendants ) is not null ) return false;
		return true;
	}

	/// <summary>
	/// Whether <paramref name="point"/> can be seen from the player's eyes, or from anywhere their third-person camera can
	/// sit (behind the eyes along their view), with none of the map's walls more than <paramref name="slack"/> units before it.
	/// </summary>
	public static bool Sees( Player player, Vector3 point, GameObject target, float slack )
	{
		var eye = player.EyeTransform;
		var controller = player.Controller;
		var reach = controller is null ? 0f : Math.Min( controller.CameraOffset.Length, MostCameraReach );
		var back = eye.Rotation.Backward;
		for ( float t = 0; t <= reach + 0.5f; t += CameraStep )
		{
			if ( Clear( player, eye.Position + back * Math.Min( t, reach ), point, target, slack ) ) return true;
		}

		return false;
	}

	/// <summary>
	/// Whether any visible part of <paramref name="root"/> (aim ray hit, closest point, body origin, bounds center or inset
	/// corners) can be seen by <paramref name="player"/> without a map wall in the way (handles props sticking out of doorways).
	/// </summary>
	public static bool SeesObject( Player player, GameObject root, Rigidbody body, float slack, float range )
	{
		if ( AimHits( player, root, range ) ) return true;
		var eye = player.EyeTransform.Position;
		if ( body is not null && body.IsValid() )
		{
			if ( Sees( player, body.FindClosestPoint( eye ), root, slack ) ) return true;
			if ( Sees( player, body.WorldPosition, root, slack ) ) return true;
		}
		else if ( Sees( player, root.WorldPosition, root, slack ) ) return true;

		var box = root.GetBounds();
		var center = box.Center;
		if ( Sees( player, center, root, slack ) ) return true;
		var half = (box.Maxs - box.Mins) * 0.45f;
		if ( half.Length <= 1f ) return false;
		for ( int i = 0; i < 8; i++ )
		{
			var corner = new Vector3(
				center.x + ((i & 1) == 0 ? -half.x : half.x),
				center.y + ((i & 2) == 0 ? -half.y : half.y),
				center.z + ((i & 4) == 0 ? -half.z : half.z) );
			if ( Sees( player, corner, root, slack ) ) return true;
		}

		return false;
	}

	/// <summary>Whether a straight ray from the player's eyes up to <paramref name="range"/> hits <paramref name="root"/> directly.</summary>
	public static bool AimHits( Player player, GameObject root, float range )
	{
		if ( player is null || root is null || !root.IsValid() || range <= 0f ) return false;
		var eye = player.EyeTransform;
		var hit = player.Scene.Trace.Ray( eye.Position, eye.Position + eye.Forward * range )
			.WithoutTags( "player", "playercontroller", "trigger", "playerclip", "ragdoll", "camera_entity", "noclip" )
			.IgnoreGameObjectHierarchy( player.GameObject.Root )
			.Run();
		return hit.Hit && hit.GameObject is not null && hit.GameObject.Root == root;
	}

	/// <summary>The first of the map's walls between the player's eyes and the point ("" when none).</summary>
	public static string Wall( Player player, Vector3 point, GameObject target )
	{
		var result = TraceWall( player, player.EyeTransform.Position, point, target );
		if ( !result.Hit ) return "";
		return result.GameObject is null ? "the world" : result.GameObject.Name;
	}

	static bool Clear( Player player, Vector3 from, Vector3 to, GameObject target, float slack )
	{
		var result = TraceWall( player, from, to, target );
		return !result.Hit || result.EndPosition.Distance( to ) <= slack;
	}

	static SceneTraceResult TraceWall( Player player, Vector3 from, Vector3 to, GameObject target )
	{
		var trace = player.Scene.Trace.Ray( from, to )
			.IgnoreDynamic()
			.WithoutTags( "player", "playercontroller", "trigger", "playerclip", "ragdoll", "camera_entity", "noclip", JailTag )
			.IgnoreGameObjectHierarchy( player.GameObject.Root );
		if ( target is not null && target.IsValid() ) trace = trace.IgnoreGameObjectHierarchy( target.Root );
		var seen = 0;
		foreach ( var hit in trace.RunAll() )
		{
			if ( ++seen > MostTraceHits ) break;
			if ( hit.Hit && IsMapSolid( hit.GameObject ) ) return hit;
		}

		return default;
	}

	/// <summary>Collects <paramref name="start"/>'s root and every root joined to it through <see cref="Rigidbody.Joints"/> (bounded BFS).</summary>
	public static void CollectConnected( GameObject start, List<GameObject> roots, HashSet<Guid> visited )
	{
		roots.Clear();
		visited.Clear();
		if ( start is null || !start.IsValid() ) return;
		var first = start.Root;
		visited.Add( first.Id );
		roots.Add( first );
		var cursor = 0;
		var bodyChecks = 0;
		var jointChecks = 0;
		while ( cursor < roots.Count && roots.Count < MostConnectedRoots )
		{
			var current = roots[cursor++];
			foreach ( var rb in current.Components.GetAll<Rigidbody>( FindMode.EverythingInSelfAndDescendants ) )
			{
				if ( ++bodyChecks > MostBodyChecks ) return;
				foreach ( var joint in rb.Joints )
				{
					if ( ++jointChecks > MostJointChecks ) return;
					AddConnected( joint.Object1, roots, visited );
					AddConnected( joint.Object2, roots, visited );
				}
			}
		}
	}

	static void AddConnected( GameObject obj, List<GameObject> roots, HashSet<Guid> visited )
	{
		if ( obj is null || !obj.IsValid() || roots.Count >= MostConnectedRoots ) return;
		var root = obj.Root;
		if ( visited.Add( root.Id ) ) roots.Add( root );
	}

	/// <summary>Whether <paramref name="a"/> and <paramref name="b"/> share a root or are linked by physics joints.</summary>
	public static bool Connected( GameObject a, GameObject b, List<GameObject> scratchRoots, HashSet<Guid> scratchVisited )
	{
		if ( a is null || b is null || !a.IsValid() || !b.IsValid() ) return false;
		var ar = a.Root;
		var br = b.Root;
		if ( ar == br ) return true;
		CollectConnected( ar, scratchRoots, scratchVisited );
		return scratchVisited.Contains( br.Id );
	}

	/// <summary>Whether a grab/carry refusal came from a host-only rule (jail cage, frozen/jailed/vanished player, driven prop, underfoot).</summary>
	public static bool HostOnlyRefusal( Connection grabber, Player player, GameObject root, bool carry, List<GameObject> scratchRoots, HashSet<Guid> scratchVisited )
	{
		if ( root is null || !root.IsValid() ) return true;
		if ( root.Tags.Has( JailTag ) || root.Components.Get<DrivenProp>() is not null || root.Components.Get<Player>() is not null ) return true;
		if ( !carry && player is not null )
		{
			var under = Underfoot( player );
			if ( under is not null && Connected( under, root, scratchRoots, scratchVisited ) ) return true;
		}

		var host = SuperuserHost.Find( root.Scene );
		return host is not null && host.State is not null && host.State.Modules.Grabbing( host.State, host.Adapter, grabber, root, carry );
	}

	/// <summary>Whether the server's rules let the player select the object with the toolgun (asked of the object, as Sandbox asks it).</summary>
	public static bool MaySelect( GameObject root, Connection player )
	{
		var ask = new IToolgunEvent.SelectEvent { User = player };
		root.RunEvent<IToolgunEvent>( x => x.OnToolgunSelect( ask ) );
		return !ask.Cancelled;
	}

	/// <summary>The root of what the player stands on (null for nothing, the world or another player).</summary>
	public static GameObject Underfoot( Player player )
	{
		var at = player.WorldPosition;
		var feet = new BBox( new Vector3( -FootRadius, -FootRadius, 0f ), new Vector3( FootRadius, FootRadius, 2f ) );
		var under = player.Scene.Trace.Box( feet, at + Vector3.Up * 4f, at + Vector3.Down * FloorDepth )
			.IgnoreGameObjectHierarchy( player.GameObject.Root )
			.WithoutTags( "trigger", "ragdoll", "player" )
			.Run();
		if ( !under.Hit || under.GameObject is null ) return null;
		var root = under.GameObject.Root;
		return root.Tags.Has( "world" ) ? null : root;
	}

	/// <summary>A short name for an object in a flag ("" for none).</summary>
	public static string Name( GameObject thing ) => thing is null ? "" : thing.Name ?? "";
}

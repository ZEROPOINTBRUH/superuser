/// <summary>
/// Ownership: what a player's tools do to props is decided by their own machine and carried out by the host. A physgun
/// launches, freezes and unfreezes whatever body the player's game names (the host only asks the object whether that
/// player may), and a toolgun names its targets in its request (Sandbox's tool event doesn't say which). Prop
/// protection refuses others' props where the player picks them, on their own machine, so a modified game can still
/// send the request. This check judges every standalone physgun ask on its own (connected welded bodies count as one
/// contraption so UnfreezeAll works in any order, while disconnected same-frame asks cannot piggyback), flags tool
/// results bound to props the player may not select (welds, ropes, no-collides, thrusters on them), and flags the
/// remover deleting such a prop. Blocking refuses the physgun act and removes what the tool made.
/// </summary>
public sealed class CAnticheatOwnershipCheck : CAnticheatPropCheck
{
	const int MostAsks = 64;
	const int MostCreated = 32;
	const int MostJoints = 8;
	const int MostOwned = 4096;
	const float ToolReach = 4096f;
	// A launch or freeze this soon after the physgun last held the object is the end of that hold
	const double HeldSeconds = 1;
	// Repeated rule-refused asks on a prop the player is actively hovering/aiming at (ignores 1-2 s prop-protection sync lag)
	const int RefusedHits = 3;
	const double RefusedWindow = 20;

	List<IPhysgunEvent.GrabEvent> _asks = new List<IPhysgunEvent.GrabEvent>();
	List<Connection> _askWho = new List<Connection>();
	List<GameObject> _askRoots = new List<GameObject>();
	List<bool> _askControlled = new List<bool>();
	List<bool> _askBlocked = new List<bool>();
	List<GameObject> _scratchRoots = new List<GameObject>();
	HashSet<Guid> _scratchVisited = new HashSet<Guid>();
	HashSet<Guid> _alreadyGone = new HashSet<Guid>();
	CAnticheatRate _aimed = new CAnticheatRate();
	CAnticheatRate _refused = new CAnticheatRate();
	Connection _toolWho;
	GameObject _toolAim;
	bool _toolAimRefused;

	public override string Id() => "ownership";
	public override string Title() => "Ownership";
	public override string Description() => "Acting on props the player can't reach or may not touch: physgun launches, freezes and unfreezes of something they neither hold nor aim at (out of reach, behind a wall, or refused by the server's rules); welds, ropes, no-collides and other tool results on props they may not select; the remover deleting such a prop. Blocking refuses the physgun act and removes what the tool made.";

	public override void Define()
	{
		Setting( "reach", "integer", "Physgun range slack (units)", "How far past the physgun's range something it acts on without holding or aiming at it may be.", 0, 2048, "512", "256", "128", false );
		Setting( "walls.slack", "integer", "Wall slack (units)", "How far behind a wall's face a prop the physgun acts on may be.", 0, 128, "48", "32", "16", true );
		Setting( "aimed", "integer", "Tool uses aimed at others' props", "Tool uses while aiming at a prop the player may not touch, in the window below, before a note for review.", 1, 50, "5", "3", "2", false );
		Setting( "aimed.window", "integer", "Aimed tool window (s)", "The time over which those tool uses are counted.", 10, 600, "60", "60", "120", true );
	}

	public override void Join( Component hook )
	{
		var props = hook as CAnticheatPropHook;
		if ( props is not null ) props.Ownership = this;
	}

	/// <summary>A physgun launch, freeze or unfreeze the player's machine asked for: judged independently per root/contraption.</summary>
	public void Acting( GameObject root, IPhysgunEvent.GrabEvent e )
	{
		var grabber = e.Grabber;
		if ( grabber is null || root is null || !Watching( grabber ) ) return;
		var gun = CAnticheatReach.PhysgunOf( grabber );
		if ( gun is null ) return;
		var player = CAnticheatReach.PlayerOf( grabber );
		var props = Hook as CAnticheatPropHook;
		var controlled = Controlled( grabber, player, gun, props, root );
		if ( controlled )
		{
			Keep( e, grabber, root, true, false );
			return;
		}

		var blocked = Remote( grabber, player, gun, root );
		if ( blocked ) e.Cancelled = true;
		Keep( e, grabber, root, false, blocked );
	}

	// Whether the player holds, hovers, recently held, or aims at this root or any prop welded to it
	bool Controlled( Connection grabber, Player player, Physgun gun, CAnticheatPropHook props, GameObject root )
	{
		if ( CAnticheatReach.Holds( gun, root ) || (props is not null && props.HeldLately( grabber, root, HeldSeconds )) ) return true;
		var held = gun._state.GameObject;
		var hovered = gun._stateHovered.GameObject;
		var heldId = held is not null && held.IsValid() ? held.Root.Id : Guid.Empty;
		var hoveredId = hovered is not null && hovered.IsValid() ? hovered.Root.Id : Guid.Empty;
		var latelyId = props is null ? Guid.Empty : props.HeldRoot( grabber, HeldSeconds );
		CAnticheatReach.CollectConnected( root, _scratchRoots, _scratchVisited );
		if ( (heldId != Guid.Empty && _scratchVisited.Contains( heldId ))
			|| (hoveredId != Guid.Empty && _scratchVisited.Contains( hoveredId ))
			|| (latelyId != Guid.Empty && _scratchVisited.Contains( latelyId )) ) return true;
		if ( player is null || _scratchRoots.Count <= 1 ) return false;
		var limit = gun.Range + (float)Number( "reach" );
		for ( int i = 0; i < _scratchRoots.Count; i++ )
			if ( CAnticheatReach.AimHits( player, _scratchRoots[i], limit ) ) return true;
		return false;
	}

	bool Remote( Connection grabber, Player player, Physgun gun, GameObject root )
	{
		if ( player is null ) return false;
		var body = root.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
		var eye = player.EyeTransform.Position;
		var point = body is null ? root.WorldPosition : body.FindClosestPoint( eye );
		var distance = eye.Distance( point );
		var limit = gun.Range + (float)Number( "reach" );
		if ( distance > limit )
		{
			var name = CAnticheatReach.Name( root );
			var facts = new CAnticheatFacts().Text( "object", name ).Add( "distance (units)", Math.Round( distance ) ).Add( "physgun range + slack (units)", Math.Round( limit ) );
			return FlagWith( grabber, $"used the physgun on {name} {Math.Round( distance )} units away without holding or aiming at it, beyond its reach of {Math.Round( limit )}", facts.Json() );
		}

		var wallSlack = (float)Number( "walls.slack" );
		if ( CAnticheatReach.SeesObject( player, root, body, wallSlack, limit ) ) return false;
		var propName = CAnticheatReach.Name( root );
		var wall = CAnticheatReach.Wall( player, point, root );
		var wallFacts = new CAnticheatFacts().Text( "object", propName ).Add( "distance (units)", Math.Round( distance ) ).Text( "wall", wall );
		return FlagWith( grabber, $"used the physgun on {propName} behind a wall ({wall}) without holding or aiming at it", wallFacts.Json() );
	}

	void Keep( IPhysgunEvent.GrabEvent e, Connection grabber, GameObject root, bool controlled, bool blocked )
	{
		if ( _asks.Count >= MostAsks ) return;
		_asks.Add( e );
		_askWho.Add( grabber );
		_askRoots.Add( root );
		_askControlled.Add( controlled );
		_askBlocked.Add( blocked );
	}

	/// <summary>
	/// Once a physics step: a standalone physgun ask refused by the server's rules is excused only when welded to an allowed
	/// ask in that step or from a host-only rule; unrelated same-frame asks cannot shield each other.
	/// </summary>
	public void Settle()
	{
		if ( _asks.Count == 0 ) return;
		try
		{
			for ( int i = 0; i < _asks.Count; i++ )
			{
				if ( _askBlocked[i] || !_asks[i].Cancelled ) continue;
				SettleRefused( i );
			}
		}
		finally
		{
			ClearTransient();
		}
	}

	void SettleRefused( int i )
	{
		var who = _askWho[i];
		var root = _askRoots[i];
		if ( root is null || !root.IsValid() || !Watching( who ) ) return;
		var player = CAnticheatReach.PlayerOf( who );
		if ( player is null || CAnticheatReach.HostOnlyRefusal( who, player, root, false, _scratchRoots, _scratchVisited ) ) return;
		if ( HasConnectedAllowed( who.Id, root ) ) return;
		var batched = HasDisconnectedAsk( who.Id, root );
		var gun = CAnticheatReach.PhysgunOf( who );
		var limit = (gun is null ? 4096f : gun.Range) + (float)Number( "reach" );
		// A player actively hovering/aiming at a single prop may hit 1-2 s prop-protection sync lag; require repetition then
		if ( !batched && (_askControlled[i] || CAnticheatReach.AimHits( player, root, limit )) )
		{
			var count = _refused.Hit( who.Id.ToString(), RealTime.Now, RefusedWindow );
			if ( count < RefusedHits ) return;
		}

		var name = CAnticheatReach.Name( root );
		FlagWith( who, $"used the physgun on {name}, which the server's rules don't let them touch", new CAnticheatFacts().Text( "object", name ).Json() );
	}

	bool HasConnectedAllowed( Guid whoId, GameObject root )
	{
		CAnticheatReach.CollectConnected( root, _scratchRoots, _scratchVisited );
		for ( int j = 0; j < _asks.Count; j++ )
		{
			if ( _askWho[j].Id != whoId || _askBlocked[j] || _asks[j].Cancelled ) continue;
			var other = _askRoots[j];
			if ( other is not null && other.IsValid() && _scratchVisited.Contains( other.Root.Id ) ) return true;
		}

		return false;
	}

	// True if the same player also sent a standalone ask on a completely disconnected root in the same step
	bool HasDisconnectedAsk( Guid whoId, GameObject root )
	{
		CAnticheatReach.CollectConnected( root, _scratchRoots, _scratchVisited );
		for ( int j = 0; j < _asks.Count; j++ )
		{
			if ( _askWho[j].Id != whoId ) continue;
			var other = _askRoots[j];
			if ( other is not null && other.IsValid() && !_scratchVisited.Contains( other.Root.Id ) ) return true;
		}

		return false;
	}

	public override void ClearTransient()
	{
		if ( _asks.Count == 0 ) return;
		_asks.Clear();
		_askWho.Clear();
		_askRoots.Clear();
		_askControlled.Clear();
		_askBlocked.Clear();
	}

	/// <summary>A tool action starts on the host (inside the player's request): what the player aims at, as the host sees it.</summary>
	public void Tooling( IToolActionEvents.ActionData e )
	{
		_toolWho = null;
		_toolAim = null;
		_toolAimRefused = false;
		_alreadyGone.Clear();
		var who = e.Player;
		var player = CAnticheatReach.PlayerOf( who );
		if ( player is null || !Watching( who ) ) return;
		_toolWho = who;
		if ( e.Tool is RemoverTool ) NoteDestroyed( player.Scene );
		var eye = player.EyeTransform;
		var hit = player.Scene.Trace.Ray( eye.Position, eye.Position + eye.Forward * ToolReach )
			.IgnoreGameObjectHierarchy( player.GameObject.Root )
			.WithoutTags( "player", "trigger", "constraint", "collision" )
			.Run();
		if ( !hit.Hit || hit.GameObject is null ) return;
		var root = hit.GameObject.Root;
		if ( root.Tags.Has( "world" ) || root.Tags.Has( "superuser_jail" ) || root.Components.Get<Player>() is not null ) return;
		_toolAim = root;
		_toolAimRefused = !CAnticheatReach.MaySelect( root, who );
		if ( !_toolAimRefused ) return;
		var window = Number( "aimed.window" );
		var count = _aimed.Hit( who.Id.ToString(), RealTime.Now, window );
		if ( count < Number( "aimed" ) ) return;
		var tool = e.Tool is null ? "toolgun" : e.Tool.Name;
		var facts = new CAnticheatFacts().Text( "tool", tool ).Text( "aimed at", CAnticheatReach.Name( root ) ).Add( "uses", count ).Add( "in (s)", window );
		Note( who, $"used the {tool} {count} times in {window} s while aiming at props the server's rules don't let them touch", facts.Json() );
	}

	/// <summary>A tool action finished: what it made must not be bound to props the player may not select, and the remover must not have deleted one.</summary>
	public void Tooled( IToolActionEvents.PostActionData e )
	{
		var who = e.Player;
		var aim = _toolAim;
		var aimRefused = _toolAimRefused;
		var started = _toolWho is not null && who is not null && _toolWho.Id == who.Id;
		_toolWho = null;
		_toolAim = null;
		_toolAimRefused = false;
		if ( !started || !Watching( who ) ) return;
		var tool = e.Tool is null ? "toolgun" : e.Tool.Name;
		var created = e.CreatedObjects;
		var refused = created is null ? null : BoundRefused( created, who );
		if ( refused is not null )
		{
			var name = CAnticheatReach.Name( refused );
			var facts = new CAnticheatFacts().Text( "tool", tool ).Text( "object", name ).Add( "objects made", created.Count );
			if ( !FlagWith( who, $"used the {tool} on {name}, which the server's rules don't let them touch", facts.Json() ) ) return;
			for ( int i = 0; i < created.Count && i < MostCreated; i++ )
				if ( created[i] is not null && created[i].IsValid() ) created[i].Destroy();
			return;
		}

		if ( !(e.Tool is RemoverTool) ) return;
		var target = aimRefused && aim is not null && aim.IsDestroyed ? aim : NewlyRemoved( who );
		_alreadyGone.Clear();
		if ( target is null ) return;
		var removed = CAnticheatReach.Name( target );
		FlagWith( who, $"removed {removed} with the remover, which the server's rules don't let them touch", new CAnticheatFacts().Text( "object", removed ).Json() );
	}

	void NoteDestroyed( Scene scene )
	{
		var seen = 0;
		foreach ( var own in scene.GetAllComponents<Ownable>() )
		{
			if ( ++seen > MostOwned ) return;
			var root = own.GameObject.Root;
			if ( root.IsDestroyed ) _alreadyGone.Add( root.Id );
		}
	}

	GameObject NewlyRemoved( Connection who )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return null;
		var seen = 0;
		foreach ( var own in scene.GetAllComponents<Ownable>() )
		{
			if ( ++seen > MostOwned ) return null;
			var root = own.GameObject.Root;
			if ( !root.IsDestroyed || _alreadyGone.Contains( root.Id ) ) continue;
			if ( !root.Tags.Has( "world" ) && root.Components.Get<Player>() is null && !CAnticheatReach.MaySelect( root, who ) ) return root;
		}

		return null;
	}

	// The first prop a tool's results are bound to (parented to, jointed to, or no-collided with) that the player may not select
	GameObject BoundRefused( List<GameObject> created, Connection who )
	{
		for ( int i = 0; i < created.Count && i < MostCreated; i++ )
		{
			var made = created[i];
			if ( made is null || !made.IsValid() ) continue;
			if ( made.Root != made && Refuses( made.Root, created, who ) ) return made.Root;
			var joints = 0;
			foreach ( var joint in made.Components.GetAll<Joint>( FindMode.EverythingInSelfAndDescendants ) )
			{
				if ( ++joints > MostJoints ) break;
				var other = joint.Body;
				if ( other is not null && other.IsValid() && Refuses( other.Root, created, who ) ) return other.Root;
			}

			var filters = 0;
			foreach ( var filter in made.Components.GetAll<PhysicsFilter>( FindMode.EverythingInSelfAndDescendants ) )
			{
				if ( ++filters > MostJoints ) break;
				var other = filter.Body;
				if ( other is not null && other.IsValid() && Refuses( other.Root, created, who ) ) return other.Root;
			}
		}

		return null;
	}

	bool Refuses( GameObject root, List<GameObject> created, Connection who )
	{
		if ( root.Tags.Has( "world" ) || root.Components.Get<Player>() is not null ) return false;
		for ( int i = 0; i < created.Count && i < MostCreated; i++ )
			if ( created[i] == root ) return false;
		return !CAnticheatReach.MaySelect( root, who );
	}

	public override void OnLeave( Connection player )
	{
		var id = player.Id.ToString();
		_aimed.Forget( id );
		_refused.Forget( id );
		var props = Hook as CAnticheatPropHook;
		if ( props is not null ) props.Forget( player );
	}
}

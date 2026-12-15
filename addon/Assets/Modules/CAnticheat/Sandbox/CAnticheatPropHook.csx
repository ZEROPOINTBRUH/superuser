/// <summary>
/// The prop checks' listener on CAnticheat's host-only object, made by the first prop check that runs and gone when
/// CAnticheat stops. Puts a <see cref="CAnticheatPropWatch"/> on the root of every physics object (those already in the
/// scene a few at a time, then each one spawned or made by a tool), hands what the watches hear and Sandbox's tool
/// events to the checks, and lets the checks settle what they noted once every physics step. Stops doing work and clears
/// transient state whenever CAnticheat or its prop checks are turned off.
/// </summary>
public sealed class CAnticheatPropHook : Component, Global.ISpawnEvents, IToolActionEvents
{
	const int MostRoots = 4096;
	const int MostBodies = 16384;
	const int AttachPerStep = 256;
	const int MostSpawned = 512;
	const double RescanSeconds = 10;
	const double FaultSeconds = 10;
	const int MostHolders = 256;

	// One body per root (a field of a component can't name GameObject: it reads as the component's own property)
	List<Rigidbody> _bodies = new List<Rigidbody>();
	HashSet<Guid> _seen = new HashSet<Guid>();
	int _next;
	double _scannedAt = -100;
	double _steppedAt = -100;
	double _faultedAt = -100;
	// What each player's physgun last held, and when (connection id → root id, host clock)
	Dictionary<Guid, Guid> _heldRoot = new Dictionary<Guid, Guid>();
	Dictionary<Guid, double> _heldAt = new Dictionary<Guid, double>();

	public CAnticheatGrabCheck Grab { get; set; }
	public CAnticheatThrowCheck Throw { get; set; }
	public CAnticheatOwnershipCheck Ownership { get; set; }
	static bool IsOn( CAnticheatPropCheck check )
	{
		if ( check is null ) return false;
		var module = check.Runtime as CAnticheatModule;
		return module is not null && module.Config.On && module.Config.CheckOn( check.Id() );
	}

	bool AnyOn() => IsOn( Grab ) || IsOn( Throw ) || IsOn( Ownership );

	/// <summary>From the prop checks' ticks (once a tick whichever asks): watches a few more of the physics objects in the scene.</summary>
	public void Step()
	{
		if ( !AnyOn() ) return;
		var now = RealTime.Now;
		if ( now - _steppedAt < 0.05 ) return;
		_steppedAt = now;
		if ( _next >= _bodies.Count && now - _scannedAt >= RescanSeconds )
		{
			_scannedAt = now;
			Scan();
		}

		var end = Math.Min( _bodies.Count, _next + AttachPerStep );
		for ( ; _next < end; _next++ )
			if ( _bodies[_next] is not null && _bodies[_next].IsValid() ) CAnticheatPropWatch.Attach( _bodies[_next].GameObject, this );
	}

	// The roots of the scene's physics bodies, looked up again every few seconds (map props, ragdolls, what tools made)
	void Scan()
	{
		_bodies.Clear();
		_seen.Clear();
		_next = 0;
		var walked = 0;
		foreach ( var body in Scene.GetAllComponents<Rigidbody>() )
		{
			if ( ++walked > MostBodies || _bodies.Count >= MostRoots ) break;
			if ( _seen.Add( body.GameObject.Root.Id ) ) _bodies.Add( body );
		}
	}

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
	}

	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( !AnyOn() || e is null || e.Objects is null ) return;
		var n = 0;
		foreach ( var go in e.Objects )
		{
			if ( ++n > MostSpawned ) return;
			CAnticheatPropWatch.Attach( go, this );
		}
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		var check = Ownership;
		if ( !IsOn( check ) || e is null || e.Cancelled ) return;
		try
		{
			check.Tooling( e );
		}
		catch ( Exception ex )
		{
			Fault( check, ex );
		}
	}

	public void OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( !AnyOn() || e is null ) return;
		if ( e.CreatedObjects is not null )
		{
			for ( int i = 0; i < e.CreatedObjects.Count && i < MostSpawned; i++ ) CAnticheatPropWatch.Attach( e.CreatedObjects[i], this );
		}

		var check = Ownership;
		if ( !IsOn( check ) ) return;
		try
		{
			check.Tooled( e );
		}
		catch ( Exception ex )
		{
			Fault( check, ex );
		}
	}

	/// <summary>A watch heard Sandbox ask whether a player's physgun may act on its object (<see cref="CAnticheatPropWatch"/>).</summary>
	public void PhysgunAsked( GameObject root, IPhysgunEvent.GrabEvent e )
	{
		if ( !AnyOn() ) return;
		// In a physics step it is the host checking a hold before moving it; outside one, a launch, freeze or unfreeze
		// the player's machine asked for
		var holding = Scene.IsFixedUpdate;
		if ( holding && IsOn( Ownership ) && e.Grabber is not null && (_heldRoot.Count < MostHolders || _heldRoot.ContainsKey( e.Grabber.Id )) )
		{
			_heldRoot[e.Grabber.Id] = root.Id;
			_heldAt[e.Grabber.Id] = RealTime.Now;
		}

		CAnticheatCheck current = null;
		try
		{
			current = Grab;
			if ( holding && IsOn( Grab ) ) Grab.Holding( root, e );
			if ( holding ) return;
			current = Ownership;
			if ( IsOn( Ownership ) ) Ownership.Acting( root, e );
			current = Throw;
			if ( IsOn( Throw ) ) Throw.Launching( root, e );
		}
		catch ( Exception ex )
		{
			Fault( current, ex );
		}
	}

	/// <summary>The root id the player's physgun held in the last <paramref name="seconds"/>, or <see cref="Guid.Empty"/>.</summary>
	public Guid HeldRoot( Connection player, double seconds )
	{
		var id = player.Id;
		return _heldRoot.ContainsKey( id ) && RealTime.Now - _heldAt[id] <= seconds ? _heldRoot[id] : Guid.Empty;
	}

	/// <summary>
	/// Whether the player's physgun held <paramref name="root"/> in the last <paramref name="seconds"/> (the host checks a
	/// hold every physics step), so a launch or freeze that reaches the host before the grab's end still counts as held.
	/// </summary>
	public bool HeldLately( Connection player, GameObject root, double seconds ) => HeldRoot( player, seconds ) == root.Id;

	/// <summary>The player left: forget their physgun's last hold.</summary>
	public void Forget( Connection player )
	{
		_heldRoot.Remove( player.Id );
		_heldAt.Remove( player.Id );
	}

	/// <summary>A watch heard the host check a hand pickup before moving the object for the player.</summary>
	public void CarryAsked( GameObject root, PlayerCarryEvent e )
	{
		var check = Grab;
		if ( !IsOn( check ) ) return;
		try
		{
			check.Carrying( root, e );
		}
		catch ( Exception ex )
		{
			Fault( check, ex );
		}
	}

	/// <summary>A watch heard a hand throw its object (before the throw's push lands).</summary>
	public void Thrown( GameObject root, Player player )
	{
		var check = Throw;
		if ( !IsOn( check ) ) return;
		try
		{
			check.Thrown( root, player );
		}
		catch ( Exception ex )
		{
			Fault( check, ex );
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( !AnyOn() )
		{
			ClearWhenOff();
			return;
		}

		CAnticheatCheck current = null;
		try
		{
			current = Throw;
			if ( IsOn( Throw ) ) Throw.Settle();
			else if ( Throw is not null ) Throw.ClearTransient();
			current = Grab;
			if ( IsOn( Grab ) ) Grab.Settle();
			else if ( Grab is not null ) Grab.ClearTransient();
			current = Ownership;
			if ( IsOn( Ownership ) ) Ownership.Settle();
			else if ( Ownership is not null ) Ownership.ClearTransient();
		}
		catch ( Exception ex )
		{
			Fault( current, ex );
		}
	}

	void ClearWhenOff()
	{
		if ( _bodies.Count > 0 ) _bodies.Clear();
		if ( _seen.Count > 0 ) _seen.Clear();
		_next = 0;
		if ( _heldRoot.Count > 0 )
		{
			_heldRoot.Clear();
			_heldAt.Clear();
		}

		if ( Throw is not null ) Throw.ClearTransient();
		if ( Grab is not null ) Grab.ClearTransient();
		if ( Ownership is not null ) Ownership.ClearTransient();
	}

	void Fault( CAnticheatCheck check, Exception e )
	{
		if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
		_faultedAt = RealTime.Now;
		Log.Warning( $"CAnticheat: the check {(check is null ? "?" : check.Id())} failed on a prop: {e.Message}" );
	}
}

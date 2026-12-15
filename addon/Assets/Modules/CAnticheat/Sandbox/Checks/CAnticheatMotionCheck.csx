/// <summary>
/// Shared base of the Sandbox movement checks (teleport, speed, fly, fake lag, air jump); not a check itself (no id).
/// Looks at a few players each tick, tells its check when a player can move in ways walking can't, and why:
/// seated or driving (the host moves them), held by a physgun or shoved by a moving, thrown or fast dynamic prop
/// someone else moved, thrown by an explosion (a blast nearby whose knockback shows in their movement, god mode or
/// not) or hit by a prop or vehicle, put back by CAnticheat (kept in the player's history, so every movement check
/// sees them), or a new body (respawn). A player another module moved on purpose (a staff bring, goto, slap:
/// <see cref="CAnticheatCheck.OnMoved"/>) is noted, so a jump right after it is forgiven for them alone.
/// </summary>
public class CAnticheatMotionCheck : CAnticheatCheck
{
	const int MostPlayers = 256;
	const double LaunchSeconds = 5;
	const double NoclipGraceSeconds = 2.5;
	const double SeatSeconds = 1.5;
	const double HeldSeconds = 2;
	const double ThrownSeconds = 5;
	// A map push trigger this close to a player may throw them
	const float ShoveReach = 64f;
	// A prop someone else holds shoves a player only when it touches their body (this close) while moving this fast
	const float ContactReach = 16f;
	// A thrown prop sweeps across network interpolation: forgive when its step path passes this close to a player
	const float ThrowContactReach = 96f;
	const float FastPropReach = 112f;
	const float ShoveSpeed = 40f;
	const float FastPropSpeed = 120f;
	const float BodyRadius = 16f;
	const float BodyHeight = 72f;
	const int MostHeld = 64;
	const int MostNearby = 32;
	// A blast's reach is its radius (at most MostBlastReach: Sandbox's default dynamite radius; a client may set 4096)
	// and this much more (bodies are big, knockback spreads)
	const float BlastMargin = 64f;
	const float MostBlastReach = 1024f;
	const double PushSeconds = 5;
	// Public properties with private setters, made on first use: Breen refuses a base method writing a private field of a
	// derived instance, and base field initializers (see CAnticheatCheck). Its helpers are public too: Breen refuses a base
	// method calling the base's non-public ones with an object argument on a derived instance ("Call 'Held' is unavailable").

	/// <summary>The players this tick (reused).</summary>
	public List<Player> Players { get; private set; }

	/// <summary>The roots every physgun holds or pulls this tick.</summary>
	public HashSet<Guid> HeldRoots { get; private set; }

	/// <summary>The bounds of each held root moving this tick, and who holds it (same order).</summary>
	public List<BBox> HeldBounds { get; private set; }
	public List<Connection> HeldBy { get; private set; }

	/// <summary>Where each held root was at the last tick, and when that was (to tell a moving prop).</summary>
	public Dictionary<Guid, Vector3> HeldWas { get; private set; }
	public double HeldAt { get; private set; }

	/// <summary>The bounds of the map's push triggers (jump pads) this tick: whoever is in one is pushed by the map.</summary>
	public List<BBox> Pushes { get; private set; }
	public double PushesAt { get; private set; }

	/// <summary>Each player's body (connection id → object id), to tell a respawn.</summary>
	public Dictionary<Guid, Guid> Bodies { get; private set; }

	/// <summary>Until when each player is excused by this check's own look (seats, physgun holds).</summary>
	public Dictionary<Guid, double> ExcusedUntil { get; private set; }

	/// <summary>The next player to look at.</summary>
	public int Cursor { get; private set; }

	/// <summary>When another module last moved each player on purpose (host clock).</summary>
	public Dictionary<Guid, double> MovedAt { get; private set; }

	/// <summary>The component on CAnticheat's object that hears Sandbox's explosions (one, shared by the movement checks).</summary>
	public Component BlastHook { get; private set; }

	/// <summary>Recently physgun-held or carried props watched across physics steps so thrown prop launches excuse the victim.</summary>
	public List<GameObject> ThrownRoots { get; private set; }
	public List<Connection> ThrownBy { get; private set; }
	public List<double> ThrownUntil { get; private set; }
	public List<Vector3> ThrownWas { get; private set; }
	public List<float> ThrownSpeed { get; private set; }
	public double ThrownAt { get; private set; }
	public int PropStep { get; private set; }

	public virtual void Ready()
	{
		if ( Players is null )
		{
			Players = new List<Player>();
			HeldRoots = new HashSet<Guid>();
			HeldBounds = new List<BBox>();
			HeldBy = new List<Connection>();
			HeldWas = new Dictionary<Guid, Vector3>();
			Pushes = new List<BBox>();
			MovedAt = new Dictionary<Guid, double>();
			Bodies = new Dictionary<Guid, Guid>();
			ExcusedUntil = new Dictionary<Guid, double>();
		}

		if ( ThrownRoots is null )
		{
			ThrownRoots = new List<GameObject>();
			ThrownBy = new List<Connection>();
			ThrownUntil = new List<double>();
			ThrownWas = new List<Vector3>();
			ThrownSpeed = new List<float>();
		}
	}
	/// <summary>
	/// One look at a player: <paramref name="body"/> is their Player's object; <paramref name="excused"/> when they may
	/// move in ways walking can't (see the class), <paramref name="fresh"/> on the first look at a new body.
	/// </summary>
	public virtual void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
	}

	/// <summary>Whether another module moved this player on purpose in the last <paramref name="seconds"/>.</summary>
	public virtual bool MovedLately( Guid id, double now, double seconds ) => MovedAt is not null && MovedAt.ContainsKey( id ) && now - MovedAt[id] <= seconds;

	public override void OnTick( int budget )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		var now = RealTime.Now;
		Ready();
		Hook();
		Players.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( Players.Count >= MostPlayers ) break;
			Players.Add( player );
		}

		if ( Players.Count == 0 ) return;
		Held( scene );
		for ( int n = 0; n < budget && n < Players.Count; n++ )
		{
			Cursor = (Cursor + 1) % Players.Count;
			var player = Players[Cursor];
			var owner = player.Network.Owner;
			if ( owner is null || owner.IsHost || !Watching( owner ) ) continue;
			var body = player.GameObject;
			var id = owner.Id;
			var bodyId = body.Id;
			var fresh = !Bodies.ContainsKey( id ) || Bodies[id] != bodyId;
			Bodies[id] = bodyId;
			Look( owner, body, now, Excused( id, owner, player, now ), fresh );
		}
	}

	// The roots every physgun holds or pulls right now, and the bounds and holders of those moving (once a tick, not
	// once a player)
	public virtual void Held( Scene scene )
	{
		HeldRoots.Clear();
		HeldBounds.Clear();
		HeldBy.Clear();
		var now = RealTime.Now;
		var dt = now - HeldAt;
		HeldAt = now;
		if ( HeldWas.Count >= MostHeld * 4 ) HeldWas.Clear();
		foreach ( var gun in scene.GetAllComponents<Physgun>() )
		{
			var state = gun._state;
			if ( !(state.Active || state.Pulling) || state.GameObject is null || !state.GameObject.IsValid() ) continue;
			var root = state.GameObject.Root;
			var rootId = root.Id;
			HeldRoots.Add( rootId );
			var position = root.WorldPosition;
			var moving = HeldWas.ContainsKey( rootId ) && dt > 0 && dt < 1 && (position - HeldWas[rootId]).Length / dt >= ShoveSpeed;
			HeldWas[rootId] = position;
			if ( !moving || HeldBounds.Count >= MostHeld ) continue;
			HeldBounds.Add( root.GetBounds() );
			HeldBy.Add( gun.Network.Owner );
		}

		// Map triggers seldom change: looked up again every few seconds (bounds are slow to work out)
		if ( now - PushesAt < PushSeconds ) return;
		PushesAt = now;
		Pushes.Clear();
		foreach ( var push in scene.GetAllComponents<TriggerPush>() )
		{
			if ( Pushes.Count >= MostHeld ) break;
			Pushes.Add( push.GameObject.GetBounds() );
		}
	}

	/// <summary>Whether the player is in one of the map's push triggers (a jump pad throws them up).</summary>
	public virtual bool Pushed( Vector3 at )
	{
		var middle = at + Vector3.Up * 36f;
		for ( int i = 0; i < Pushes.Count; i++ )
			if ( Pushes[i].ClosestPoint( middle ).Distance( middle ) <= ShoveReach ) return true;
		return false;
	}

	/// <summary>Whether a moving prop someone else holds, or a fast dynamic prop nearby, shoves the player's body.</summary>
	public virtual bool Shoved( Connection owner, GameObject body, Vector3 at )
	{
		var middle = at + Vector3.Up * (BodyHeight / 2);
		for ( int i = 0; i < HeldBounds.Count; i++ )
		{
			if ( HeldBy[i] == owner ) continue;
			var touch = HeldBounds[i].ClosestPoint( middle );
			if ( CAnticheatHistory.BodyGap( at.x, at.y, at.z, touch.x, touch.y, touch.z, BodyRadius, BodyHeight ) <= ContactReach ) return true;
		}

		return FastPropNearby( owner, body, middle );
	}

	/// <summary>Whether a fast-moving dynamic prop the player doesn't own or hold is right next to them.</summary>
	public virtual bool FastPropNearby( Connection owner, GameObject body, Vector3 middle )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return false;
		var bodyRoot = body.Root;
		var seen = 0;
		foreach ( var go in scene.FindInPhysics( new Sphere( middle, FastPropReach ) ) )
		{
			if ( ++seen > MostNearby ) break;
			if ( go is null || !go.IsValid() ) continue;
			var root = go.Root;
			if ( root == bodyRoot || root.Components.Get<Player>() is not null ) continue;
			if ( HeldByPlayer( owner, root ) ) continue;
			var rb = go.Components.GetInAncestorsOrSelf<Rigidbody>();
			if ( rb is null || !rb.MotionEnabled ) continue;
			var speed = rb.Velocity.Length;
			var thrown = DamageBlame.GetThrownVelocity( root );
			if ( thrown.HasValue ) speed = Math.Max( speed, thrown.Value.Length );
			if ( speed >= FastPropSpeed ) return true;
		}

		return false;
	}

	/// <summary>Whether <paramref name="owner"/> is currently holding <paramref name="root"/> with their physgun or hands.</summary>
	public virtual bool HeldByPlayer( Connection owner, GameObject root )
	{
		var rootId = root.Id;
		if ( HeldRoots.Contains( rootId ) )
		{
			var gun = CAnticheatReach.PhysgunOf( owner );
			if ( gun is not null && CAnticheatReach.ActivelyHolds( gun, root ) ) return true;
		}

		var player = Player.FindForConnection( owner );
		var carry = player is null ? null : player.Components.Get<PlayerCarry>();
		return carry is not null && carry.Held is not null && carry.Held.IsValid() && carry.Held.Root.Id == rootId;
	}

	/// <summary>
	/// Once a physics step on the host (<see cref="CAnticheatBlastHook"/>): keeps watching props held by a physgun or
	/// hand for <see cref="ThrownSeconds"/> after release and excuses any other player their swept path touches while
	/// moving fast, even when the shove deals no impact damage.
	/// </summary>
	public virtual void StepProps()
	{
		Ready();
		var module = Runtime as CAnticheatModule;
		var scene = Game.ActiveScene;
		if ( module is null || module.Config is null || !module.Config.On || scene is null )
		{
			ClearThrown();
			return;
		}

		var now = RealTime.Now;
		var dt = now - ThrownAt;
		ThrownAt = now;
		if ( dt <= 0 || dt > 1 ) dt = 0.0;
		CollectHeldProps( scene, now );
		var sweep = ThrownRoots.Count > 0;
		PropStep++;
		var scan = (PropStep & 1) == 0;
		if ( !sweep && !scan ) return;
		GatherWatched( scene );
		if ( sweep ) SweepThrownProps( scene, now, dt );
		if ( scan ) ScanFastProps( now );
	}

	public virtual void ClearThrown()
	{
		if ( ThrownRoots.Count == 0 ) return;
		ThrownRoots.Clear();
		ThrownBy.Clear();
		ThrownUntil.Clear();
		ThrownWas.Clear();
		ThrownSpeed.Clear();
	}

	public virtual void CollectHeldProps( Scene scene, double now )
	{
		var until = now + ThrownSeconds;
		var seen = 0;
		foreach ( var gun in scene.GetAllComponents<Physgun>() )
		{
			if ( ++seen > MostPlayers ) break;
			if ( gun is null || !gun.IsValid() || gun.Network is null ) continue;
			var state = gun._state;
			if ( (state.Active || state.Pulling) && state.GameObject is not null && state.GameObject.IsValid() && state.GameObject.Root is not null )
				TrackProp( state.GameObject.Root, gun.Network.Owner, until );
		}

		seen = 0;
		foreach ( var carry in scene.GetAllComponents<PlayerCarry>() )
		{
			if ( ++seen > MostPlayers ) break;
			if ( carry is null || !carry.IsValid() || carry.Network is null ) continue;
			if ( carry.Held is not null && carry.Held.IsValid() && carry.Held.Root is not null )
				TrackProp( carry.Held.Root, carry.Network.Owner, until );
		}
	}

	public virtual void TrackProp( GameObject root, Connection by, double until )
	{
		if ( root.Components.Get<Player>() is not null ) return;
		for ( int i = 0; i < ThrownRoots.Count; i++ )
		{
			if ( ThrownRoots[i] != root ) continue;
			ThrownBy[i] = by;
			ThrownUntil[i] = until;
			return;
		}

		if ( ThrownRoots.Count >= MostHeld ) return;
		ThrownRoots.Add( root );
		ThrownBy.Add( by );
		ThrownUntil.Add( until );
		ThrownWas.Add( root.WorldPosition );
		ThrownSpeed.Add( 0f );
	}

	public virtual void GatherWatched( Scene scene )
	{
		Players.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( Players.Count >= MostPlayers ) break;
			var owner = player.Network.Owner;
			if ( owner is not null && !owner.IsHost && Watching( owner ) ) Players.Add( player );
		}
	}

	public virtual void ScanFastProps( double now )
	{
		for ( int p = 0; p < Players.Count; p++ )
		{
			var player = Players[p];
			var owner = player.Network.Owner;
			if ( owner is null ) continue;
			var middle = player.WorldPosition + Vector3.Up * (BodyHeight / 2);
			if ( !FastPropNearby( owner, player.GameObject, middle ) ) continue;
			var history = History( owner ) as CAnticheatHistory;
			if ( history is not null ) history.Excuse( now + LaunchSeconds );
		}
	}

	public virtual void SweepThrownProps( Scene scene, double now, double dt )
	{
		for ( int i = ThrownRoots.Count - 1; i >= 0; i-- )
		{
			var root = ThrownRoots[i];
			if ( root is null || !root.IsValid() || root.IsDestroyed || now > ThrownUntil[i] )
			{
				DropProp( i );
				continue;
			}

			var pos = root.WorldPosition;
			var prev = ThrownWas[i];
			ThrownWas[i] = pos;
			var speed = PropSpeed( root, pos, prev, dt );
			var impact = Math.Max( speed, ThrownSpeed[i] );
			ThrownSpeed[i] = speed;
			if ( impact < ShoveSpeed || Players.Count == 0 ) continue;
			ExcuseNearProp( root, ThrownBy[i], prev - pos, now );
		}
	}

	public virtual float PropSpeed( GameObject root, Vector3 pos, Vector3 prev, double dt )
	{
		var rb = root.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
		var speed = rb is null ? 0f : rb.Velocity.Length;
		if ( dt > 0 ) speed = Math.Max( speed, (pos - prev).Length / (float)dt );
		var thrown = DamageBlame.GetThrownVelocity( root );
		if ( thrown.HasValue ) speed = Math.Max( speed, thrown.Value.Length );
		return speed;
	}

	public virtual void ExcuseNearProp( GameObject root, Connection by, Vector3 delta, double now )
	{
		var bounds = root.GetBounds();
		var swept = new BBox( Vector3.Min( bounds.Mins, bounds.Mins + delta ), Vector3.Max( bounds.Maxs, bounds.Maxs + delta ) );
		for ( int p = 0; p < Players.Count; p++ )
		{
			var owner = Players[p].Network.Owner;
			if ( owner is null || owner == by ) continue;
			var at = Players[p].WorldPosition;
			var middle = at + Vector3.Up * (BodyHeight / 2);
			var touch = swept.ClosestPoint( middle );
			if ( CAnticheatHistory.BodyGap( at.x, at.y, at.z, touch.x, touch.y, touch.z, BodyRadius, BodyHeight ) > ThrowContactReach ) continue;
			var history = History( owner ) as CAnticheatHistory;
			if ( history is not null ) history.Excuse( now + LaunchSeconds );
		}
	}

	public virtual void DropProp( int index )
	{
		var last = ThrownRoots.Count - 1;
		if ( index != last )
		{
			ThrownRoots[index] = ThrownRoots[last];
			ThrownBy[index] = ThrownBy[last];
			ThrownUntil[index] = ThrownUntil[last];
			ThrownWas[index] = ThrownWas[last];
			ThrownSpeed[index] = ThrownSpeed[last];
		}

		ThrownRoots.RemoveAt( last );
		ThrownBy.RemoveAt( last );
		ThrownUntil.RemoveAt( last );
		ThrownWas.RemoveAt( last );
		ThrownSpeed.RemoveAt( last );
	}
	/// <summary>Puts the one explosion listener on CAnticheat's object, if no movement check did yet.</summary>
	public virtual void Hook()
	{
		if ( BlastHook is not null && BlastHook.IsValid() ) return;
		var home = Home();
		if ( home is null ) return;
		var hook = home.Components.Get<CAnticheatBlastHook>();
		if ( hook is null )
		{
			hook = home.Components.Create<CAnticheatBlastHook>();
			hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		}

		if ( hook.Check is null ) hook.Check = this;
		BlastHook = hook;
	}

	/// <summary>
	/// A blast Sandbox set off: every player within its reach (capped) is noted, and excused only once their movement
	/// shows its knockback (<see cref="CAnticheatHistory.Thrown"/>), god mode or not.
	/// </summary>
	public virtual void Blast( Vector3 at, float radius )
	{
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		var reach = Math.Min( Math.Max( 0f, radius ), MostBlastReach ) + BlastMargin;
		var now = RealTime.Now;
		var seen = 0;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( ++seen > MostPlayers ) return;
			var owner = player.Network.Owner;
			if ( owner is null || (player.WorldPosition + Vector3.Up * 36f).Distance( at ) > reach ) continue;
			var history = History( owner ) as CAnticheatHistory;
			if ( history is not null ) history.Blasted( now, at.x, at.y, at.z );
		}
	}

	public virtual bool Excused( Guid id, Connection owner, Player player, double now )
	{
		// Seated: Sandbox parents a sitting player to the seat, so their body is no longer a root object
		var seated = player.GameObject.Root != player.GameObject || (player.Driving is not null && player.Driving.IsValid() && player.Driving.Components.Get<DrivenProp>() is not null);
		var at = player.WorldPosition;
		var shoved = Shoved( owner, player.GameObject, at );
		var noclip = NoclipAllowed( player.GameObject );
		var held = HeldRoots.Contains( player.GameObject.Root.Id ) || shoved || Pushed( at );
		if ( seated ) Excuse( id, now + SeatSeconds );
		if ( held ) Excuse( id, now + HeldSeconds );
		if ( noclip ) Excuse( id, now + NoclipGraceSeconds );
		var history = History( owner ) as CAnticheatHistory;
		if ( shoved && history is not null ) history.Excuse( now + LaunchSeconds );
		else if ( noclip && history is not null ) history.Excuse( now + NoclipGraceSeconds );
		if ( history is not null ) history.Thrown( now, LaunchSeconds );
		var shared = history is not null && now < history.ExcusedUntil;
		return seated || held || shared || (ExcusedUntil.ContainsKey( id ) && now < ExcusedUntil[id]);
	}
	public virtual void Excuse( Guid id, double until )
	{
		Ready();
		if ( !ExcusedUntil.ContainsKey( id ) || ExcusedUntil[id] < until ) ExcusedUntil[id] = until;
	}

	/// <summary>Whether the player may fly through walls right now: noclip on, and Sandbox allows them noclip.</summary>
	public virtual bool NoclipAllowed( GameObject body )
	{
		var player = body.Components.Get<Player>();
		return player is not null && player.IsNoclipping && ServerSettings.CanNoclip( player.Network.Owner );
	}

	/// <summary>The speed the player's state allows across the ground (units/s): noclip's when they may noclip, else running.</summary>
	public virtual float FullSpeed( GameObject body )
	{
		var player = body.Components.Get<Player>();
		if ( player is null || player.Controller is null ) return 0f;
		if ( NoclipAllowed( body ) )
		{
			var noclip = body.Components.Get<NoclipMoveMode>( true );
			var run = noclip is null ? 600f : Math.Max( noclip.RunSpeed, noclip.WalkSpeed );
			return run * NoclipMoveMode.SpeedScale;
		}

		return Math.Max( player.Controller.RunSpeed, player.Controller.WalkSpeed );
	}

	// A prop or vehicle hitting a player shoves them: their odd movement for a few seconds is that (every movement
	// check's). An explosion's damage notes the blast like the blast hook does (for blasts Sandbox didn't set off): the
	// player is excused once their movement shows the throw
	public override void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		var info = e.DamageInfo;
		if ( info is null || e.Victim is null || !e.Victim.IsValid() ) return;
		var tags = info.Tags;
		if ( tags is null ) return;
		var blast = tags.Has( "explosion" );
		if ( !blast && !tags.Has( "impact" ) ) return;
		var owner = e.Victim.Root.Network.Owner;
		if ( owner is null ) return;
		var history = History( owner ) as CAnticheatHistory;
		if ( history is null ) return;
		var now = RealTime.Now;
		if ( !blast )
		{
			history.Excuse( now + LaunchSeconds );
			return;
		}

		var origin = info.Origin == Vector3.Zero ? e.Victim.Root.WorldPosition : info.Origin;
		history.Blasted( now, origin.x, origin.y, origin.z );
	}

	/// <summary>On or by a ladder (Sandbox climbs anything tagged "ladder").</summary>
	public virtual bool OnLadder( Vector3 at )
	{
		var trace = Game.ActiveScene.Trace.Sphere( 40f, at + Vector3.Up * 36f, at + Vector3.Up * 36f ).WithTag( "ladder" ).Run();
		return trace.Hit || trace.StartedSolid;
	}

	/// <summary>In water (the engine swims in triggers tagged "water").</summary>
	public virtual bool InWater( Vector3 at )
	{
		var box = new BBox( new Vector3( -16f, -16f, 0f ), new Vector3( 16f, 16f, 64f ) );
		var trace = Game.ActiveScene.Trace.Box( box, at, at ).HitTriggers().WithTag( "water" ).Run();
		return trace.Hit || trace.StartedSolid;
	}

	public override void OnMoved( Connection player )
	{
		Ready();
		if ( MovedAt.Count >= MostPlayers ) MovedAt.Clear();
		MovedAt[player.Id] = RealTime.Now;
	}

	public override void OnLeave( Connection player )
	{
		Ready();
		Bodies.Remove( player.Id );
		ExcusedUntil.Remove( player.Id );
		MovedAt.Remove( player.Id );
		Forget( player );
	}

	/// <summary>The player left: drop what the check kept about them.</summary>
	public virtual void Forget( Connection player )
	{
	}
}

/// <summary>
/// Player commands on the network: one object the host spawns while the module runs. The host keeps every frozen,
/// jailed, god-moded and burning player, return points, spawns and the schedule in <see cref="World"/> and enforces
/// them each tick; it shares who is held (and where) with every machine in <see cref="Held"/>, and asks a player's own
/// machine to move or push their body (movement is simulated there). Every machine holds its own player's input while
/// they are held (<see cref="SuperuserPlayerCommandsHold"/>), shows announcements and runs an admin's spectating.
/// </summary>
public sealed class SuperuserPlayerCommandsNet : Component, Global.IConnectionEvents, Global.ISpawnEvents, IToolActionEvents, ICleanupEvents
{
	/// <summary>Held players: "steamid mode x y z" entries joined by ';' (mode f frozen, j jailed, b both; tenths of a unit).</summary>
	[Sync( SyncFlags.FromHost )] public string Held { get; set; } = "";

	SuperuserPlayerCommandsWorld _world;
	SuperuserPlayerCommandsLocal _local = new SuperuserPlayerCommandsLocal();

	/// <summary>The host's state (made on first use, once Superuser is ready); null on other machines and until then.</summary>
	public SuperuserPlayerCommandsWorld World
	{
		get
		{
			if ( _world is not null || !SuperuserHost.IsHostMachine() || !Superuser.IsReady() ) return _world;
			_world = new SuperuserPlayerCommandsWorld();
			_world.Load( Scene );
			return _world;
		}
	}

	/// <summary>What this machine does for its own player and screen.</summary>
	public SuperuserPlayerCommandsLocal Machine => _local;

	protected override void OnUpdate()
	{
		var world = World;
		if ( world is not null ) world.Update( this );

		_local.Update( this );
	}

	protected override void OnPreRender()
	{
		_local.Spectate( this );
	}

	protected override void OnDestroy()
	{
		if ( _world is not null ) _world.Release( this );
		_local.Clear();
	}

	// ---- Host to one player's machine

	/// <summary>Moves this machine's own player (only the player it is sent to receives it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Move( Vector3 position, float yaw, bool turn )
	{
		if ( !FromHost() ) return;
		SuperuserPlayerCommandsLocal.MoveOwn( position, yaw, turn );
	}

	/// <summary>Throws this machine's own player (a slap).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Push( Vector3 velocity )
	{
		if ( !FromHost() ) return;
		SuperuserPlayerCommandsLocal.PushOwn( velocity );
	}

	/// <summary>Starts this admin's spectating of the player with this Steam ID, or stops it ("").</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Watch( string steamId )
	{
		if ( !FromHost() ) return;
		_local.Watch( steamId ?? "" );
	}

	/// <summary>An announcement for everyone: a chat line and a message in the middle of the screen.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Announce( string text )
	{
		if ( !FromHost() || text is null || text.Length > SuperuserPlayerCommandsWorld.MaximumAnnouncement ) return;
		_local.Announce( this, text );
	}

	public void SendMove( Connection to, Vector3 position, float yaw, bool turn )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Move( position, yaw, turn );
		Superuser.Moved( to );
	}

	public void SendPush( Connection to, Vector3 velocity )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Push( velocity );
		Superuser.Moved( to );
	}

	public void SendWatch( Connection to, string steamId )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Watch( steamId );
	}

	static bool FromHost() => Rpc.Caller is null || Rpc.Caller.IsHost;

	// ---- Sandbox's events (host)

	public void OnCleaningUp( CleanupEvent e )
	{
		if ( _world is not null ) _world.Cleanup.Capture( Scene, e );
	}

	public void OnConnecting( ConnectingEvent e )
	{
		if ( _world is null || e.Cancelled ) return;
		var refusal = _world.JoinRefusal( e.Client );
		if ( refusal is null ) return;
		e.Cancelled = true;
		e.Reason = refusal;
	}

	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( _world is not null && e.Player is not null ) _world.Spawned( e.Player, e.Objects );
	}

	public void OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( _world is not null && e.Player is not null ) _world.Spawned( e.Player, e.CreatedObjects );
	}

	/// <summary>The object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserPlayerCommandsNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserPlayerCommandsNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static SuperuserPlayerCommandsNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser player commands";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserPlayerCommandsNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}
}

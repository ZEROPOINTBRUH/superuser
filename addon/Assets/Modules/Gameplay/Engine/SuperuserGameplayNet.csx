/// <summary>
/// The Gameplay module on the network: an object the host spawns while the module runs. The host publishes what every
/// machine needs, about once a second and at once after a setting changes: each player's movement (applied by the
/// player's own machine, which moves them), who is protected from the toolgun (decided on the tool user's machine) and
/// the game speed (each machine runs its own clock). Every machine hooks every player's body for the toolgun.
/// </summary>
public sealed class SuperuserGameplayNet : Component, IToolActionEvents
{
	const float PublishSeconds = 1f;
	const float HookSeconds = 1f;
	const int MaximumPlayers = 256;

	/// <summary>Movement per online player (<see cref="SuperuserGameplayMovement"/>).</summary>
	[Sync( SyncFlags.FromHost )] public string Movement { get; set; } = "";

	/// <summary>Steam IDs of online players whose rank is protected from lower ranks' toolguns, comma separated.</summary>
	[Sync( SyncFlags.FromHost )] public string ToolProtected { get; set; } = "";

	/// <summary>Steam IDs of online players whose rank denies noclip, comma separated (empty when everyone may noclip).</summary>
	[Sync( SyncFlags.FromHost )] public string NoNoclip { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public string NoResize { get; set; } = "";
	[Sync( SyncFlags.FromHost )] public bool EqualRankMayAct { get; set; }

	[Sync( SyncFlags.FromHost )] public float GameSpeed { get; set; } = 1f;

	SuperuserGameplayRanks _ranks = new SuperuserGameplayRanks();
	SuperuserGameplayMover _mover = new SuperuserGameplayMover();
	public SuperuserGameplayZoneEditor ZoneEditor { get; private set; } = new SuperuserGameplayZoneEditor();
	float _publishedAt = -100f;
	float _hookedAt = -100f;
	bool _speedApplied;
	string _protectedText;
	string _noNoclipText;
	bool _noNoclipLocal;
	bool _noclipCleared;
	Dictionary<Guid, string> _ids = new Dictionary<Guid, string>();
	HashSet<string> _protected = new HashSet<string>();

	/// <summary>The module's object in a scene, or null when the module isn't running.</summary>
	public static SuperuserGameplayNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserGameplayNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host, in the module's Start: makes the object (once).</summary>
	public static void Create( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null )
		{
			EnsureHooks( existing.GameObject );
			return;
		}

		var holder = scene.CreateObject( true );
		holder.Name = "Superuser Gameplay";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		// Superuser's own: Sandbox's map cleanup leaves it
		Superuser.Own( holder );
		holder.Components.Create<SuperuserGameplayNet>();
		EnsureHooks( holder );
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
	}

	static void EnsureHooks( GameObject holder )
	{
		var hooks = holder.Components.Get<SuperuserGameplayHooks>();
		if ( hooks is null )
		{
			hooks = holder.Components.Create<SuperuserGameplayHooks>();
			hooks.Flags = hooks.Flags | ComponentFlags.NotNetworked;
		}
		hooks.CleanLoaded();
		if ( holder.Components.Get<SuperuserGameplayWireGuard>() is null )
		{
			var guard = holder.Components.Create<SuperuserGameplayWireGuard>();
			guard.Flags = guard.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		}
		hooks.Limits.Begin( holder.Scene );
	}
	/// <summary>The host, in the module's Stop: removes the object; every machine puts its values back.</summary>
	public static void Remove( Scene scene )
	{
		var net = Find( scene );
		if ( net is null ) return;
		var hooks = net.GameObject.Components.Get<SuperuserGameplayHooks>();
		if ( hooks is not null )
		{
			hooks.Enabled = false;
			hooks.ClearFlung();
		}
		SuperuserGameplayHooks.RestoreMaxima( scene );
		SuperuserGameplayBurn.ReturnAll( scene, null, null );
		net.GameObject.Destroy();
	}

	/// <summary>A setting changed: publish within the frame.</summary>
	public void Changed()
	{
		_publishedAt = -100f;
	}

	protected override void OnUpdate()
	{
		if ( GameObject.IsDestroyed ) return;
		var host = SuperuserHost.IsHostMachine();
		if ( host && Networking.IsActive && !GameObject.Network.Active ) GameObject.NetworkSpawn( true, null );
		if ( host && Superuser.IsReady() && RealTime.Now - _publishedAt >= PublishSeconds )
		{
			_publishedAt = RealTime.Now;
			Publish();
		}

		if ( RealTime.Now - _hookedAt >= HookSeconds )
		{
			_hookedAt = RealTime.Now;
			foreach ( var player in Scene.GetAllComponents<Player>() ) SuperuserGameplayToolHook.Attach( player.GameObject );
		}

		_mover.Apply( Movement );
		ApplySpeed();
	}

	protected override void OnPreRender()
	{
		ZoneEditor.Draw( Scene );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void ZoneView( string json )
	{
		if ( Rpc.Caller is not null && !Rpc.Caller.IsHost ) return;
		ZoneEditor.Show( json );
	}

	[Rpc.Host]
	public void ZoneAction( string action, Vector3 point )
	{
		if ( !SuperuserHost.IsHostMachine() || !Superuser.IsReady() ) return;
		var hooks = Components.Get<SuperuserGameplayHooks>();
		if ( hooks is not null ) hooks.Limits.Zones.InputAction( Rpc.Caller ?? Connection.Local, action, point );
	}

	protected override void OnDestroy()
	{
		ZoneEditor.Show( "" );
		_mover.Restore();
		if ( _speedApplied && Scene is not null ) Scene.TimeScale = 1f;
	}

	void ApplySpeed()
	{
		var speed = Math.Clamp( GameSpeed, 0.1f, 4f );
		if ( !_speedApplied && speed == 1f ) return;
		if ( Scene.TimeScale != speed ) Scene.TimeScale = speed;
		_speedApplied = speed != 1f;
	}

	// The host: works out what every machine needs from the settings and the online players
	void Publish()
	{
		var movement = new List<string>();
		var protectedIds = new List<string>();
		var noNoclipIds = new List<string>();
		var noResizeIds = new List<string>();
		var values = new int[SuperuserGameplayMovement.Values];
		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			var owner = player.Network.Owner;
			var id = SuperuserHostState.PlayerId( owner );
			if ( id is null || movement.Count >= MaximumPlayers ) continue;
			SuperuserGameplayMover.Values( owner, values );
			movement.Add( SuperuserGameplayMovement.Entry( id, values ) );
			if ( Superuser.SettingBoolFor( SuperuserGameplaySettings.ProtectTool, owner ) ) protectedIds.Add( id );
			if ( !SuperuserGameplayLimits.Allowed( SuperuserGameplaySettings.AllowNoclip, owner ) ) noNoclipIds.Add( id );
			if ( !SuperuserGameplayLimits.ToolAllowed( owner, "inflator" ) ) noResizeIds.Add( id );
			SuperuserGameplayLimits.ClampScale( player.GameObject, values[SuperuserGameplayMovement.Scale] / 100f );
		}

		var text = string.Join( ";", movement );
		if ( Movement != text ) Movement = text;
		var tools = string.Join( ",", protectedIds );
		if ( ToolProtected != tools ) ToolProtected = tools;
		var noResize = string.Join( ",", noResizeIds );
		if ( NoResize != noResize ) NoResize = noResize;
		var noNoclip = string.Join( ",", noNoclipIds );
		if ( NoNoclip != noNoclip ) NoNoclip = noNoclip;
		var equal = Superuser.SettingBool( SuperuserGameplaySettings.EqualRankMayAct );
		if ( EqualRankMayAct != equal ) EqualRankMayAct = equal;
		var speed = (float)Math.Clamp( Superuser.SettingNumber( SuperuserGameplaySettings.GameSpeed ), 0.1, 4.0 );
		if ( GameSpeed != speed ) GameSpeed = speed;
		SuperuserGameplayHooks.Cap( Scene );
	}

	// Inflator runs on the resized object's owning machine, including remote players.
	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( e.Cancelled || e.Player is null || e.Tool is not InflatorTool || SuperuserHost.IsHostMachine() ) return;
		if ( NoResize != "" && ("," + NoResize + ",").Contains( "," + SteamIdText( e.Player ) + "," ) ) e.Cancelled = true;
	}

	/// <summary>At the start of each tick on every machine: blocks noclip when this player's rank denies it.</summary>
	public void HoldNoclip()
	{
		if ( NoNoclip != _noNoclipText )
		{
			_noNoclipText = NoNoclip;
			var local = Connection.Local is null ? "" : Connection.Local.SteamId.ToString();
			_noNoclipLocal = local != "" && !string.IsNullOrEmpty( _noNoclipText ) && ("," + _noNoclipText + ",").Contains( "," + local + "," );
		}
		if ( !_noNoclipLocal )
		{
			_noclipCleared = false;
			return;
		}
		var player = Player.FindLocalPlayer();
		if ( player is null || !player.IsValid() )
		{
			Input.Clear( "noclip" );
			return;
		}
		if ( player.IsNoclipping )
		{
			// Rising edge on "noclip" triggers Sandbox's Player.ToggleNoclip() -> SetNoclip(false), clearing synced IsNoclipping too
			if ( !_noclipCleared )
			{
				Input.Clear( "noclip" );
				_noclipCleared = true;
			}
			else
			{
				Input.SetAction( "noclip", true );
				_noclipCleared = false;
			}
		}
		else
		{
			_noclipCleared = false;
			Input.Clear( "noclip" );
		}
		var noclip = player.Components.Get<NoclipMoveMode>( true );
		if ( noclip is not null && noclip.Enabled ) noclip.Enabled = false;
	}

	/// <summary>On the tool user's machine: whether their toolgun is refused on this player (by rank).</summary>
	public bool RefusesTool( Connection user, GameObject target )
	{
		if ( ToolProtected != _protectedText )
		{
			_protectedText = ToolProtected;
			_protected = new HashSet<string>( (ToolProtected ?? "").Split( ',' ) );
		}

		var targetId = TargetId( user, target );
		if ( targetId is null || !_protected.Contains( targetId ) ) return false;
		return RefusedByRank( user, targetId, EqualRankMayAct );
	}

	/// <summary>
	/// The host: whether <c>actor</c> is refused against the player <c>target</c> belongs to, by rank, when that player's
	/// rank has the protection <c>key</c> on. False for anything that isn't another player.
	/// </summary>
	public bool Refuses( Connection actor, GameObject target, string key )
	{
		if ( !Superuser.IsReady() ) return false;
		var targetId = TargetId( actor, target );
		if ( targetId is null ) return false;
		if ( key == SuperuserGameplaySettings.ProtectPhysgun && !SuperuserGameplayLimits.Allowed( SuperuserGameplayLimits.Lift, actor ) ) return true;
		var owner = Superuser.SettingBoolFor( key, FindOwner( target ) );
		return owner && RefusedByRank( actor, targetId, Superuser.SettingBool( SuperuserGameplaySettings.EqualRankMayAct ) );
	}

	bool RefusedByRank( Connection actor, string targetId, bool equalRankMayAct )
	{
		var host = SuperuserHost.Find( Scene );
		if ( host is null ) return false;
		var problem = _ranks.Read( host.Ranks );
		if ( problem is not null ) Log.Warning( "Superuser Gameplay: the ranks couldn't be read: " + problem );
		var actorId = SteamIdText( actor );
		return SuperuserGameplayImmunity.Refuses( _ranks.Immunity( actorId ), _ranks.Immunity( targetId ), equalRankMayAct );
	}

	// The Steam ID of the other player this object belongs to; null for objects and for the actor themself
	string TargetId( Connection actor, GameObject target )
	{
		var owner = FindOwner( target );
		if ( owner is null || actor is null || owner == actor ) return null;
		return SteamIdText( owner );
	}

	// Steam IDs as text, kept per connection so the toolgun's per-frame selection checks don't allocate. Not "Id":
	// a call to that name binds to Component.Id (a Guid) at run time
	string SteamIdText( Connection connection )
	{
		if ( connection is null ) return null;
		if ( _ids.ContainsKey( connection.Id ) ) return _ids[connection.Id];
		if ( _ids.Count >= MaximumPlayers ) _ids.Clear();
		var id = SuperuserHostState.PlayerId( connection );
		_ids[connection.Id] = id;
		return id;
	}

	static Connection FindOwner( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return null;
		var player = target.Components.Get<Player>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
		return player is null ? null : player.Network.Owner;
	}
}

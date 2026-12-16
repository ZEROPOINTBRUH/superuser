/// <summary>
/// Prop protection's networked object, spawned by the module on the host. On the host it holds the state and hears
/// Sandbox's spawn, tool, damage and save events; on every machine it hooks props (see <see cref="SuperuserPropProtectionHook"/>).
/// A component, so it survives scripts republishing.
/// </summary>
public sealed class SuperuserPropProtectionNet : Component, Global.ISpawnEvents, IToolActionEvents, Component.IDamageable.IEvents, Global.ISaveEvents
{
	public const int GuardPhysgun = 1;
	public const int GuardToolgun = 2;
	public const int GuardCarry = 4;

	/// <summary>"actor&gt;owner" Steam ID pairs: online players who may touch another online player's props.</summary>
	[Sync( SyncFlags.FromHost )] public string Allowed { get; set; } = "";

	/// <summary>"owner&gt;buddy" Steam ID pairs of online players.</summary>
	[Sync( SyncFlags.FromHost )] public string Buddies { get; set; } = "";

	/// <summary>Which grabs every machine refuses itself (<see cref="GuardPhysgun"/>, …); 0 while the module is off.</summary>
	[Sync( SyncFlags.FromHost )] public int Guards { get; set; }

	SuperuserPropProtectionState _state;
	SuperuserPropProtectionHooks _hooks = new SuperuserPropProtectionHooks();

	/// <summary>The host's state (null elsewhere).</summary>
	public SuperuserPropProtectionState State => _state;

	public bool IsRunning => _state is not null && _state.Running;

	/// <summary>The module's object in a scene (one queued for destroy doesn't count).</summary>
	public static SuperuserPropProtectionNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserPropProtectionNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	// A restart (any module toggled, scripts republished) runs End and Begin in the same frame: the guards are
	// published again at once and every prop shielded at once, so no change reaches the network or a griefer
	public void Begin( SuperuserPropProtectionBuddies buddies, string buddiesProblem )
	{
		_state ??= new SuperuserPropProtectionState();
		_state.Begin( buddies, buddiesProblem );
		Publish( Allowed, Buddies, SuperuserPropProtectionRules.Guards( _state.Settings ) );
	}

	/// <summary>The module stopped: nothing is refused any more (the published pairs stay for a restart).</summary>
	public void End()
	{
		if ( _state is not null ) _state.End();
		Publish( Allowed, Buddies, 0 );
	}

	public void Publish( string allowed, string buddies, int guards )
	{
		if ( Allowed != allowed ) Allowed = allowed;
		if ( Buddies != buddies ) Buddies = buddies;
		if ( Guards != guards ) Guards = guards;
	}

	protected override void OnUpdate()
	{
		_hooks.Step( Scene, _state, IsRunning || Guards != 0 );
		if ( IsRunning ) _state.Update( this );
	}

	// ---- Decisions (any machine)

	/// <summary>
	/// Whether this player may touch the object in this way: the host's state there; elsewhere the published pairs, with
	/// the owner from the object's networked hook (<paramref name="owner"/>), else from Sandbox's Ownable.
	/// </summary>
	public bool MayTouch( Connection actor, GameObject target, int guard, string owner )
	{
		if ( target is null ) return true;
		var root = target.Root;
		if ( IsRunning )
		{
			var settings = _state.Settings;
			var on = guard == GuardPhysgun ? settings.GuardPhysgun : guard == GuardToolgun ? settings.GuardToolgun : settings.GuardCarry;
			var part = guard == GuardPhysgun ? "physgun" : guard == GuardToolgun ? "tool" : "use";
			return !on || _state.MayTouch( actor, _state.Props.Get( root ), part );
		}

		if ( (Guards & guard) == 0 || actor is null ) return true;
		var ownerId = string.IsNullOrEmpty( owner ) ? OwnableOwner( root ) : owner;
		if ( ownerId is null ) return true;
		var actorId = actor.SteamId.ToString();
		return actorId == ownerId || SuperuserPropProtectionRules.Holds( Allowed, actorId, ownerId );
	}

	static string OwnableOwner( GameObject root )
	{
		var ownable = root.Components.Get<Ownable>();
		var owner = ownable is null ? null : ownable.Owner;
		return owner is null ? null : owner.SteamId.ToString();
	}

	public void Handled( GameObject root, bool held )
	{
		if ( IsRunning ) _state.Handled( root, held );
	}

	/// <summary>An allowed physgun grab check: on the host, Sandbox asks this every tick while a joined player holds the object.</summary>
	public void Grabbing( GameObject root, Connection grabber )
	{
		var local = Connection.Local;
		if ( IsRunning && grabber is not null && (local is null || grabber.Id != local.Id) ) _state.Grabbing( root );
	}

	// ---- Sandbox's events (scene-wide; the spawn, tool and damage ones run on the host)

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		if ( IsRunning && !e.Cancelled ) _state.Spawning( e );
	}

	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( IsRunning ) _state.Spawned( e );
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( IsRunning && !e.Cancelled ) _state.Tooling( e );
	}

	public void OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( IsRunning ) _state.Tooled( e );
	}

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( IsRunning && !e.Cancelled ) _state.Damaging( e );
	}

	// A save captures the real health and no tags of ours; protection is back as soon as it's written (or failed)
	public void BeforeSave( string filename )
	{
		if ( IsRunning ) _state.BeforeSave();
	}

	public void AfterSave( string filename )
	{
		if ( IsRunning ) _state.AfterSave( Scene );
	}

	public void BeforeLoad( string filename )
	{
	}

	public void AfterLoad( string filename )
	{
	}
}

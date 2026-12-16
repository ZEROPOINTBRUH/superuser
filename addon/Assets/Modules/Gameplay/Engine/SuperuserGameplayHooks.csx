/// <summary>
/// The Gameplay module's game events on the host (next to <see cref="SuperuserGameplayNet"/>, never networked): damage
/// scaling and protection, health and armour on spawn, starting weapons, the weapon lists on pickup, what each rank may
/// spawn and which toolgun modes it may use. A refused player is told why, at most once every few seconds per reason.
/// </summary>
public sealed class SuperuserGameplayHooks : Component, Component.IDamageable.IEvents, Global.IPlayerEvents, Global.ISpawnEvents, IToolActionEvents, Global.IExplosionEvents, Global.ISaveEvents
{
	const float NoticeSeconds = 3f;
	const int MaximumNotices = 512;
	const int MaximumLoadout = 32;
	const int MaximumChain = 64;
	// Bodies one blast may credit, and bodies waiting for their move check or tagged as flung at once
	const int MaximumFlung = 256;
	const int MaximumFlungTracked = 2048;
	// A body that moved less than this in the first physics steps after the blast wasn't flung by it (units, steps)
	const float FlungDistance = 1f;
	const int FlungSteps = 10;
	// How long a flung body stays tagged: Sandbox's throw memory (DamageBlame.ThrowMemory)
	const float FlungSeconds = 5f;
	// If a save never reports back, its fires are taken back after this long
	const float SaveSeconds = 2f;

	/// <summary>
	/// On a body a player's blast flung, for as long as it counts as thrown by them: their hit for damage protection
	/// and PvP, but not a deliberate throw (PropProtection's prop-kill rule leaves it alone).
	/// </summary>
	public const string FlungTag = "superuser_flung";

	public SuperuserGameplayLimits Limits { get; private set; } = new SuperuserGameplayLimits();
	Dictionary<string, float> _toldAt = new Dictionary<string, float>();
	// The attackers of the player blasts going off right now, innermost last (cleared when a frame left one behind)
	List<GameObject> _chain;
	float _chainAt;
	// Bodies inside a player's blast, checked over the next physics steps for whether it moved them
	List<GameObject> _pendingRoots;
	List<Vector3> _pendingFrom;
	List<Player> _pendingBy;
	// Physics steps since each was noted: checked each step until it moves or FlungSteps pass
	List<int> _pendingSteps;
	// Bodies tagged as flung, and until when
	List<GameObject> _flung;
	List<float> _flungUntil;
	List<FireDamage> _fires;
	// Fires handed back to the engine for a save, to take back once it's written
	List<FireDamage> _savedFires;
	List<GameObject> _savedAttackers;
	float _savedAt = -1f;

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() ) return;
		var victim = Owner( e.Victim );
		if ( victim is null ) return;
		var attacker = Owner( e.Instigator );
		var net = SuperuserGameplayNet.Find( Scene );
		if ( attacker is not null && attacker != victim && net is not null && net.Refuses( attacker, e.Victim, SuperuserGameplaySettings.ProtectDamage ) )
		{
			e.Cancelled = true;
			return;
		}

		var tags = e.DamageInfo.Tags;
		var source = 1f;
		if ( attacker is not null && attacker != victim ) source = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.PvpScale, victim );
		else if ( tags.Has( "fall" ) ) source = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.FallScale, victim );
		else if ( IsNpc( e.Instigator ) ) source = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.NpcScale, victim );
		var overall = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.DamageScale, victim );
		var head = SuperuserGameplaySettings.Number( SuperuserGameplaySettings.HeadshotScale, victim );
		e.AcceptedDamage = SuperuserGameplayDamage.Scaled( e.AcceptedDamage, overall, source, tags.Has( "head" ), head );
	}

	// An explosion nobody is named for counts as a player's when it goes off inside a blast of theirs (any dynamite,
	// grenade or barrel their explosion set off, in the same call), else when it is their own dynamite or explosive
	// prop (by owner; also when a shot set it off, since Sandbox's explosives don't say who fired), so damage protection,
	// the "from players" scale and Sandbox's own PvP switch apply to it. Explosions with no player anywhere in the chain
	// stay the world's
	public void OnExplode( ExplosionEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() ) return;
		_chain ??= new List<GameObject>();
		if ( _chain.Count > 0 && _chainAt != Time.Now ) _chain.Clear();
		if ( !e.Attacker.IsValid() && _chain.Count > 0 ) e.Attacker = _chain[_chain.Count - 1];
		if ( !e.Attacker.IsValid() ) e.Attacker = OwnerPlayer( e.Source );
		if ( Blamed( e.Attacker ) is null || _chain.Count >= MaximumChain ) return;
		_chain.Add( e.Attacker );
		_chainAt = Time.Now;
	}

	// After a player's blast: the bodies in its reach that nobody else owns (map props, gibs of what it broke, the
	// player's own props) are noted, and those it actually moved in the next physics steps count as flung by the player
	// (see Flung)
	public void OnExploded( ExplosionEvent e, GameObject explosion )
	{
		if ( !SuperuserHost.IsHostMachine() || _chain is null || _chain.Count == 0 || e.Attacker != _chain[_chain.Count - 1] ) return;
		_chain.RemoveAt( _chain.Count - 1 );
		var player = Blamed( e.Attacker );
		if ( player is null ) return;
		_pendingRoots ??= new List<GameObject>();
		_pendingFrom ??= new List<Vector3>();
		_pendingBy ??= new List<Player>();
		var owner = player.Network.Owner;
		_pendingSteps ??= new List<int>();
		var added = 0;
		foreach ( var go in Scene.FindInPhysics( new Sphere( e.Position, e.Radius ) ) )
		{
			if ( added >= MaximumFlung || _pendingRoots.Count >= MaximumFlungTracked ) break;
			if ( go is null || !go.IsValid() ) continue;
			var root = go.Root;
			if ( _pendingRoots.Contains( root ) ) continue;
			var body = root.Components.Get<Rigidbody>( FindMode.EnabledInSelfAndDescendants );
			if ( body is null || !body.MotionEnabled ) continue;
			if ( root.Components.Get<Player>( FindMode.EnabledInSelfAndDescendants ) is not null ) continue;
			var ownable = root.Components.Get<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf );
			if ( ownable is not null && ownable.Owner is not null && ownable.Owner != owner ) continue;
			_pendingRoots.Add( root );
			_pendingFrom.Add( root.WorldPosition );
			_pendingBy.Add( player );
			_pendingSteps.Add( 0 );
			added++;
		}
	}

	GameObject OwnerPlayer( GameObject source )
	{
		if ( source is null || !source.IsValid() ) return null;
		var ownable = source.Components.Get<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
		var owner = ownable is null ? null : ownable.Owner;
		if ( owner is null ) return null;
		foreach ( var player in Scene.GetAllComponents<Player>() )
			if ( player.Network.Owner == owner ) return player.GameObject;
		return null;
	}

	// The player behind an attacker (themself, their vehicle, what they hold or threw), or null
	static Player Blamed( GameObject attacker )
	{
		if ( attacker is null || !attacker.IsValid() ) return null;
		var blame = new DamageInfo();
		blame.Attacker = attacker;
		// No fall or crush tag, so Sandbox never reads the victim: the attacker stands in for it
		var player = DamageBlame.Find( blame, attacker );
		return player is not null && player.IsValid() ? player : null;
	}

	protected override void OnFixedUpdate()
	{
		if ( !SuperuserHost.IsHostMachine() ) return;
		Flung();
		Limits.Tick( Scene );
		if ( _savedAt >= 0f && RealTime.Now - _savedAt > SaveSeconds ) TakeBackSaved();
		TakeFires();
	}

	// The bodies a player's blast moved count as thrown by them (Sandbox's throw memory), so one it flings into someone
	// is their hit, not the world's; tagged for as long, so PropProtection can tell them from a deliberate throw
	void Flung()
	{
		if ( _pendingRoots is not null && _pendingRoots.Count > 0 )
		{
			_flung ??= new List<GameObject>();
			_flungUntil ??= new List<float>();
			for ( var i = _pendingRoots.Count - 1; i >= 0; i-- )
			{
				var root = _pendingRoots[i];
				var player = _pendingBy[i];
				var steps = _pendingSteps[i] + 1;
				_pendingSteps[i] = steps;
				var alive = root.IsValid() && player.IsValid();
				var moved = alive && root.WorldPosition.Distance( _pendingFrom[i] ) >= FlungDistance;
				if ( alive && !moved && steps < FlungSteps ) continue;
				_pendingRoots.RemoveAt( i );
				_pendingFrom.RemoveAt( i );
				_pendingBy.RemoveAt( i );
				_pendingSteps.RemoveAt( i );
				if ( !moved ) continue;
				DamageBlame.Blame( root, player );
				if ( _flung.Count >= MaximumFlungTracked ) continue;
				root.Tags.Add( FlungTag );
				_flung.Add( root );
				_flungUntil.Add( RealTime.Now + FlungSeconds );
			}
		}

		if ( _flung is null ) return;
		for ( var i = _flung.Count - 1; i >= 0; i-- )
		{
			if ( _flung[i].IsValid() && RealTime.Now < _flungUntil[i] ) continue;
			if ( _flung[i].IsValid() ) _flung[i].Tags.Remove( FlungTag );
			_flung.RemoveAt( i );
			_flungUntil.RemoveAt( i );
		}
	}

	/// <summary>The host, when the module stops: no body stays tagged as flung.</summary>
	public void ClearFlung()
	{
		if ( _flung is not null )
		{
			for ( var i = 0; i < _flung.Count; i++ )
				if ( _flung[i].IsValid() ) _flung[i].Tags.Remove( FlungTag );
			_flung.Clear();
			_flungUntil.Clear();
		}

		if ( _pendingRoots is null ) return;
		_pendingRoots.Clear();
		_pendingFrom.Clear();
		_pendingBy.Clear();
		_pendingSteps.Clear();
	}

	// A player set an unowned explosive prop alight (their dynamite, a shot, a blast they're credited with): its fire
	// names them from here on, so its explosion is theirs too (see SuperuserGameplayBurn). Checked every tick: the
	// engine's fire first hits 0.1 s after it starts, and that hit clears the prop's attacker
	void TakeFires()
	{
		_fires ??= new List<FireDamage>();
		_fires.Clear();
		Scene.GetAll<FireDamage>( _fires );
		for ( var i = 0; i < _fires.Count; i++ )
		{
			var fire = _fires[i];
			if ( !fire.Enabled ) continue;
			var prop = fire.Components.Get<Prop>( FindMode.Enabled | FindMode.InSelf | FindMode.InAncestors );
			if ( prop is null || !prop.IsExplosive || !prop.LastAttacker.IsValid() ) continue;
			var ownable = prop.Components.Get<Ownable>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
			if ( ownable is not null && ownable.Owner is not null ) continue;
			var player = Blamed( prop.LastAttacker );
			if ( player is null ) continue;
			SuperuserGameplayBurn.Take( fire, player.GameObject );
		}

		_fires.Clear();
	}

	// A save stores the engine's fires lit, so a burning barrel loaded from it burns down, and no flung tags, which only
	// last a few seconds; both are put back once it's written (or, if the save never reports back, a moment later)
	public void BeforeSave( string filename )
	{
		if ( !SuperuserHost.IsHostMachine() ) return;
		TagFlung( false );
		_savedFires ??= new List<FireDamage>();
		_savedAttackers ??= new List<GameObject>();
		SuperuserGameplayBurn.ReturnAll( Scene, _savedFires, _savedAttackers );
		_savedAt = RealTime.Now;
	}

	public void AfterSave( string filename )
	{
		if ( SuperuserHost.IsHostMachine() ) TakeBackSaved();
	}

	public void BeforeLoad( string filename )
	{
	}

	public void AfterLoad( string filename ) => CleanLoaded();

	/// <summary>
	/// The host, after a save loads (and when Gameplay starts in the new scene, since a save changes scenes before
	/// Superuser boots): takes off any flung tag a save kept, and relights any disabled engine fire under a burning prop.
	/// </summary>
	public void CleanLoaded()
	{
		if ( !SuperuserHost.IsHostMachine() ) return;
		var stale = 0;
		foreach ( var go in Scene.FindAllWithTag( FlungTag ).ToList() )
		{
			if ( ++stale > MaximumFlungTracked ) break;
			if ( _flung is null || !_flung.Contains( go ) ) go.Tags.Remove( FlungTag );
		}

		foreach ( var prop in Scene.GetAllComponents<Prop>() )
		{
			if ( !prop.IsOnFire ) continue;
			var fire = prop.Components.Get<FireDamage>( FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants );
			if ( fire is not null && fire.Components.Get<SuperuserGameplayBurn>( FindMode.EnabledInSelf ) is null ) fire.Enabled = true;
		}
	}

	void TakeBackSaved()
	{
		_savedAt = -1f;
		TagFlung( true );
		if ( _savedFires is null ) return;
		for ( var i = 0; i < _savedFires.Count; i++ )
			if ( _savedFires[i].IsValid() && _savedFires[i].Enabled ) SuperuserGameplayBurn.Take( _savedFires[i], _savedAttackers[i] );
		_savedFires.Clear();
		_savedAttackers.Clear();
	}

	// Puts the flung tag on (or takes it off) every body still counting as flung
	void TagFlung( bool on )
	{
		if ( _flung is null ) return;
		for ( var i = 0; i < _flung.Count; i++ )
		{
			if ( !_flung[i].IsValid() ) continue;
			if ( on ) _flung[i].Tags.Add( FlungTag );
			else _flung[i].Tags.Remove( FlungTag );
		}
	}

	public void OnPlayerSpawned( Player player )
	{
		if ( !SuperuserHost.IsHostMachine() || player is null || !player.IsValid() ) return;
		var owner = player.Network.Owner;
		if ( owner is null ) return;
		var maxHealth = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxHealth, owner, 100000 );
		if ( maxHealth > 0 || SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxArmour, owner, 100000 ) > 0 )
			SuperuserGameplayOriginals.Of( player.GameObject ).RememberMaxima( player );
		var spawnHealth = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.SpawnHealth, owner, 100000 );
		if ( maxHealth > 0 ) player.MaxHealth = maxHealth;
		if ( maxHealth > 0 || spawnHealth > 0 ) player.Health = spawnHealth > 0 ? Math.Min( spawnHealth, player.MaxHealth ) : player.MaxHealth;
		var maxArmour = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxArmour, owner, 100000 );
		var spawnArmour = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.SpawnArmour, owner, 100000 );
		if ( maxArmour > 0 ) player.MaxArmour = maxArmour;
		if ( spawnArmour > 0 ) player.Armour = Math.Min( spawnArmour, player.MaxArmour );
	}

	/// <summary>
	/// The host, once a second and after max health or armour changed: each player's maximums follow their rank's
	/// settings, back to the game's own at 0 (also after a rank change), with health and armour kept within them.
	/// </summary>
	public static void Cap( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var owner = player.Network.Owner;
			if ( owner is null ) continue;
			var maxHealth = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxHealth, owner, 100000 );
			var maxArmour = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.MaxArmour, owner, 100000 );
			var originals = player.Components.Get<SuperuserGameplayOriginals>();
			if ( originals is null && maxHealth == 0 && maxArmour == 0 ) continue;
			originals ??= SuperuserGameplayOriginals.Of( player.GameObject );
			originals.RememberMaxima( player );
			Limit( player, maxHealth > 0 ? maxHealth : originals.MaxHealth, maxArmour > 0 ? maxArmour : originals.MaxArmour );
		}
	}

	/// <summary>The host, when the module stops: every player's maximums go back to the game's own.</summary>
	public static void RestoreMaxima( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var originals = player.Components.Get<SuperuserGameplayOriginals>();
			if ( originals is not null && originals.HasMaxima ) Limit( player, originals.MaxHealth, originals.MaxArmour );
		}
	}

	// Health and armour are clamped only when a maximum changes, so /hp and /armour above it are kept
	static void Limit( Player player, float maxHealth, float maxArmour )
	{
		if ( player.MaxHealth != maxHealth )
		{
			player.MaxHealth = maxHealth;
			if ( player.Health > maxHealth ) player.Health = maxHealth;
		}

		if ( player.MaxArmour != maxArmour )
		{
			player.MaxArmour = maxArmour;
			if ( player.Armour > maxArmour ) player.Armour = maxArmour;
		}
	}

	/// <summary>The host, after a weapon list changed: weapons players hold that their rank may no longer use are taken away.</summary>
	public static void StripWeapons( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			var owner = player.Network.Owner;
			var inventory = player.Components.Get<PlayerInventory>();
			if ( owner is null || inventory is null ) continue;
			foreach ( var weapon in inventory.Weapons.ToList() )
				if ( weapon is not null && !WeaponAllowed( owner, WeaponName( weapon.GameObject ) ) ) weapon.DestroyGameObject();
		}
	}

	public void OnPlayerLoadout( PlayerLoadoutEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null ) return;
		var owner = e.Player.Network.Owner;
		var names = SuperuserGameplayNames.List( Superuser.SettingFor( SuperuserGameplaySettings.Loadout, owner ) );
		var items = names.Count == 0 ? (e.Items ?? new List<GameObject>()) : Prefabs( names );
		var kept = new List<GameObject>();
		foreach ( var item in items )
			if ( item is not null && kept.Count < MaximumLoadout && WeaponAllowed( owner, WeaponName( item ) ) ) kept.Add( item );
		e.Items = kept;
	}

	public void OnPlayerPickup( PlayerPickupEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null || e.Weapon is null ) return;
		var owner = e.Player.Network.Owner;
		var name = WeaponName( e.Weapon.GameObject );
		if ( WeaponAllowed( owner, name ) ) return;
		e.Cancelled = true;
		Tell( owner, "weapon", $"You can't use the {name} here." );
	}

	public void OnPlayerCarry( PlayerCarryEvent e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null ) return;
		var owner = e.Player.Network.Owner;
		if ( owner is null || SuperuserGameplayLimits.Allowed( SuperuserGameplaySettings.AllowCarry, owner ) ) return;
		e.Cancelled = true;
		Tell( owner, "carry", "You can't carry props here." );
	}
	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null || e.Spawner is null ) return;
		var refusal = SuperuserGameplaySpawns.Refusal( e.Player, e.Spawner );
		if ( refusal is null ) refusal = Limits.Spawn( e );
		if ( refusal is null ) return;
		e.Cancelled = true;
		Tell( e.Player, "spawn", refusal );
	}

	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( !SuperuserHost.IsHostMachine() || e.Player is null || e.Objects is null ) return;
		var dupe = e.Spawner is DuplicatorSpawner;
		var denied = dupe ? SuperuserGameplaySpawns.SpawnedRefusal( e.Player, e.Objects ) : null;
		var refusal = denied is null ? Limits.Placed( e.Player, e.Objects, dupe ) : SuperuserGameplaySpawns.DupeLine( denied );
		if ( refusal is not null ) Reject( e.Player, e.Objects, refusal );
	}

	public void OnPostToolAction( IToolActionEvents.PostActionData e )
	{
		if ( !SuperuserHost.IsHostMachine() || e.Player is null || e.CreatedObjects is null || e.CreatedObjects.Count == 0 ) return;
		var refusal = Limits.Placed( e.Player, e.CreatedObjects, false );
		if ( refusal is not null ) Reject( e.Player, e.CreatedObjects, refusal );
	}

	void Reject( Connection player, List<GameObject> objects, string reason )
	{
		foreach ( var go in objects )
			if ( go is not null && go.IsValid() && !go.IsDestroyed ) go.Destroy();
		Tell( player, "spawn", reason );
	}

	public void OnToolAction( IToolActionEvents.ActionData e )
	{
		if ( e.Cancelled || !SuperuserHost.IsHostMachine() || e.Player is null || e.Tool is null ) return;
		var name = SuperuserGameplayNames.Normal( ToolName( e.Tool ) );
		var refusal = SuperuserGameplayLimits.ToolAllowed( e.Player, name ) ? Limits.Tool( e ) : $"You can't use the {name} tool here.";
		if ( refusal is null ) return;
		e.Cancelled = true;
		Tell( e.Player, "tool", refusal );
	}

	/// <summary>A toolgun mode's name: its type's name ("RemoverTool").</summary>
	public static string ToolName( ToolMode tool )
	{
		var type = tool.TypeDescription;
		return type is null ? "" : type.ToString();
	}

	static bool WeaponAllowed( Connection owner, string name )
	{
		if ( Superuser.SettingBoolFor( SuperuserGameplayLimits.BypassRules, owner ) ) return true;
		var allowed = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsAllowed, owner );
		var denied = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsDenied, owner );
		return SuperuserGameplayNames.Allows( name, allowed, denied );
	}

	/// <summary>A weapon's name from its object or prefab ("m4a1").</summary>
	public static string WeaponName( GameObject weapon )
	{
		if ( weapon is null ) return "";
		var source = weapon.PrefabInstanceSource;
		return SuperuserGameplayNames.Normal( string.IsNullOrEmpty( source ) ? weapon.Name : source );
	}

	// The prefabs a loadout names: a path as written, a short name as weapons/<name>/<name>.prefab; 'none' is no weapons
	static List<GameObject> Prefabs( List<string> names )
	{
		var prefabs = new List<GameObject>();
		if ( names.Contains( "none" ) ) return prefabs;
		foreach ( var name in names )
		{
			var prefab = Sandbox.GameObject.GetPrefab( $"weapons/{name}/{name}.prefab" );
			if ( prefab is null ) Log.Warning( $"Superuser Gameplay: no weapon '{name}' (weapons/{name}/{name}.prefab) for the starting weapons." );
			else prefabs.Add( prefab );
		}

		return prefabs;
	}

	static Connection Owner( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return null;
		var player = target.Components.Get<Player>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors );
		return player is null ? null : player.Network.Owner;
	}

	static bool IsNpc( GameObject target ) => target is not null && target.IsValid()
		&& target.Components.Get<BaseNpc>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InAncestors ) is not null;

	void Tell( Connection player, string reason, string text )
	{
		var key = SuperuserHostState.PlayerId( player ) + "|" + reason;
		if ( _toldAt.ContainsKey( key ) && RealTime.Now - _toldAt[key] < NoticeSeconds ) return;
		if ( _toldAt.Count >= MaximumNotices ) _toldAt.Clear();
		_toldAt[key] = RealTime.Now;
		Superuser.Notify( player, text );
	}
}

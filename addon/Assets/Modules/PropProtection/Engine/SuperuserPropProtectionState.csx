/// <summary>
/// Prop protection on the host: who may touch whose props (the owner, their buddies, and ranks above the owner with
/// propprotection.bypass), block-lists per rank, prop-kill and spawn-inside-player guards, and removing the props of
/// players who left. Lives in <see cref="SuperuserPropProtectionNet"/>, which survives scripts republishing.
/// </summary>
public sealed class SuperuserPropProtectionState
{
	public const string Bypass = "propprotection.bypass";
	const float PassSeconds = 0.25f;
	const float DepartureSeconds = 1f;
	const float AimSeconds = 0.1f;
	const float AimDistance = 8192f;
	const float NoticeSeconds = 3f;
	const int MaximumNoticed = 256;
	const int MaximumSpawned = 1024;
	const int MaximumPlayers = 128;
	// Gameplay's tag on bodies a player's blast flung (SuperuserGameplayHooks.FlungTag; modules don't name each other)
	const string FlungTag = "superuser_flung";

	/// <summary>The last records before the cap go only to players below their share, so one player's spam can't block everyone.</summary>
	const int ReserveProps = 1024;

	float _passedAt = -100f;
	float _departedAt = -100f;
	float _aimedAt = -100f;
	bool _shielding;
	bool _saving;
	bool _fullNoted;
	float _adoptedFrame = -1f;
	bool _adoptAgain;
	Guid _breaking;
	string _breakingFor = "";
	SuperuserPropProtectionRules _rules = new SuperuserPropProtectionRules();
	List<SuperuserPropProtectionProp> _passing = new List<SuperuserPropProtectionProp>();
	List<BBox> _bodies = new List<BBox>();
	Dictionary<string, float> _noticedAt = new Dictionary<string, float>();
	HashSet<string> _owners = new HashSet<string>();

	public bool Running { get; private set; }
	public SuperuserPropProtectionSettings Settings { get; private set; } = new SuperuserPropProtectionSettings();
	public SuperuserPropProtectionProps Props { get; private set; } = new SuperuserPropProtectionProps();
	public SuperuserPropProtectionBuddies Buddies { get; private set; } = new SuperuserPropProtectionBuddies();
	public SuperuserPropProtectionDepartures Departures { get; private set; } = new SuperuserPropProtectionDepartures();

	public static long Now() => SuperuserUtc.Seconds( DateTime.UtcNow );

	/// <summary>Why the saved buddy list couldn't be read (buddies can't change then, so it isn't overwritten); null when fine.</summary>
	public string BuddiesProblem { get; private set; }

	public void Begin( SuperuserPropProtectionBuddies buddies, string buddiesProblem )
	{
		Buddies = buddies;
		BuddiesProblem = buddiesProblem;
		Settings.Read();
		Running = true;
		_shielding = Settings.GuardDamage;
		if ( _shielding ) Props.ShieldAll();
		NoteAbsentOwners();
	}

	/// <summary>The module stopped: every prop gets its health back and loses our tags; ownership is kept for a restart.</summary>
	public void End()
	{
		Running = false;
		_shielding = false;
		_saving = false;
		Props.FinishCleanup( true );
		Props.ReleaseAll();
	}

	public void Update( SuperuserPropProtectionNet net )
	{
		if ( !Running ) return;
		var scene = net.Scene;
		if ( _saving ) AfterSave( scene );
		if ( _adoptAgain )
		{
			// more tool actions came in the frame of the last pass: one more pass covers them all
			_adoptAgain = false;
			_adoptedFrame = Time.Now;
			if ( Settings.GuardDamage ) Props.AdoptHealth();
		}

		StepShields();
		if ( RealTime.Now - _passedAt >= PassSeconds )
		{
			_passedAt = RealTime.Now;
			StepPassing( scene );
		}

		if ( RealTime.Now - _aimedAt >= AimSeconds )
		{
			_aimedAt = RealTime.Now;
			StepAims( scene );
		}

		if ( RealTime.Now - _departedAt >= DepartureSeconds )
		{
			_departedAt = RealTime.Now;
			CleanDeparted();
		}

		Props.StepCleanup( this );
		_rules.Sweep( this, net );
	}

	// ---- Who may touch what

	/// <summary>Whether the player may physgun, carry, tool or damage this object.</summary>
	public bool MayTouch( Connection actor, SuperuserPropProtectionProp record ) => MayTouch( actor, record, "all" );

	public bool MayTouch( Connection actor, SuperuserPropProtectionProp record, string part )
	{
		if ( record is null || !record.IsOwned ) return true;
		if ( actor is null ) return false;
		var id = actor.SteamId.ToString();
		var share = Settings.BuddyShare ?? "all";
		var buddy = Settings.BuddiesOn && Buddies.Has( record.Owner, id ) && (share == "all" || share == part || part == "all");
		return id == record.Owner || buddy || MayBypass( actor, record.Owner );
	}

	/// <summary>Whether the player outranks the owner (per the immunity rules) and holds propprotection.bypass.</summary>
	public bool MayBypass( Connection actor, string owner ) => Superuser.MayAct( actor, Bypass, owner );

	/// <summary>
	/// Whether the player behind this attacker may damage the prop: the attacker itself, or whoever Sandbox blames for it
	/// (who held or threw a prop in the last seconds, a vehicle's driver), never a prop's owner as such (a griefer could
	/// knock one of Lisa's props into another). Gone (a player who died, a prop that broke): nobody.
	/// </summary>
	public bool MayDamage( GameObject attacker, SuperuserPropProtectionProp record )
	{
		var player = Blamed( attacker );
		return player is not null && MayTouch( player.Network.Owner, record );
	}

	/// <summary>The Steam ID of the player behind this attacker (see <see cref="MayDamage"/>); "" for nobody.</summary>
	public string PlayerId( GameObject attacker )
	{
		var player = Blamed( attacker );
		var connection = player is null ? null : player.Network.Owner;
		return connection is null ? "" : connection.SteamId.ToString();
	}

	static Player Blamed( GameObject attacker )
	{
		if ( !attacker.IsValid() ) return null;
		var root = attacker.Root;
		if ( root is null ) return null;
		var player = root.Components.Get<Player>();
		if ( player is null )
		{
			// No fall or crush tag, so Sandbox never reads the victim: the attacker stands in for it
			var blame = new DamageInfo( 0f, attacker, null );
			player = DamageBlame.Find( blame, attacker );
		}
		return player.IsValid() ? player : null;
	}

	/// <summary>The player object of an online player, by Steam ID; null when they aren't in the game.</summary>
	public GameObject PlayerObject( string steamId )
	{
		var connection = Online( steamId );
		var player = connection is null ? null : Player.FindForConnection( connection );
		return player.IsValid() ? player.GameObject : null;
	}

	// ---- Ownership

	/// <summary>
	/// Records an object as this player's: its networked hook names them on every machine from now on, and it is
	/// shielded when damage protection is on. Null when the records are full (noted once in the log).
	/// </summary>
	public SuperuserPropProtectionProp Own( GameObject root, Connection owner )
	{
		var record = Props.Ensure( root );
		if ( record is null )
		{
			NoteFull();
			return null;
		}

		var id = owner.SteamId.ToString();
		if ( record.Owner != id )
		{
			record.Owner = id;
			record.OwnerName = owner.DisplayName;
		}

		SuperuserPropProtectionHook.Claim( root, id );
		if ( Settings.GuardDamage ) Props.Shield( record );
		return record;
	}

	void NoteFull()
	{
		if ( _fullNoted ) return;
		_fullNoted = true;
		Log.Warning( $"Superuser: prop protection holds {SuperuserPropProtectionProps.MaximumProps} objects, its most: new spawns are refused until some are removed (/cleanprops)." );
	}

	/// <summary>A player finished joining: back within the grace period, their props are theirs again (Sandbox's ownership too, which forgot them when they left).</summary>
	public void Joined( Connection player )
	{
		var id = player.SteamId.ToString();
		if ( !Departures.IsAway( id ) ) return;
		Departures.Returned( id );
		foreach ( var record in Props.OwnedBy( id ) )
		{
			record.OwnerName = player.DisplayName;
			Ownable.Set( record.Root, player );
			if ( Settings.GuardDamage ) Props.Shield( record );
		}
	}

	/// <summary>A player left: their props stay protected, and their grace period starts.</summary>
	public void Left( Connection player )
	{
		var id = player.SteamId.ToString();
		if ( Props.CountOwnedBy( id ) > 0 && !Departures.IsAway( id ) ) Departures.Left( id, Now() );
	}

	// At start: owners who left while the module was off start their grace period now (joins and leaves come as
	// events from then on)
	void NoteAbsentOwners()
	{
		Props.Owners( _owners );
		foreach ( var id in _owners )
			if ( !Departures.IsAway( id ) && Online( id ) is null ) Departures.Left( id, Now() );
	}

	// Grace periods that ran out: the props go, or lose their owner (anyone may touch them), per the setting
	void CleanDeparted()
	{
		if ( Props.Cleaning ) return;
		if ( Settings.AfterLeave == SuperuserPropProtectionSettings.AfterLeaveUnlock )
		{
			foreach ( var id in Departures.TakeDue( Now(), Settings.CleanupSeconds ) )
			{
				var unlocked = Props.Disown( id );
				if ( unlocked > 0 ) Log.Info( $"Superuser: unlocked {unlocked} props of {id}, who left {Settings.CleanupSeconds / 60} min ago." );
			}
			return;
		}

		var owner = Departures.FirstDue( Now(), Settings.CleanupSeconds );
		if ( owner is null ) return;
		if ( Props.QueueCleanup( null, "departed", owner, $"player {owner} left" ) == 0 ) Departures.Returned( owner );
	}

	// ---- Damage shield

	// Damage protection turned on shields everything at once; turned off, everything gets its health back
	void StepShields()
	{
		if ( Settings.GuardDamage )
		{
			if ( !_shielding ) Props.ShieldAll();
			_shielding = true;
			Props.StepShields( this );
		}
		else if ( _shielding )
		{
			_shielding = false;
			Props.UnshieldAll();
		}
	}

	// A shielded prop takes no damage at all, so a player allowed to damage it gets it opened (real health) while
	// they aim a weapon at it: their first shot or swing counts like on any prop. Others' hits while it is open are
	// undone (see SuperuserPropProtectionProps).
	void StepAims( Scene scene )
	{
		if ( !Settings.GuardDamage ) return;
		var count = 0;
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( ++count > MaximumPlayers ) break;
			if ( !Armed( player ) ) continue;
			var eye = player.EyeTransform;
			var trace = scene.Trace.Ray( eye.Position, eye.Position + eye.Rotation.Forward * AimDistance ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
			if ( !trace.Hit || trace.GameObject is null ) continue;
			var record = Props.Get( trace.GameObject.Root );
			if ( record is not null && record.Shielded && MayTouch( player.Network.Owner, record ) ) Props.Open( record );
		}
	}

	// Holding something that hurts (not the physgun, toolgun or camera)
	static bool Armed( Player player )
	{
		var inventory = player.Components.Get<PlayerInventory>();
		var weapon = inventory is null ? null : inventory.ActiveWeapon;
		return weapon is not null && !(weapon is ScreenWeapon) && !(weapon is CameraWeapon);
	}

	// ---- Spawning

	/// <summary>Refuses spawns near the record cap (nothing new may stand unprotected; see Crowded), pastes when the duplicator is blocked for the rank, and blocked models and entities.</summary>
	public void Spawning( Global.ISpawnEvents.SpawnData e )
	{
		var spawner = e.Spawner;
		var player = e.Player;
		if ( spawner is null || player is null ) return;
		var crowded = Crowded( player );
		if ( crowded is not null )
		{
			e.Cancelled = true;
			Notice( player, crowded );
			return;
		}

		_fullNoted = false;
		if ( spawner is DuplicatorSpawner )
		{
			if ( !SuperuserPropProtectionBlocklist.BlocksTool( Settings.Blocked( SuperuserPropProtectionSettings.BlockedTools, player ), "DuplicatorTool" ) ) return;
			e.Cancelled = true;
			Notice( player, "The duplicator is blocked for your rank." );
			return;
		}

		string key;
		if ( spawner is PropSpawner || spawner is MountSpawner ) key = SuperuserPropProtectionSettings.BlockedModels;
		else if ( spawner is EntitySpawner || spawner is MountPrefabSpawner ) key = SuperuserPropProtectionSettings.BlockedEntities;
		else return;

		if ( !SuperuserPropProtectionBlocklist.Blocks( Settings.Blocked( key, player ), spawner.Data ) ) return;
		e.Cancelled = true;
		Notice( player, $"You can't spawn {spawner.DisplayName}: it's blocked for your rank." );
	}

	// Near the cap a player at or above their share (the records left for everyone online) is refused; the rest still
	// spawn into the reserve. Only a full table refuses everyone. Null when the spawn may go ahead
	string Crowded( Connection player )
	{
		var count = Props.Count;
		var limit = SuperuserPropProtectionProps.MaximumProps;
		if ( count < limit - ReserveProps ) return null;
		if ( Props.IsFull )
		{
			NoteFull();
			return $"You can't spawn anything right now: prop protection is full ({limit} objects). Remove some first.";
		}

		var owned = Props.CountOwnedBy( player.SteamId.ToString() );
		var share = (limit - ReserveProps) / Math.Max( 1, Connection.All.Count );
		if ( owned < share ) return null;
		return $"You can't spawn more: you have {owned} objects, your share while the server is this full. Remove some first.";
	}

	/// <summary>
	/// Owns what was spawned (anything that can't be owned, the records being full, is removed), removes blocked models
	/// and entities (duplicator pastes included), takes the pass-through tag off pasted copies, and ghosts what landed in
	/// a player.
	/// </summary>
	public void Spawned( Global.ISpawnEvents.PostSpawnData e )
	{
		var player = e.Player;
		var objects = e.Objects;
		if ( player is null || objects is null ) return;
		var models = Settings.Blocked( SuperuserPropProtectionSettings.BlockedModels, player );
		var entities = Settings.Blocked( SuperuserPropProtectionSettings.BlockedEntities, player );
		var paste = e.Spawner is DuplicatorSpawner;
		var blocked = 0;
		var refused = 0;
		var accepted = 0;
		var count = 0;
		foreach ( var spawned in objects )
		{
			if ( ++count > MaximumSpawned ) break;
			if ( !spawned.IsValid() || spawned.IsDestroyed ) continue;
			var root = spawned.Root;
			if ( root.IsDestroyed ) continue;
			if ( HasBlockedModel( root, models ) || SuperuserPropProtectionBlocklist.BlocksPrefab( entities, root.PrefabInstanceSource ) )
			{
				root.Destroy();
				blocked++;
				continue;
			}

			if ( paste ) Unpass( root );
			var record = Own( root, player );
			if ( record is null )
			{
				root.Destroy();
				refused++;
				continue;
			}

			if ( !record.SpawnCounted )
			{
				record.SpawnCounted = true;
				accepted++;
			}
			if ( Settings.GhostSpawns && InsidePlayer( root ) ) record.Ghost = true;
			if ( record.Ghost ) SuperuserPropProtectionProps.SetPass( record, true );
		}

		if ( accepted > 0 ) Props.Activity.Spawned( Now(), player.SteamId.ToString(), accepted );
		if ( blocked > 0 ) Notice( player, $"{blocked} blocked {(blocked == 1 ? "object was" : "objects were")} removed from what you spawned." );
		if ( refused > 0 ) Superuser.Notify( player, $"{refused} {(refused == 1 ? "object was" : "objects were")} removed: prop protection is full. Remove some first." );
	}

	// A copy saved or duplicated while it passed through players keeps the tag: only camera entities carry it for real
	static void Unpass( GameObject root )
	{
		var tag = SuperuserPropProtectionProps.PassTag;
		if ( !root.Tags.Has( tag ) || root.Components.Get<CameraEntity>() is not null ) return;
		root.Tags.Remove( tag );
		if ( root.Network.Active ) root.Network.Refresh();
	}

	static bool HasBlockedModel( GameObject root, List<string> models )
	{
		if ( models.Count == 0 ) return false;
		foreach ( var body in root.Components.GetAll<Prop>( FindMode.EverythingInSelfAndDescendants ) )
		{
			var model = body.Model;
			if ( model is not null && SuperuserPropProtectionBlocklist.Blocks( models, model.ResourcePath ) ) return true;
		}

		return false;
	}

	// ---- Tools

	/// <summary>
	/// Tools blocked for the player's rank are refused here, on the host. Which object a tool acts on isn't part of
	/// Sandbox's tool event: others' props are refused when the tool selects them (the prop's hook, on the player's
	/// machine, from the eyes or the inspector cursor alike, and on the host for its own player).
	/// </summary>
	public void Tooling( IToolActionEvents.ActionData e )
	{
		var player = e.Player;
		var tool = e.Tool;
		if ( player is null || tool is null ) return;
		var type = tool.TypeDescription is null ? "" : tool.TypeDescription.ToString();
		if ( !SuperuserPropProtectionBlocklist.BlocksTool( Settings.Blocked( SuperuserPropProtectionSettings.BlockedTools, player ), type ) ) return;
		e.Cancelled = true;
		Notice( player, $"The {tool.Name} tool is blocked for your rank." );
	}

	/// <summary>A tool (an addon's unbreakable/health tool) may just have given a closed shield health: adopt it now, before anyone's shot lands.</summary>
	public void Tooled( IToolActionEvents.PostActionData e )
	{
		if ( !Settings.GuardDamage ) return;
		if ( _adoptedFrame == Time.Now ) _adoptAgain = true;
		else
		{
			_adoptedFrame = Time.Now;
			Props.AdoptHealth();
		}
	}

	// ---- Prop kills and passing through players

	/// <summary>A shielded prop breaking from a fire whose igniter died or left (Steam ID), for the length of its explosion; empty after.</summary>
	public void Breaking( Guid prop, string igniter )
	{
		_breaking = prop;
		_breakingFor = igniter;
	}

	// That explosion hurting another player while PvP is off: Sandbox would refuse it had the igniter an object to blame
	bool AbsentIgniterPvp( GameObject victim, DamageInfo info )
	{
		if ( _breakingFor == "" || ServerSettings.AllowPvp ) return false;
		// any weapon: the bracket spans only Kill's synchronous call tree, which is that explosion and the chain it sets off
		var player = victim.Components.Get<Player>();
		var connection = player is null ? null : player.Network.Owner;
		return connection is not null && connection.SteamId.ToString() != _breakingFor;
	}

	/// <summary>A physgun or hand let go of (or took) an object; prop kills count while held and for a while after.</summary>
	public void Handled( GameObject root, bool held )
	{
		var record = Props.Ensure( root );
		if ( record is null ) return;
		record.Held = held;
		if ( !held ) record.DroppedAt = RealTime.Now;
		if ( held && Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillPassThrough ) SuperuserPropProtectionProps.SetPass( record, true );
	}

	/// <summary>
	/// A joined player's physgun holds the object: Sandbox only asks the host's grab check every tick (their pick-up runs
	/// on their own machine), so the hold counts while those keep coming; the drop arrives as usual.
	/// </summary>
	public void Grabbing( GameObject root )
	{
		var record = Props.Ensure( root );
		if ( record is null ) return;
		record.GrabSeenAt = RealTime.Now;
		if ( Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillPassThrough ) SuperuserPropProtectionProps.SetPass( record, true );
	}

	/// <summary>An object hitting a player: no damage when a player held or threw it recently (or Sandbox blames one); and PvP-off for a fire's explosion whose igniter is gone.</summary>
	public void Damaging( Component.IDamageable.DamageEvent e )
	{
		var victim = e.Victim;
		var info = e.DamageInfo;
		if ( !victim.IsValid() || info is null ) return;
		if ( AbsentIgniterPvp( victim, info ) )
		{
			e.Cancelled = true;
			return;
		}

		if ( Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillOff ) return;
		if ( victim.Components.Get<Player>() is null || !info.Tags.Has( "impact" ) ) return;
		var attacker = info.Attacker;
		if ( !attacker.IsValid() ) return;
		var root = attacker.Root;
		if ( root.Components.Get<Player>() is not null ) return;
		var record = Props.Get( root );
		var handled = record is not null && record.IsRecent( RealTime.Now, Settings.PropKillWindow );
		var instigator = e.Instigator;
		// a body a player's blast flung (the Gameplay module tags it) is their hit, but no deliberate throw
		var flung = root.Tags.Has( FlungTag );
		var blamed = !flung && instigator.IsValid() && instigator.Id != victim.Id && instigator.Components.Get<Player>() is not null;
		if ( handled || blamed ) e.Cancelled = true;
	}

	void StepPassing( Scene scene )
	{
		Props.Passing( _passing, Settings.PropKillWindow );
		if ( _passing.Count == 0 ) return;
		Bodies( scene );
		var passThrough = Settings.PropKillMode == SuperuserPropProtectionSettings.PropKillPassThrough;
		foreach ( var record in _passing )
		{
			if ( !record.Root.IsValid() ) continue;
			if ( record.Ghost && !Overlaps( record.Root.GetBounds() ) ) record.Ghost = false;
			var recent = record.IsRecent( RealTime.Now, Settings.PropKillWindow );
			SuperuserPropProtectionProps.SetPass( record, (record.Ghost && Settings.GhostSpawns) || (passThrough && recent) );
		}
	}

	// ---- Saves

	/// <summary>Sandbox is about to capture the world for a save: real health and no tags of ours go into it.</summary>
	public void BeforeSave()
	{
		_saving = true;
		Props.ReleaseForSave();
	}

	/// <summary>The save was written (or, called from the next update, failed): every shield and pass-through back at once.</summary>
	public void AfterSave( Scene scene )
	{
		_saving = false;
		if ( Settings.GuardDamage ) Props.ShieldAll();
		StepPassing( scene );
	}

	bool InsidePlayer( GameObject root )
	{
		Bodies( root.Scene );
		return Overlaps( root.GetBounds() );
	}

	void Bodies( Scene scene )
	{
		_bodies.Clear();
		foreach ( var player in scene.GetAllComponents<Player>() )
		{
			if ( _bodies.Count >= MaximumPlayers ) break;
			_bodies.Add( player.GameObject.GetBounds() );
		}
	}

	bool Overlaps( BBox box )
	{
		foreach ( var body in _bodies )
		{
			if ( box.Mins.x <= body.Maxs.x && box.Maxs.x >= body.Mins.x && box.Mins.y <= body.Maxs.y && box.Maxs.y >= body.Mins.y
				&& box.Mins.z <= body.Maxs.z && box.Maxs.z >= body.Mins.z ) return true;
		}

		return false;
	}

	// ---- Helpers

	/// <summary>A chat line for the player, at most one every few seconds (refusals can repeat every frame).</summary>
	public void Notice( Connection player, string text )
	{
		var id = player.SteamId.ToString();
		if ( _noticedAt.ContainsKey( id ) && RealTime.Now - _noticedAt[id] < NoticeSeconds ) return;
		if ( _noticedAt.Count >= MaximumNoticed ) _noticedAt.Clear();
		_noticedAt[id] = RealTime.Now;
		Superuser.Notify( player, text );
	}

	public static Connection Online( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return connection;
		return null;
	}
}

/// <summary>
/// The host's record of every owned object (and of unowned props while they matter for prop kills): who owns it, the
/// damage shield, and the pass-through tag. Sandbox's props raise no damage event a hit could be cancelled in, so the
/// shield keeps a prop's health at 0, which Sandbox's props take as unbreakable (no damage, fire or explosion). Opened
/// (an allowed player aims at it or hits it) it holds its real health plus <see cref="Buffer"/>, so no single hit
/// breaks it: each frame an allowed player's damage is taken off the real health (breaking it at 0) and anyone else's
/// is put back. A shielded root carries <see cref="ShieldTag"/>, so a copy of one (a dupe) is known to hold fake health;
/// saves get the real health (<see cref="ReleaseForSave"/>).
/// </summary>
public sealed class SuperuserPropProtectionProps
{
	public const int MaximumProps = 8192;
	const int InspectionsPerFrame = 64;
	const int CleanupPerFrame = 12;
	const int MaximumOpen = 256;
	const float OpenSeconds = 3f;

	/// <summary>An unowned record is forgotten once it hasn't mattered for prop kills this long.</summary>
	const float IdleSeconds = 60f;

	/// <summary>Health an open prop holds on top of its real health: above the inspector's Break (999999).</summary>
	const float Buffer = 1000000f;

	/// <summary>
	/// The only tag Sandbox's collision rules (ProjectSettings/Collision.config) set to ignore players and nothing else
	/// ("camera_entity" vs "player": Ignore), so a tagged prop passes through players and still hits the world and props.
	/// </summary>
	public const string PassTag = "camera_entity";

	/// <summary>On a shielded root (host only): its health is the shield's, so a copy's 0 means "shielded", not "unbreakable".</summary>
	public const string ShieldTag = "superuser_shield";

	Dictionary<Guid, SuperuserPropProtectionProp> _byId = new Dictionary<Guid, SuperuserPropProtectionProp>();
	List<SuperuserPropProtectionProp> _all = new List<SuperuserPropProtectionProp>();
	List<SuperuserPropProtectionProp> _open = new List<SuperuserPropProtectionProp>();
	int _cursor;

	// Keep the original record and owner, not just a GUID that a save could reuse.
	List<SuperuserPropProtectionProp> _pending = new List<SuperuserPropProtectionProp>();
	List<string> _pendingOwners = new List<string>();
	Dictionary<string, bool> _allowed = new Dictionary<string, bool>();
	Connection _caller;
	string _category;
	string _source;
	string _description;
	int _removed;

	public bool Cleaning => _pending.Count > 0;
	public int RemovalVersion { get; private set; }

	public SuperuserPropProtectionActivity Activity { get; private set; } = new SuperuserPropProtectionActivity();
	public int Count => _all.Count;
	public bool IsFull => _all.Count >= MaximumProps;

	public SuperuserPropProtectionProp Get( GameObject root ) => root is not null && _byId.ContainsKey( root.Id ) ? _byId[root.Id] : null;

	/// <summary>The record of a root, made when there is room; null when full.</summary>
	public SuperuserPropProtectionProp Ensure( GameObject root )
	{
		var record = Get( root );
		if ( record is not null || IsFull ) return record;
		record = new SuperuserPropProtectionProp( root );
		record.Body = root.Components.Get<Prop>();
		record.Slot = _all.Count;
		_byId[root.Id] = record;
		_all.Add( record );
		return record;
	}

	/// <summary>A copy of the records of one owner's objects that still exist.</summary>
	public List<SuperuserPropProtectionProp> OwnedBy( string owner )
	{
		var owned = new List<SuperuserPropProtectionProp>();
		foreach ( var record in _all )
			if ( record.Owner == owner && Live( record ) ) owned.Add( record );
		return owned;
	}

	/// <summary>Every owner with an object still in the world.</summary>
	public void Owners( HashSet<string> into )
	{
		into.Clear();
		foreach ( var record in _all )
			if ( Live( record ) ) into.Add( record.Owner );
	}

	static bool Live( SuperuserPropProtectionProp record ) => record.IsOwned && record.Root.IsValid() && !record.Root.IsDestroyed;

	/// <summary>One pass over live owned records, including departed players.</summary>
	public void CountOwners( Dictionary<string, int> counts )
	{
		counts.Clear();
		foreach ( var record in _all )
		{
			if ( !Live( record ) || !Standalone( record.Root ) ) continue;
			var id = record.Owner;
			counts[id] = counts.ContainsKey( id ) ? counts[id] + 1 : 1;
		}
	}

	/// <summary>Count every awake, movable physics body under a tracked root, not just one per prop.</summary>
	public void CountAwake( Dictionary<string, int> counts )
	{
		counts.Clear();
		foreach ( var body in Game.ActiveScene.PhysicsWorld.Bodies )
		{
			if ( !body.Enabled || !body.MotionEnabled || body.Sleeping ) continue;
			var go = body.GameObject;
			if ( !go.IsValid() || go.IsDestroyed ) continue;
			var record = Get( go.Root );
			if ( record is null || !Live( record ) ) continue;
			var id = record.Owner;
			counts[id] = counts.ContainsKey( id ) ? counts[id] + 1 : 1;
		}
	}

	/// <summary>Live copies by owner, so a viewer's hidden players can be excluded before ranking models.</summary>
	public void CountModels( Dictionary<string, Dictionary<string, int>> counts )
	{
		counts.Clear();
		foreach ( var record in _all )
		{
			if ( !Live( record ) || !Standalone( record.Root ) ) continue;
			var path = ModelPath( record );
			if ( path == "" ) continue;
			var id = record.Owner;
			if ( !counts.ContainsKey( id ) ) counts[id] = new Dictionary<string, int>();
			var models = counts[id];
			models[path] = models.ContainsKey( path ) ? models[path] + 1 : 1;
		}
	}

	// The model of the prop itself. Never use a child renderer, a display name, or block-list wildcard matching for cleanup.
	static string ModelPath( SuperuserPropProtectionProp record )
	{
		var model = record.Body.IsValid() ? record.Body.Model : null;
		if ( model is null || string.IsNullOrWhiteSpace( model.ResourcePath ) ) return "";
		return SuperuserPropProtectionBlocklist.Path( model.ResourcePath );
	}

	public int CountOwnedBy( string owner )
	{
		var count = 0;
		foreach ( var record in _all )
			if ( record.Owner == owner && Live( record ) ) count++;
		return count;
	}

	/// <summary>Snapshot a command's targets while its audit is open. Never add later spawns to a running cleanup.</summary>
	public int QueueCleanup( Connection caller, string category, string source, string description )
	{
		if ( Cleaning ) return 0;
		var single = category == "owner" || category == "departed";
		if ( !single && (caller is null || (category != "props" && category != "model" && category != "npc" && category != "npcs")) ) return 0;
		if ( (single || category == "model" || category == "npc") != !string.IsNullOrEmpty( source ) ) return 0;

		_allowed.Clear();
		foreach ( var record in _all )
		{
			if ( single && record.Owner != source ) continue;
			if ( !Live( record ) || !Standalone( record.Root ) ) continue;
			if ( !single )
			{
				if ( !Matches( record, category, source ) ) continue;
				var id = record.Owner;
				if ( !_allowed.ContainsKey( id ) )
				{
					_allowed[id] = MayClean( caller, id, true );
					if ( _allowed[id] ) Superuser.Target( id );
				}
				if ( !_allowed[id] ) continue;
			}
			_pending.Add( record );
			_pendingOwners.Add( record.Owner );
		}

		if ( !Cleaning ) return 0;
		_caller = caller;
		_category = category;
		_source = source;
		_description = description;
		_removed = 0;
		return _pending.Count;
	}

	static bool MayClean( Connection caller, string owner, bool voluntary )
	{
		if ( caller is null ) return true;
		if ( voluntary && owner == caller.SteamId.ToString() ) return true;
		return !Superuser.IsHidden( owner, caller ) && Superuser.MayAct( caller, SuperuserPropProtectionModule.CleanPermission, owner );
	}

	static bool Matches( SuperuserPropProtectionProp record, string category, string source )
	{
		var npc = record.Root.Components.Get<BaseNpc>();
		if ( category == "props" ) return npc is null && record.Body.IsValid() && !IsWeapon( record.Root );
		if ( category == "model" ) return npc is null && ModelPath( record ) == source;
		if ( npc is null || !npc.Active ) return false;
		var prefab = npc.GameObject.PrefabInstanceSource;
		return category == "npcs" || source == (string.IsNullOrEmpty( prefab ) ? npc.ToString() : prefab);
	}

	// A seated player or another tracked object may have become a child since the command.
	bool Safe( SuperuserPropProtectionProp record )
	{
		var root = record.Root;
		if ( (root.Flags & (GameObjectFlags.Hidden | GameObjectFlags.DontDestroyOnLoad)) != (GameObjectFlags)0 ) return false;
		if ( root.Components.Get<Player>( FindMode.EverythingInSelfAndDescendants ) is not null
			|| root.Components.Get<PlayerData>( FindMode.EverythingInSelfAndDescendants ) is not null
			|| root.Components.Get<MapInstance>( FindMode.EverythingInSelfAndDescendants ) is not null ) return false;
		foreach ( var go in root.GetAllObjects( false ) )
		{
			if ( go.Id != record.Id && _byId.ContainsKey( go.Id ) ) return false;
			var ownable = go.Components.Get<Ownable>( FindMode.EverythingInSelf );
			var current = ownable is null ? null : ownable.Owner;
			if ( current is not null && current.SteamId.ToString() != record.Owner ) return false;
		}
		return true;
	}

	public void StepCleanup( SuperuserPropProtectionState state )
	{
		if ( !Cleaning || !SuperuserHost.IsHostMachine() ) return;
		var departed = _category == "departed";
		var single = departed || _category == "owner";
		if ( departed && (state.Settings.AfterLeave != SuperuserPropProtectionSettings.AfterLeaveRemove
			|| !state.Departures.Due( _source, SuperuserPropProtectionState.Now(), state.Settings.CleanupSeconds )) )
		{
			FinishCleanup( true );
			return;
		}
		if ( _caller is not null && (Connection.Find( _caller.Id ) is null || !Superuser.Has( _caller, SuperuserPropProtectionModule.CleanPermission )
			|| (!single && !Superuser.Has( _caller, SuperuserPropProtectionModule.OwnerPermission ))) )
		{
			FinishCleanup( true );
			return;
		}

		_allowed.Clear();
		var removed = 0;
		for ( var i = 0; i < CleanupPerFrame && Cleaning; i++ )
		{
			var index = _pending.Count - 1;
			var record = _pending[index];
			var owner = _pendingOwners[index];
			_pending.RemoveAt( index );
			_pendingOwners.RemoveAt( index );
			if ( record.Slot < 0 || record.Owner != owner || !Live( record ) || !Standalone( record.Root ) ) continue;
			if ( !_allowed.ContainsKey( owner ) ) _allowed[owner] = MayClean( _caller, owner, !single );
			if ( !_allowed[owner] || (!single && !Matches( record, _category, _source )) || !Safe( record ) ) continue;
			record.Root.Destroy();
			if ( !record.Root.IsDestroyed ) continue;
			Forget( record.Slot );
			removed++;
		}

		if ( removed > 0 )
		{
			_removed += removed;
			Activity.Removed( SuperuserPropProtectionState.Now(), removed );
		}
		if ( Cleaning ) return;
		if ( departed ) state.Departures.Returned( _source );
		FinishCleanup( false );
	}

	public void FinishCleanup( bool cancelled )
	{
		if ( _description is null ) return;
		var text = (cancelled ? "Cleanup stopped" : "Cleanup complete") + $" ({_description}): removed {_removed} objects.";
		Log.Info( "Superuser: " + text );
		if ( _caller is not null && Connection.Find( _caller.Id ) is not null ) Superuser.Notify( _caller, text );
		_pending.Clear();
		_pendingOwners.Clear();
		_caller = null;
		_description = null;
		if ( _removed > 0 ) CleanupComplete();
	}

	// During a long cleanup keep the shared one-second sampling interval, then refresh all open pages once.
	public void CleanupComplete()
	{
		RemovalVersion++;
		Superuser.MenuChanged( "propprotection.owners" );
		Superuser.MenuChanged( "propprotection.models" );
		Superuser.MenuChanged( "propprotection.events" );
	}

	/// <summary>Whether an object stands on its own in the world, not parented into anything (a picked-up weapon sits in its carrier's inventory).</summary>
	public static bool Standalone( GameObject root ) => root.Root.Id == root.Id;

	/// <summary>Dropped weapons are never owned through the Ownable scan: Sandbox names the dropper, but whoever picks one up carries it. Weapons spawned or pasted into the world are owned as usual.</summary>
	public static bool IsWeapon( GameObject root ) => root.Components.Get<BaseCombatWeapon>() is not null;

	/// <summary>Takes an owner's name off their objects (their shields too), so anyone may touch them; how many there were.</summary>
	public int Disown( string owner )
	{
		var count = 0;
		foreach ( var record in _all )
		{
			if ( record.Owner != owner ) continue;
			Unshield( record );
			record.Owner = "";
			record.OwnerName = "";
			if ( !record.Root.IsValid() ) continue;
			SuperuserPropProtectionHook.Claim( record.Root, "" );
			count++;
		}

		return count;
	}

	/// <summary>Forgets records whose object is gone, and unowned ones that stopped mattering for prop kills.</summary>
	public void Prune()
	{
		var now = RealTime.Now;
		for ( var i = _all.Count - 1; i >= 0; i-- )
		{
			var record = _all[i];
			var idle = !record.IsOwned && !record.TagAdded && !record.Ghost && !record.IsRecent( now, IdleSeconds ) && now - record.TrackedAt > IdleSeconds;
			if ( idle || !record.Root.IsValid() || record.Root.IsDestroyed ) Forget( i );
		}
	}

	public void ForgetDestroyed( GameObject root )
	{
		var record = Get( root );
		if ( record is not null && record.Root.IsDestroyed ) Forget( record.Slot );
	}

	void Forget( int index )
	{
		var record = _all[index];
		_byId.Remove( record.Id );
		Close( record );
		// No ordering contract: move the tail rather than shifting thousands of records for each removal.
		var last = _all.Count - 1;
		_all[index] = _all[last];
		_all[index].Slot = index;
		_all.RemoveAt( last );
		record.Slot = -1;
		if ( _cursor >= _all.Count ) _cursor = 0;
	}

	/// <summary>Gives every shield back its health and takes off our tags (the module stopping).</summary>
	public void ReleaseAll()
	{
		foreach ( var record in _all )
		{
			Unshield( record );
			record.Ghost = false;
			record.Held = false;
			record.GrabSeenAt = -1000f;
			record.DroppedAt = -1000f;
			SetPass( record, false );
		}

		_open.Clear();
	}

	/// <summary>Real health and no tags of ours on anything, for a save to capture; <see cref="ShieldAll"/> and the pass-through step put them back.</summary>
	public void ReleaseForSave()
	{
		foreach ( var record in _all )
		{
			Unshield( record );
			SetPass( record, false );
		}

		_open.Clear();
	}

	/// <summary>Shields every owned prop at once (the module starting, or a save captured): no gap a griefer could use.</summary>
	public void ShieldAll()
	{
		foreach ( var record in _all ) Shield( record );
	}

	// ---- Shield

	/// <summary>
	/// Shields an owned prop (once), keeping its real health. A copy of a shielded prop (a dupe, marked by
	/// <see cref="ShieldTag"/>) gets its real health back: above the buffer it was open, at 0 closed (its model's health).
	/// A prop at 0 without the mark is unbreakable (the Unbreakable tool, its model) and isn't shielded.
	/// </summary>
	public void Shield( SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		var root = record.Root;
		if ( record.Shielded || !record.IsOwned || !body.IsValid() ) return;
		var marked = root.Tags.Has( ShieldTag );
		var health = body.Health;
		if ( health > Buffer ) health -= Buffer;
		else if ( health <= 0f && marked ) health = ModelHealth( body );
		if ( health <= 0f )
		{
			if ( marked ) root.Tags.Remove( ShieldTag );
			return;
		}

		record.RealHealth = health;
		record.Shielded = true;
		record.IsOpen = false;
		if ( !body.IsOnFire )
		{
			record.Burning = false;
			record.FireAllowed = false;
		}

		body.Health = 0f;
		if ( !marked ) root.Tags.Add( ShieldTag );
	}

	public void Unshield( SuperuserPropProtectionProp record )
	{
		if ( !record.Shielded ) return;
		record.Shielded = false;
		Close( record );
		var body = record.Body;
		if ( body.IsValid() ) body.Health = record.RealHealth;
		if ( record.Root.IsValid() ) record.Root.Tags.Remove( ShieldTag );
	}

	public void UnshieldAll()
	{
		foreach ( var record in _all ) Unshield( record );
		_open.Clear();
	}

	/// <summary>One frame of the shield: every open prop, and the next few closed ones in turn.</summary>
	public void StepShields( SuperuserPropProtectionState state )
	{
		for ( var i = _open.Count - 1; i >= 0; i-- ) FollowOpen( state, _open[i] );
		var count = Math.Min( InspectionsPerFrame, _all.Count );
		for ( var i = 0; i < count; i++ )
		{
			if ( _cursor >= _all.Count ) _cursor = 0;
			var record = _all[_cursor];
			_cursor++;
			if ( !record.Shielded ) Shield( record );
			else if ( !record.IsOpen ) InspectClosed( state, record );
		}
	}

	// A closed shield can't break or explode, so nothing reads its attacker until it opens. It notices: health written
	// from outside (the Unbreakable tool's "make breakable"), which becomes its real health; a fire (only the inspector's
	// Ignite lights a closed prop), which burns it
	// down; and the attacker of a hit (Sandbox sets it even when the prop takes no damage): an allowed one opens it
	// (that hit itself is lost: StepAims opens it before an aimed shot, not before splash or a throw)
	void InspectClosed( SuperuserPropProtectionState state, SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !body.IsValid() ) return;
		Adopt( record );
		if ( body.IsOnFire && record.Burning && record.FireAllowed )
		{
			// an allowed fire closed by a re-shield (a save, a module toggle) keeps burning it down
			Open( record );
			return;
		}

		if ( body.IsOnFire && !record.Burning )
		{
			Open( record );
			if ( record.IsOpen ) Ignited( state, record, true, null );
			return;
		}

		var attacker = body.LastAttacker;
		if ( attacker is null ) return;
		body.LastAttacker = null;
		if ( state.MayDamage( attacker, record ) ) Open( record );
	}

	/// <summary>Every closed shield takes health written from outside as its real health now: called right after every tool action, so a prop a tool makes breakable is never open to anyone's shots.</summary>
	public void AdoptHealth()
	{
		foreach ( var record in _all )
		{
			if ( record.Shielded && !record.IsOpen ) Adopt( record );
			else if ( !record.Shielded && record.IsOwned ) Shield( record );
		}
	}

	static void Adopt( SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !body.IsValid() || body.Health <= 0f ) return;
		record.RealHealth = body.Health > Buffer ? body.Health - Buffer : body.Health;
		body.Health = 0f;
	}

	/// <summary>Opens a shielded prop for a few seconds (longer while it is opened again): see the class summary.</summary>
	public void Open( SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !record.Shielded || !body.IsValid() ) return;
		record.OpenUntil = RealTime.Now + OpenSeconds;
		if ( record.IsOpen || _open.Count >= MaximumOpen ) return;
		body.LastAttacker = null;
		body.Health = record.RealHealth + Buffer;
		record.LastHealth = body.Health;
		if ( !record.FireAllowed ) record.Burning = body.IsOnFire;
		record.IsOpen = true;
		_open.Add( record );
	}

	// While open, read once a frame (the attacker is cleared, so it names this frame's last hit; a kill gets it back in
	// Break): a fire, the Unbreakable tool, or a hit. An allowed hit (or a fire one lit) comes off the real health,
	// anyone else's is put back
	void FollowOpen( SuperuserPropProtectionState state, SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !body.IsValid() || !record.Shielded )
		{
			Close( record );
			return;
		}

		var attacker = body.LastAttacker;
		body.LastAttacker = null;
		var health = body.Health;
		if ( body.IsOnFire && !record.Burning ) Ignited( state, record, attacker is null || state.MayDamage( attacker, record ), attacker );
		else if ( health <= 0f )
		{
			MadeUnbreakable( record );
			return;
		}
		else if ( health != record.LastHealth && health == ModelHealth( body ) )
		{
			record.RealHealth = health;
			body.Health = health + Buffer;
		}
		else if ( health < record.LastHealth && Hurt( state, record, attacker ) ) return;

		record.LastHealth = body.Health;
		if ( RealTime.Now < record.OpenUntil ) return;
		body.Health = 0f;
		Close( record );
	}

	// The frame's drop in health: an allowed attacker's (or an allowed fire's) comes off the real health and keeps it
	// open, breaking it at 0 (true: it's gone); anyone else's is put back
	bool Hurt( SuperuserPropProtectionState state, SuperuserPropProtectionProp record, GameObject attacker )
	{
		var body = record.Body;
		var allowed = attacker is null ? record.FireAllowed : state.MayDamage( attacker, record );
		if ( !allowed )
		{
			body.Health = record.LastHealth;
			return false;
		}

		record.RealHealth -= record.LastHealth - body.Health;
		record.OpenUntil = RealTime.Now + OpenSeconds;
		if ( record.RealHealth > 0f ) return false;
		var killer = attacker;
		if ( killer is null && record.IgniterId != "" ) killer = state.PlayerObject( record.IgniterId );
		Break( state, record, killer );
		return true;
	}

	// Sandbox set it on fire (its health becomes its model's, about): lit by someone allowed it burns down as usual,
	// credited to them (or the owner, for the inspector's Ignite; by Steam ID, as they may die or leave before it
	// breaks); lit by anyone else it burns harmlessly
	static void Ignited( SuperuserPropProtectionState state, SuperuserPropProtectionProp record, bool allowed, GameObject attacker )
	{
		var body = record.Body;
		record.Burning = true;
		record.FireAllowed = allowed;
		if ( allowed ) record.IgniterId = attacker is not null ? state.PlayerId( attacker ) : record.Owner;
		if ( allowed && body.Health > 0f && body.Health < Buffer ) record.RealHealth = body.Health;
		body.Health = record.RealHealth + Buffer;
	}

	// Its health went to 0 while open: the Unbreakable tool (damage can't get through the buffer). It stays that way,
	// unshielded, until something gives it health again
	void MadeUnbreakable( SuperuserPropProtectionProp record )
	{
		Close( record );
		record.Shielded = false;
		record.Burning = false;
		if ( record.Root.IsValid() ) record.Root.Tags.Remove( ShieldTag );
	}

	// An allowed player's damage used up the real health: it breaks as it would have (gibs, and an explosion credited
	// to them: Sandbox's explosion takes its attacker from LastAttacker). A fire's igniter who died or left has no
	// object to credit: the state refuses the explosion's damage to other players while PvP is off, as Sandbox would
	void Break( SuperuserPropProtectionState state, SuperuserPropProtectionProp record, GameObject attacker )
	{
		var body = record.Body;
		Close( record );
		record.Shielded = false;
		body.Health = 0f;
		body.LastAttacker = attacker;
		var damage = new DamageInfo();
		damage.Attacker = attacker;
		var absent = attacker is null && record.IgniterId != "";
		if ( !absent )
		{
			body.Kill( damage );
			return;
		}

		state.Breaking( record.Id, record.IgniterId );
		try
		{
			body.Kill( damage );
		}
		finally
		{
			state.Breaking( Guid.Empty, "" );
		}
	}

	// Off the open list (found by id: script objects can't be compared)
	void Close( SuperuserPropProtectionProp record )
	{
		if ( !record.IsOpen ) return;
		record.IsOpen = false;
		for ( var i = _open.Count - 1; i >= 0; i-- )
		{
			if ( _open[i].Id != record.Id ) continue;
			_open.RemoveAt( i );
			return;
		}
	}

	static float ModelHealth( Prop body )
	{
		var model = body.Model;
		return model is null ? 0f : model.Data.Health;
	}

	// ---- Passing through players

	/// <summary>Adds or takes away the pass-through tag; only a tag we added is ever taken away.</summary>
	public static void SetPass( SuperuserPropProtectionProp record, bool pass )
	{
		var root = record.Root;
		if ( !root.IsValid() ) return;
		if ( pass && !record.TagAdded && !root.Tags.Has( PassTag ) )
		{
			root.Tags.Add( PassTag );
			record.TagAdded = true;
		}
		else if ( !pass && record.TagAdded )
		{
			root.Tags.Remove( PassTag );
			record.TagAdded = false;
		}
		else return;

		if ( root.Network.Active ) root.Network.Refresh();
	}

	/// <summary>Records that need their pass-through looked at (ghosts, held and recently dropped props).</summary>
	public void Passing( List<SuperuserPropProtectionProp> into, float window )
	{
		into.Clear();
		var now = RealTime.Now;
		foreach ( var record in _all )
			if ( record.TagAdded || record.Ghost || record.IsRecent( now, window ) ) into.Add( record );
	}
}

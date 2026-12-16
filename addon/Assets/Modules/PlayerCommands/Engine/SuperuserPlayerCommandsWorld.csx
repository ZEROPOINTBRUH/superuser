/// <summary>
/// The player commands' state on the host: held (frozen and jailed) players, god mode, fires, return points, spawns,
/// slays waiting for spawn protection to end, who may join and the schedule. Enforced ten times a second: held players
/// who left their spot are put back, cages that were removed are built again. Holds are saved in the module's files
/// with every change and taken back when the module starts.
/// </summary>
public sealed class SuperuserPlayerCommandsWorld
{
	public const int MaximumAnnouncement = 300;
	public const int MaximumHeld = 128;
	public const int MaximumReturns = 256;
	public const float SlayWaitSeconds = 35f;
	const float EnforceSeconds = 0.1f;
	const float ScheduleSeconds = 1f;
	const float CorrectSeconds = 0.5f;
	const float FreezeSlack = 24f;

	Dictionary<string, SuperuserPlayerCommandsHeld> _held = new Dictionary<string, SuperuserPlayerCommandsHeld>();
	HashSet<string> _god = new HashSet<string>();
	Dictionary<string, Vector3> _returns = new Dictionary<string, Vector3>();
	Dictionary<string, float> _slays = new Dictionary<string, float>();
	Dictionary<string, string> _watching = new Dictionary<string, string>();
	Dictionary<string, float> _respawns = new Dictionary<string, float>();
	string _slaying = "";
	bool _heldChanged = true;
	float _enforcedAt = -100f;
	float _scheduledAt = -100f;

	public SuperuserPlayerCommandsFires Fires { get; private set; } = new SuperuserPlayerCommandsFires();
	public SuperuserPlayerCommandsSpawns Spawns { get; private set; } = new SuperuserPlayerCommandsSpawns();
	public SuperuserPlayerCommandsCleanup Cleanup { get; private set; } = new SuperuserPlayerCommandsCleanup();
	public SuperuserPlayerCommandsServer Server { get; private set; } = new SuperuserPlayerCommandsServer();
	public SuperuserPlayerCommandsIds Ids { get; private set; } = new SuperuserPlayerCommandsIds();

	public void Update( SuperuserPlayerCommandsNet net )
	{
		if ( !net.GameObject.IsDestroyed ) Cleanup.Step( net.Scene );
		if ( _heldChanged )
		{
			_heldChanged = false;
			net.Held = HeldText();
		}

		if ( RealTime.Now - _enforcedAt >= EnforceSeconds )
		{
			_enforcedAt = RealTime.Now;
			Enforce( net );
			Fires.Update();
			Slays();
			Respawns( net );
		}

		if ( RealTime.Now - _scheduledAt >= ScheduleSeconds )
		{
			_scheduledAt = RealTime.Now;
			Server.Tick( net );
		}
	}

	/// <summary>The object is going away: cages and fires go with it (holds stay saved and come back with the module).</summary>
	public void Release( SuperuserPlayerCommandsNet net )
	{
		foreach ( var held in _held.Values )
			if ( held.Cage.IsValid() ) held.Cage.Destroy();
		_held.Clear();
		Fires.Clear();
		net.Held = "";
	}

	// ---- Held players

	public SuperuserPlayerCommandsHeld Held( string steamId ) => _held.ContainsKey( steamId ) ? _held[steamId] : null;

	public bool IsFrozen( string steamId ) => _held.ContainsKey( steamId ) && _held[steamId].Frozen;

	public bool IsJailed( string steamId ) => _held.ContainsKey( steamId ) && _held[steamId].Jailed;

	/// <summary>The player's hold, made when missing; null when too many players are held already.</summary>
	public SuperuserPlayerCommandsHeld Hold( string steamId )
	{
		if ( _held.ContainsKey( steamId ) ) return _held[steamId];
		if ( _held.Count >= MaximumHeld ) return null;
		var held = new SuperuserPlayerCommandsHeld( steamId );
		_held[steamId] = held;
		return held;
	}

	// After a change to a hold: shares it, and forgets holds that hold nothing any more
	void HeldChanged( SuperuserPlayerCommandsHeld held )
	{
		if ( !held.Frozen && !held.Jailed )
		{
			if ( held.Cage.IsValid() ) held.Cage.Destroy();
			_held.Remove( held.SteamId );
		}

		_heldChanged = true;
	}

	/// <summary>
	/// Saves a changed hold and shares it; null when saved. When the save fails the hold goes back to <c>before</c>
	/// (a copy taken before the change) and the reason is returned.
	/// </summary>
	public string Commit( SuperuserPlayerCommandsHeld held, SuperuserPlayerCommandsHeld before )
	{
		var unsaved = SuperuserPlayerCommandsHoldFile.Save( _held.Values );
		if ( unsaved is not null ) held.Restore( before );
		HeldChanged( held );
		return unsaved;
	}

	/// <summary>
	/// Reads what the module saved (the join gate, the schedule, the holds) and turns away players the gate refuses who got
	/// in before it listened. Runs whenever a World is made, so no World ever runs (or saves) without its files.
	/// </summary>
	public void Load( Scene scene )
	{
		Fires.Clean( scene );
		Server.Load( SuperuserUtc.Seconds( DateTime.UtcNow ) );
		LoadHeld( scene );
		Server.GateFirstPlayers( scene );
	}

	/// <summary>
	/// Takes back the saved holds (after a module restart, a script reload or a server restart); their cages are built
	/// on the next enforcement. Holds saved on another map are placed where each player is next seen.
	/// </summary>
	void LoadHeld( Scene scene )
	{
		RemoveStrayCages( scene );
		var holds = SuperuserPlayerCommandsHoldFile.Load();
		if ( holds is null || holds.Count == 0 ) return;
		var sameMap = holds.Map == SuperuserPlayerCommandsServer.CurrentMap();
		foreach ( var record in holds.All() )
		{
			var held = Hold( record.SteamId );
			if ( held is null ) break;
			held.Frozen = record.Frozen;
			held.Jailed = record.Jailed;
			held.Placed = sameMap && record.Placed;
			if ( !held.Placed ) continue;
			held.FreezeSpot = SuperuserPlayerCommandsHoldFile.At( record, 0 );
			held.Cell = SuperuserPlayerCommandsHoldFile.At( record, 3 );
			held.Before = SuperuserPlayerCommandsHoldFile.At( record, 6 );
		}

		_heldChanged = true;
		Log.Info( $"Superuser player commands: {holds.Count} saved hold(s) taken back{(sameMap ? "" : "; they were saved on another map, so each player is held where they are next seen")}." );
	}

	// Cells left in the scene by an object that went away without cleaning up (they are rebuilt from the saved holds)
	static void RemoveStrayCages( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var part in scene.FindAllWithTag( SuperuserPlayerCommandsCage.Tag ).Take( MaximumHeld * 64 ).ToList() )
			if ( part.IsValid() && part.Name.StartsWith( SuperuserPlayerCommandsCage.NamePrefix ) ) part.Destroy();
	}

	// A hold from another map: the player is held where they are first seen
	void PlaceNow( SuperuserPlayerCommandsHeld held, Player body )
	{
		held.FreezeSpot = body.WorldPosition;
		held.Cell = body.WorldPosition;
		held.Before = body.WorldPosition;
		held.Placed = true;
		_heldChanged = true;
		var unsaved = SuperuserPlayerCommandsHoldFile.Save( _held.Values );
		if ( unsaved is not null ) Log.Warning( $"Superuser player commands: {held.SteamId}'s hold on this map couldn't be saved: {unsaved}" );
	}

	// Held players who left their spot (noclip, a push, a respawn) are put back, at most twice a second each
	void Enforce( SuperuserPlayerCommandsNet net )
	{
		foreach ( var held in _held.Values )
		{
			var connection = Ids.Find( held.SteamId );
			var body = SuperuserPlayerCommandsBodies.Body( connection );
			if ( !held.Placed )
			{
				if ( body is null ) continue;
				PlaceNow( held, body );
			}

			if ( held.Jailed && connection is not null && !held.Cage.IsValid() ) held.Cage = SuperuserPlayerCommandsCage.Build( net.Scene, held.Cell, held.SteamId );
			if ( connection is null && held.Cage.IsValid() )
			{
				held.Cage.Destroy();
				held.Cage = null;
			}

			if ( body is null || RealTime.Now - held.CorrectedAt < CorrectSeconds ) continue;
			var position = body.WorldPosition;
			var away = held.Frozen ? position.Distance( held.FreezeSpot ) > FreezeSlack : !SuperuserPlayerCommandsCage.Contains( held.Cell, position );
			if ( !away ) continue;
			held.CorrectedAt = RealTime.Now;
			net.SendMove( connection, held.Anchor, 0f, false );
		}
	}

	// "steamid mode x y z" with positions in tenths of a unit, ';' between players
	string HeldText()
	{
		var parts = new List<string>();
		foreach ( var held in _held.Values )
		{
			if ( !held.Placed ) continue;
			var mode = held.Frozen && held.Jailed ? "b" : held.Frozen ? "f" : "j";
			var at = held.Anchor;
			parts.Add( $"{held.SteamId} {mode} {Tenths( at.x )} {Tenths( at.y )} {Tenths( at.z )}" );
		}

		return string.Join( ";", parts );
	}

	static string Tenths( float value ) => SuperuserPlayerCommandsHoldFile.Tenths( value ).ToString();

	// ---- God mode, damage and slays

	public bool IsGod( string steamId ) => _god.Contains( steamId );

	/// <summary>Turns god mode on or off; false when it already was.</summary>
	public bool SetGod( string steamId, bool on ) => on ? _god.Add( steamId ) : _god.Remove( steamId );

	/// <summary>Whether damage to this player is stopped (god mode, except while an admin slays them).</summary>
	public bool Shields( string steamId ) => _god.Contains( steamId ) && _slaying != steamId;

	/// <summary>Kills the player now with damage nothing of ours stops; false when they survived it.</summary>
	public bool Slay( Player body, string steamId )
	{
		_slaying = steamId;
		try
		{
			body.OnDamage( new DamageInfo( 1000000f, null, null ) );
		}
		finally
		{
			_slaying = "";
		}

		return !body.IsValid() || body.Health < 1f;
	}

	/// <summary>Slays the player once their spawn protection ends (gives up after <see cref="SlayWaitSeconds"/>).</summary>
	public void SlayLater( string steamId )
	{
		_slays[steamId] = RealTime.Now + SlayWaitSeconds;
	}

	public bool IsSlayWaiting( string steamId ) => _slays.ContainsKey( steamId );

	void Slays()
	{
		if ( _slays.Count == 0 ) return;
		foreach ( var steamId in _slays.Keys.ToList() )
		{
			var body = SuperuserPlayerCommandsBodies.Body( Ids.Find( steamId ) );
			if ( RealTime.Now > _slays[steamId] || body is null ) _slays.Remove( steamId );
			else if ( !body.IsSpawnProtected && Slay( body, steamId ) ) _slays.Remove( steamId );
		}
	}

	/// <summary>
	/// Respawns a living player: their body goes now and the new one comes once it is gone (Sandbox's own Respawn, called
	/// while the old body still exists, finds it and spawns nothing). A slay waiting for them is dropped.
	/// </summary>
	public void RespawnSoon( Player body, string steamId )
	{
		_slays.Remove( steamId );
		body.GameObject.Destroy();
		_respawns[steamId] = RealTime.Now + 5f;
	}

	void Respawns( SuperuserPlayerCommandsNet net )
	{
		if ( _respawns.Count == 0 ) return;
		var manager = net.Scene.GetSystem<GameManager>();
		foreach ( var steamId in _respawns.Keys.ToList() )
		{
			var connection = Ids.Find( steamId );
			if ( connection is null || manager is null || RealTime.Now > _respawns[steamId] )
			{
				_respawns.Remove( steamId );
				continue;
			}

			var old = Player.FindForConnection( connection );
			if ( old is not null && old.IsValid() && !old.GameObject.IsDestroyed ) continue;
			_respawns.Remove( steamId );
			if ( manager.Respawn( connection ) is null ) Log.Warning( $"Superuser player commands: Sandbox didn't respawn {connection.DisplayName}." );
		}
	}

	// ---- Return points

	public void RememberReturn( string steamId, Vector3 position )
	{
		if ( !_returns.ContainsKey( steamId ) && _returns.Count >= MaximumReturns ) _returns.Remove( _returns.Keys.First() );
		_returns[steamId] = position;
	}

	public bool HasReturn( string steamId ) => _returns.ContainsKey( steamId );

	/// <summary>The point the player was at before their last teleport, forgotten once taken.</summary>
	public Vector3 TakeReturn( string steamId )
	{
		var point = _returns[steamId];
		_returns.Remove( steamId );
		return point;
	}

	// ---- Spectating

	/// <summary>Whom this admin is spectating, or "".</summary>
	public string Watching( string adminId ) => _watching.ContainsKey( adminId ) ? _watching[adminId] : "";

	/// <summary>Records whom an admin spectates ("" for nobody).</summary>
	public void SetWatching( string adminId, string targetId )
	{
		if ( targetId == "" ) _watching.Remove( adminId );
		else if ( _watching.ContainsKey( adminId ) || _watching.Count < MaximumReturns ) _watching[adminId] = targetId;
	}

	// ---- Joining and spawning

	public string JoinRefusal( Connection client ) => Server.JoinRefusal( client );

	public void Spawned( Connection player, List<GameObject> objects )
	{
		Spawns.Add( Ids.Id( player ), objects );
	}
}

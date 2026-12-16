/// <summary>
/// CAnticheat: finds the checks (every <see cref="CAnticheatCheck"/> among the loaded scripts), declares their settings
/// with Superuser's, hands them the game's events while it is on, and turns their flags into records with evidence,
/// strikes, staff alerts and the chosen action. Its menu section reads the checks, flags and evidence a page at a time.
/// </summary>
public sealed class CAnticheatModule : SuperuserModule
{
	const int MostChecks = 64;
	const double TickSeconds = 0.1;
	const int TickBudget = 8;
	const double PushSeconds = 0.5;
	const double FaultSeconds = 10;
	const int MostWaitingShots = 16;

	List<CAnticheatCheck> _checks = new List<CAnticheatCheck>();
	CAnticheatSettings _settings = new CAnticheatSettings();
	CAnticheatFlagLog _log = new CAnticheatFlagLog();
	CAnticheatFlagStore _store = new CAnticheatFlagStore();
	CAnticheatStrikes _strikes = new CAnticheatStrikes();
	CAnticheatEvidence _evidence = new CAnticheatEvidence();
	CAnticheatPlayers _players = new CAnticheatPlayers();
	CAnticheatEnforcer _enforcer = new CAnticheatEnforcer();
	Dictionary<string, double> _flaggedAt = new Dictionary<string, double>();
	Dictionary<string, bool> _enforced = new Dictionary<string, bool>();
	CAnticheatScreenshotLimiter _screenshots = new CAnticheatScreenshotLimiter();
	List<string> _waitingShots = new List<string>();
	GameObject _ticker;
	bool _running;
	bool _changed;
	bool _settingsDirty;
	double _tickedAt = -100;
	double _pushedAt = -100;
	double _faultedAt = -100;
	double _watchedShotsAt = -100;
	// When the newest flag went on Home (RealTime); it leaves Home once flags stop for a while
	double _problemAt = -1;
	const double ProblemSeconds = 900;
	const string Problem = "canticheat.flag";

	public override string Id() => CAnticheatSettings.Module;
	public override string Title() => "CAnticheat";
	public override string Description() => "Catches cheating and abuse with checks you tune, and keeps the evidence.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public CAnticheatSettings Config => _settings;
	public CAnticheatAimHealth AimHealth { get; private set; } = new CAnticheatAimHealth();
	public bool AimReady => _running && _settings.On && AimHealth.Ready( RealTime.NowDouble );
	public CAnticheatFlagLog Flags => _log;
	public CAnticheatFlagStore Store => _store;
	public List<CAnticheatCheck> Checks => _checks;

	public override void Start()
	{
		Superuser.Permission( "canticheat.view", "See CAnticheat", "Open CAnticheat in the menu: its checks, flags and evidence.", "moderator" );
		Superuser.Permission( "canticheat.alerts", "CAnticheat alerts", "A chat line for every flag CAnticheat raises.", "moderator" );
		Superuser.Permission( "canticheat.manage", "Manage CAnticheat", "Clear a player's CAnticheat strikes (/acforgive).", "admin" );
		Superuser.Permission( "canticheat.exempt", "Exempt from CAnticheat", "No CAnticheat check looks at this player.", "" );
		Superuser.Command( new SuperuserCommandDescriptor( "ac", "canticheat.view", "CAnticheat's state and the last day's flags.", SuperuserExecutionPolicy.ReadOnly ) );
		Superuser.Command( new SuperuserCommandDescriptor( "acforgive", "canticheat.manage", "Clear a player's CAnticheat strikes.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) ) );
		foreach ( var list in new List<string> { "summary", "checks", "flags", "evidence" } ) Superuser.MenuList( "canticheat." + list, "canticheat.view" );
		_settings.DeclareOverall();
		Find();
		foreach ( var check in _checks )
		{
			_settings.DeclareCommon( check );
			check.Define();
		}

		_settings.Read( _checks );
		_settingsDirty = false;
		_log = _store.Load();
		_strikes = _store.LoadStrikes();
		_running = true;
		EnsureTicker();
		Log.Info( $"CAnticheat: {_checks.Count} checks, {_log.Count} flags kept, {_strikes.Count} players with strikes." );
	}

	public override void Stop()
	{
		_running = false;
		_waitingShots.Clear();
		_store.Save( _log, true );
		_store.SaveStrikes( _strikes, UnixSeconds(), _settings.Decay, true );
		for ( int i = 0; i < _checks.Count; i++ )
		{
			try
			{
				_checks[i].OnStop();
			}
			catch ( Exception e )
			{
				Fault( _checks[i], e );
			}
		}

		if ( _ticker is not null && _ticker.IsValid() ) _ticker.Destroy();
		_ticker = null;
	}

	// Every check among the loaded scripts, made by name; a bad or duplicate one is skipped and said so
	void Find()
	{
		var seen = new HashSet<string>();
		foreach ( var type in TypeLibrary.GetTypes<CAnticheatCheck>() )
		{
			var name = type.ToString();
			if ( name == "CAnticheatCheck" || _checks.Count >= MostChecks ) continue;
			try
			{
				var check = TypeLibrary.Create<CAnticheatCheck>( name );
				var id = check.Id();
				// A shared base of several checks (no id of its own) isn't a check
				if ( id == "" ) continue;
				if ( !SuperuserKey.IsValid( id ) || id.Contains( "." ) || !seen.Add( id ) ) throw new Exception( $"its id '{id}' is missing, not one lowercase word, or taken." );
				check.Bind( this );
				_checks.Add( check );
			}
			catch ( Exception e )
			{
				Log.Warning( $"CAnticheat: the check {name} was skipped: {e.Message}" );
			}
		}
	}

	/// <summary>Declares a check's own setting (from <see cref="CAnticheatCheck.Setting"/>).</summary>
	public void Declare( CAnticheatCheck check, string name, string kind, string title, string description, double min, double max, string lenient, string standard, string strict, bool advanced )
	{
		_settings.Declare( check, name, kind, title, description, min, max, lenient, standard, strict, advanced );
	}

	public override void OnSettingChanged( string key )
	{
		if ( !_running || key is null || !key.StartsWith( "canticheat." ) ) return;
		_settingsDirty = true;
		_changed = true;
	}

	void EnsureSettings()
	{
		if ( !_settingsDirty ) return;
		_settingsDirty = false;
		_settings.Read( _checks );
		if ( !_settings.On ) AimHealth.Reset();
	}

	// The ticker: a host-only object whose update drives sampling, checks' ticks and the queued actions
	void EnsureTicker()
	{
		if ( !_running || (_ticker is not null && _ticker.IsValid()) ) return;
		var scene = Game.ActiveScene;
		if ( scene is null ) return;
		AimHealth.Reset();
		_ticker = scene.CreateObject( true );
		_ticker.Name = "CAnticheat";
		_ticker.Flags = _ticker.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( _ticker );
		_ticker.Components.Create<CAnticheatTicker>().Module = this;
	}

	/// <summary>Once a frame on the host (<see cref="CAnticheatTicker"/>).</summary>
	public void Tick()
	{
		if ( !_running ) return;
		try
		{
			EnsureSettings();
			var scene = Game.ActiveScene;
			if ( _settings.On ) _players.Sample( scene, _evidence, this, _settings.HeldFloor );
			var now = RealTime.Now;
			if ( _settings.On && now - _tickedAt >= TickSeconds )
			{
				_tickedAt = now;
				Each( Ticking, null, null, null );
			}

			if ( _enforcer.Run( _settings, _log ) ) _changed = true;
			if ( _problemAt >= 0 && now - _problemAt > ProblemSeconds )
			{
				_problemAt = -1.0;
				Superuser.MenuProblemClear( Problem );
			}

			_store.Save( _log, false );
			_store.SaveStrikes( _strikes, UnixSeconds(), _settings.Decay, false );
			Push( now );
			WatchScreenshots( now );
		}
		catch ( Exception e )
		{
			if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
			_faultedAt = RealTime.Now;
			Log.Warning( "CAnticheat: a tick failed: " + e.Message );
		}
	}

	// Staff with the menu open hear the lists changed, at most twice a second
	void Push( double now )
	{
		if ( !_changed || now - _pushedAt < PushSeconds ) return;
		_pushedAt = now;
		_changed = false;
		Superuser.MenuChanged( "canticheat.summary" );
		Superuser.MenuChanged( "canticheat.checks" );
		Superuser.MenuChanged( "canticheat.flags" );
	}

	// While any flag screenshot is still arriving, notify open evidence panels once it finishes
	void WatchScreenshots( double now )
	{
		if ( _waitingShots.Count == 0 || now - _watchedShotsAt < PushSeconds ) return;
		_watchedShotsAt = now;
		var done = false;
		for ( int i = _waitingShots.Count - 1; i >= 0; i-- )
		{
			if ( Superuser.ScreenshotStatus( _waitingShots[i] ) == "waiting" ) continue;
			_waitingShots.RemoveAt( i );
			done = true;
		}

		if ( done ) Superuser.MenuChanged( "canticheat.evidence" );
	}

	// ---- Events: each check that is on hears them; a check that throws is logged and the others still run

	const int Ticking = 0;
	const int Requesting = 1;
	const int Spawning = 2;
	const int Tooling = 3;
	const int Joining = 4;
	const int Leaving = 5;
	const int Moving = 6;

	void Each( int what, Connection player, GameObject first, GameObject second )
	{
		for ( int i = 0; i < _checks.Count; i++ )
		{
			var check = _checks[i];
			if ( what != Leaving && !_settings.CheckOn( check.Id() ) ) continue;
			try
			{
				if ( what == Ticking ) check.OnTick( TickBudget );
				else if ( what == Requesting ) check.OnRequest( player );
				else if ( what == Spawning ) check.OnSpawn( player );
				else if ( what == Tooling ) check.OnTool( player, first );
				else if ( what == Joining ) check.OnJoin( player );
				else if ( what == Moving ) check.OnMoved( player );
				else check.OnLeave( player );
			}
			catch ( Exception e )
			{
				Fault( check, e );
			}
		}
	}

	void Fault( CAnticheatCheck check, Exception e )
	{
		if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
		_faultedAt = RealTime.Now;
		Log.Warning( $"CAnticheat: the check {check.Id()} failed: {e.Message}" );
	}

	public override void OnRequest( Connection player )
	{
		EnsureSettings();
		if ( _settings.On ) Each( Requesting, player, null, null );
	}

	public override void OnMoved( Connection player )
	{
		EnsureSettings();
		if ( _settings.On ) Each( Moving, player, null, null );
	}

	public override void OnSpawn( Connection player )
	{
		EnsureSettings();
		EnsureTicker();
		if ( _settings.On ) Each( Spawning, player, null, null );
	}

	public override void OnTool( Connection player, GameObject target )
	{
		EnsureSettings();
		if ( _settings.On ) Each( Tooling, player, target, null );
	}

	// Held props aren't floors: the host moves what a player's physgun holds and asks again each physics step, so a
	// grab of a prop the grabber stands on or just over is refused and the prop drops (no climbing on what you hold).
	// A dry run refuses nothing
	public override void OnPhysgunGrab( Connection grabber, GameObject target )
	{
		EnsureSettings();
		if ( !_running || !_settings.On || _settings.DryRun || !_settings.HeldFloor || grabber is null || target is null || !target.IsValid() ) return;
		if ( Superuser.Has( grabber, "canticheat.exempt" ) ) return;
		if ( _players.StandsOver( Game.ActiveScene, grabber, target.Root ) ) Superuser.Cancel();
	}

	/// <summary>The scene's damage event (<see cref="CAnticheatTicker"/>): a hit claimed by a player goes in their history, then the checks look.</summary>
	public void Damaging( Component.IDamageable.DamageEvent e )
	{
		EnsureSettings();
		if ( !_running || !_settings.On ) return;
		var info = e.DamageInfo;
		var attacker = Shooter( info );
		if ( attacker is not null )
			_players.Hit( _evidence, attacker, info.Weapon.Name, NameOf( e.Victim ), info.Origin, info.Position, info.Damage, info.Tags is not null && info.Tags.Has( "head" ) );
		for ( int i = 0; i < _checks.Count; i++ )
		{
			if ( !_settings.CheckOn( _checks[i].Id() ) ) continue;
			try
			{
				_checks[i].OnDamaging( e );
			}
			catch ( Exception ex )
			{
				Fault( _checks[i], ex );
			}
		}
	}

	/// <summary>A player's weapon attacked (<see cref="CAnticheatFireHook"/>, on the host).</summary>
	public void Attacked( GameObject player, BaseCombatWeapon weapon )
	{
		EnsureSettings();
		if ( !_running || !_settings.On ) return;
		// The weapon's own network owner fired it; one that isn't the player it sits under is nobody's to judge
		var owner = OwnerOf( player );
		if ( owner is null || weapon.Network.Owner != owner ) return;
		_players.Attack( _evidence, owner, weapon.GameObject.Name, weapon.AimRay );
		for ( int i = 0; i < _checks.Count; i++ )
		{
			if ( !_settings.CheckOn( _checks[i].Id() ) ) continue;
			try
			{
				_checks[i].OnAttack( owner, weapon );
			}
			catch ( Exception ex )
			{
				Fault( _checks[i], ex );
			}
		}
	}

	// Who claimed a hit: the network owner of the weapon (whose machine the engine took the claim from), and only when
	// the attacker credited is theirs too; otherwise the hit goes in nobody's history
	static Connection Shooter( DamageInfo info )
	{
		if ( info is null || info.Weapon is null || !info.Weapon.IsValid() ) return null;
		var weapon = info.Weapon.GetComponent<BaseCombatWeapon>( true );
		var owner = weapon is null ? null : weapon.Network.Owner;
		return owner is not null && owner == OwnerOf( info.Attacker ) ? owner : null;
	}

	/// <summary>The player who owns an object (its root's network owner), or null for the world, the host's own objects or nothing.</summary>
	public static Connection OwnerOf( GameObject thing )
	{
		if ( thing is null || !thing.IsValid() ) return null;
		return thing.Root.Network.Owner;
	}

	static string NameOf( GameObject victim )
	{
		if ( victim is null || !victim.IsValid() ) return "";
		var owner = victim.Root.Network.Owner;
		return owner is not null && victim.Root.Components.Get<PlayerController>() is not null ? owner.DisplayName : victim.Root.Name;
	}

	/// <summary>A player's history (<see cref="CAnticheatCheck.History"/>), or null.</summary>
	public CAnticheatHistory HistoryOf( Connection player ) => _evidence.Find( player.Id );

	/// <summary>The host-only object CAnticheat runs on, or null while it is stopped.</summary>
	public GameObject Home() => _running && _ticker is not null && _ticker.IsValid() ? _ticker : null;

	public override void OnJoin( Connection player )
	{
		EnsureSettings();
		EnsureTicker();
		if ( _settings.On ) Each( Joining, player, null, null );
	}

	public override void OnLeave( Connection player )
	{
		_evidence.Forget( player.Id );
		var id = player.SteamId.ToString();
		for ( int i = 0; i < _checks.Count; i++ )
		{
			_flaggedAt.Remove( id + "|" + _checks[i].Id() );
			_enforced.Remove( id + "|" + _checks[i].Id() );
			_flaggedAt.Remove( id + "|" + _checks[i].Id() + "|note" );
			_enforced.Remove( id + "|" + _checks[i].Id() + "|note" );
		}

		Each( Leaving, player, null, null );
	}

	/// <summary>Whether a check looks at the player: CAnticheat and the check on, the player not exempt.</summary>
	public bool Watching( CAnticheatCheck check, Connection player )
	{
		EnsureSettings();
		// The host runs the game (its moves and hits are the server's own); VM 2026-12-06: Names flagged the editor host
		if ( !_running || !_settings.On || player is null || player.IsDedicatedServer || player.IsHost ) return false;
		var id = check.Id();
		if ( !_settings.CheckOn( id ) || Superuser.Has( player, "canticheat.exempt" ) ) return false;
		if ( !_settings.AnyExempt( id ) ) return true;
		var steamId = player.SteamId.ToString();
		return !_settings.Exempt( id, steamId, _players.Rank( Game.ActiveScene, steamId ) );
	}

	/// <summary>The staff online but for the player, for the name check.</summary>
	public List<string> StaffNames( Connection except ) => _players.StaffNames( Game.ActiveScene, except is null ? "" : except.SteamId.ToString() );

	public bool IsStaff( Connection player ) => player is not null && _players.IsStaff( Game.ActiveScene, player.SteamId.ToString() );

	/// <summary>
	/// A check's flag (<see cref="CAnticheatCheck.Flag"/>): true when what was flagged is to be stopped.
	/// <paramref name="logOnly"/> (<see cref="CAnticheatCheck.Note"/>): recorded and alerted, no strike, nothing done,
	/// with its own cooldown so a note never holds back a real flag.
	/// </summary>
	public bool Raise( CAnticheatCheck check, Connection player, string reason, string facts, bool logOnly )
	{
		if ( !Watching( check, player ) ) return false;
		var steamId = player.SteamId.ToString();
		var key = steamId + "|" + check.Id() + (logOnly ? "|note" : "");
		var now = RealTime.Now;
		if ( _flaggedAt.ContainsKey( key ) && now - _flaggedAt[key] < _settings.Cooldown ) return _enforced.ContainsKey( key ) && _enforced[key];
		// Strikes come only from flags that act (block or stronger), never from notes, log-only checks or a dry run
		var own = _settings.CheckAction( check.Id() );
		var counts = !logOnly && CAnticheatActions.Counts( own, _settings.Action, check.Actions(), _settings.DryRun );
		var strikes = counts ? _strikes.Add( steamId, _settings.CheckStrikes( check.Id() ), UnixSeconds(), _settings.Decay ) : _strikes.Current( steamId, UnixSeconds(), _settings.Decay );
		var decision = logOnly
			? new CAnticheatDecision( CAnticheatActions.Log, "the check only logs this one", _settings.DryRun )
			: CAnticheatActions.Decide( own, _settings.Action, check.Actions(), strikes, counts ? _settings.KickAt : 0, counts ? _settings.BanAt : 0, _settings.DryRun );
		var flag = Record( check, player, reason, facts, strikes, decision, logOnly );
		_flaggedAt[key] = now;
		_enforced[key] = decision.Enforced;
		Act( check, player, flag, decision );
		return decision.Enforced;
	}

	CAnticheatFlag Record( CAnticheatCheck check, Connection player, string reason, string facts, double strikes, CAnticheatDecision decision, bool logOnly )
	{
		var flag = new CAnticheatFlag();
		// A letter first: the id is part of the evidence file's name, a lowercase key
		flag.Id = "f" + Guid.NewGuid().ToString().Replace( "-", "" ).Substring( 0, 15 );
		flag.Check = check.Id();
		flag.SteamId = player.SteamId.ToString();
		flag.Name = Cut( player.DisplayName ?? "", CAnticheatFlag.MostName );
		flag.At = UnixNow();
		flag.Reason = Cut( reason ?? "", CAnticheatFlag.MostReason );
		flag.Strikes = strikes;
		flag.Action = decision.Action;
		flag.DryRun = decision.DryRun;
		flag.ScreenshotId = CaptureScreenshot( check, player, flag.Reason, logOnly );
		var bundle = _evidence.Bundle( player.Id, RealTime.Now, flag.At, flag.Check, $"{flag.Name}: {flag.Reason}. {decision.Why}.", facts, flag.ScreenshotId );
		flag.HasEvidence = _store.WriteEvidence( flag.Id, bundle );
		_store.DeleteEvidence( _log.Add( flag ) );
		_changed = true;
		return flag;
	}

	// Asks the flagged player's machine for a screenshot when enabled, not in dry run, not a review note and within limits
	string CaptureScreenshot( CAnticheatCheck check, Connection player, string reason, bool logOnly )
	{
		if ( logOnly || !_settings.Screenshot || _settings.DryRun || player is null ) return "";
		var steamId = player.SteamId.ToString();
		var now = RealTime.Now;
		if ( !_screenshots.CanTake( steamId, now, _settings.ScreenshotSeconds ) ) return "";
		string id = null;
		try
		{
			id = Superuser.RequestScreenshot( player, $"CAnticheat ({check.Title()}): {reason}" );
		}
		catch ( Exception e )
		{
			Fault( check, e );
			return "";
		}

		if ( string.IsNullOrEmpty( id ) || !SuperuserScreenshotRecord.IsId( id ) ) return "";
		_screenshots.Record( steamId, now, _settings.ScreenshotSeconds );
		if ( _waitingShots.Count < MostWaitingShots ) _waitingShots.Add( id );
		return id;
	}

	void Act( CAnticheatCheck check, Connection player, CAnticheatFlag flag, CAnticheatDecision decision )
	{
		var outcome = decision.Outcome();
		var line = $"CAnticheat: {flag.Name} {outcome} by {check.Title()}: {flag.Reason} ({Strikes( flag.Strikes )} strikes).";
		Log.Info( line );
		_enforcer.Alert( _settings, flag.SteamId + "|" + flag.Check, line );
		var count = _log.CountSince( "", "", UnixNow() - 3600 );
		Superuser.MenuProblem( Problem, "canticheat.view", decision.Enforced ? "red" : "amber", $"CAnticheat: {flag.Name} {outcome} by {check.Title()}",
			$"{flag.Reason}. {count} {(count == 1 ? "flag" : "flags")} in the last hour.", CAnticheatSettings.Module, "flag:" + flag.Id );
		_problemAt = RealTime.Now;
		if ( !decision.Enforced ) return;
		if ( decision.Action == CAnticheatActions.Block ) _enforcer.Tell( _settings, player, $"CAnticheat stopped that: {flag.Reason}." );
		else
		{
			var refused = _enforcer.Queue( flag.SteamId, decision.Action, $"CAnticheat ({check.Title()}): {flag.Reason}", flag.Id );
			if ( refused is not null ) _enforcer.Failed( _settings, _log, flag.Id, flag.SteamId, decision.Action, refused );
		}
	}

	public override void OnCommand( string command, Connection caller )
	{
		EnsureSettings();
		if ( command == "acforgive" )
		{
			var target = Superuser.ArgPlayer( "target" );
			if ( _strikes.Current( target, UnixSeconds(), _settings.Decay ) <= 0 )
			{
				Superuser.Refuse( "nochange", "They have no CAnticheat strikes." );
				return;
			}

			_strikes.Forgive( target );
			Superuser.Reply( "Their CAnticheat strikes are cleared." );
			return;
		}

		Superuser.Reply( CAnticheatPages.Status( this ) );
	}

	/// <summary>The checks, flags and evidence for the menu, a page at a time (the host checked canticheat.view).</summary>
	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		EnsureSettings();
		return CAnticheatPages.Page( this, caller, list, key, search, page );
	}

	public static long UnixNow() => (DateTime.UtcNow.Ticks - 621355968000000000L) / 10000000L;

	/// <summary>UTC Unix time in seconds with its fraction (strikes wear off on it, across restarts).</summary>
	public static double UnixSeconds() => (DateTime.UtcNow.Ticks - 621355968000000000L) / 10000000.0;

	static string Cut( string text, int most ) => text.Length > most ? text.Substring( 0, most ) : text;

	public static string Strikes( double value ) => (Math.Round( value * 10.0 ) / 10.0).ToString();
}

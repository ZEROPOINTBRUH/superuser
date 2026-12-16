/// <summary>
/// Everything Superuser knows on the host: the saved data (loaded across frames at start), who is online, the rank
/// resolver, the commands, the modules and the staff notices. Lives in <see cref="SuperuserHost"/>'s field on the
/// host only; every request and event reaches it through that component.
/// </summary>
public sealed class SuperuserHostState
{
	const float TrackSeconds = 0.25f;
	const float SyncSeconds = 1f;
	const float SaveRetrySeconds = 5f;
	const float AuditedMarkSeconds = 5f;
	const float CatalogResendSeconds = 5f;
	const int CatalogTries = 5;
	const float BackupCheckSeconds = 60f;
	const float SlowNoticeSeconds = 5f;
	const int KeptNotices = 20;
	const int NoticesOnJoin = 5;
	const int MaximumModulePermissions = 2048;
	const int MaximumPermissionTitle = 128;
	const int MaximumPermissionDescription = 512;
	// Journal files module writes leave free, so staff changes (bans, ranks, settings) always have room
	const int JournalStaffReserve = 64;
	const float RefusalAuditSeconds = 60f;
	const int MaximumRefusalKeys = 2048;
	const int StaffOnlyAuditParts = 10;
	const int MaximumAwaiting = 64;

	SuperuserHandoffStore _store;
	// Players who hosted this game before this machine took over (its owners while it runs); comma separated as carried
	List<string> _hosts = new List<string>();
	string _hostsText = "";
	int _leftOut;
	bool _migrated;
	string _handoffProblem;
	SuperuserData _data = new SuperuserData();
	SuperuserJournal _journal = new SuperuserJournal();
	bool _journalOpen;
	// The last error the game's adapter threw from IsGameAdmin (logged once per new message)
	string _adminError = "";
	SuperuserAnsweredRequests _answered = new SuperuserAnsweredRequests();
	SuperuserDispatcher _dispatcher = new SuperuserDispatcher();
	SuperuserRankResolver _resolver;
	List<string> _modulePermissions = new List<string>();
	List<string> _modulePermissionOwners = new List<string>();
	Dictionary<string, string> _permissionTitles = new Dictionary<string, string>();
	Dictionary<string, string> _permissionCategories = new Dictionary<string, string>();
	bool _settingKeysDropped;
	// Every server setting's own key (admin.settings.<key>) as of the last rebuild: holding one makes staff
	List<string> _settingKeys = new List<string>();
	Dictionary<string, string> _permissionDescriptions = new Dictionary<string, string>();
	HashSet<string> _runtimeOwners = new HashSet<string>();
	Dictionary<string, Connection> _online = new Dictionary<string, Connection>();
	// Connections the modules were told joined (OnJoin), so each gets exactly one OnLeave
	HashSet<string> _joined = new HashSet<string>();
	// The online players by Steam ID, kept with _online, so a lookup is one step
	Dictionary<string, Connection> _players = new Dictionary<string, Connection>();
	// Per connection: the catalog the player confirmed receiving, and the one sent and not yet confirmed (with its number and time)
	Dictionary<string, string> _catalogs = new Dictionary<string, string>();
	Dictionary<string, string> _catalogSent = new Dictionary<string, string>();
	Dictionary<string, int> _catalogNumbers = new Dictionary<string, int>();
	Dictionary<string, float> _catalogSentAt = new Dictionary<string, float>();
	Dictionary<string, int> _catalogTries = new Dictionary<string, int>();
	int _catalogNumber;
	Dictionary<string, float> _slowNoticed = new Dictionary<string, float>();
	SuperuserRateLimiter _limiter = new SuperuserRateLimiter( 8, 1 );
	HashSet<string> _gagged = new HashSet<string>();
	List<string> _notices = new List<string>();
	SuperuserInvocation _invocation;
	bool _cancelled;
	bool _ready;
	bool _catalogsDirty = true;
	float _trackedAt = -100f;
	float _syncedAt = -100f;
	float _saveAt;
	float _auditedAt;
	float _backupAt = -100f;
	string _backupDay = "";
	bool _backingUp;
	string _saveError = "";
	string _backupError = "";
	string _pruneError = "";
	string _observeError = "";
	List<string> _staffKeys;
	Dictionary<string, float> _refusedAt = new Dictionary<string, float>();
	Dictionary<string, int> _refusedSince = new Dictionary<string, int>();
	List<Connection> _awaiting = new List<Connection>();
	List<string> _awaitingKinds = new List<string>();
	List<long> _awaitingSince = new List<long>();
	List<bool> _awaitingTold = new List<bool>();
	SuperuserScreenshots _screenshots;
	SuperuserRankExpiry _rankExpiry;
	SuperuserWarningDelivery _warnings;
	SuperuserVanish _vanish;

	public SuperuserModules Modules { get; private set; } = new SuperuserModules();
	public SuperuserClaim Claim { get; private set; } = new SuperuserClaim();
	public SuperuserSettings Settings { get; private set; } = new SuperuserSettings();
	public SuperuserEvasionHost Evasion { get; private set; } = new SuperuserEvasionHost();

	/// <summary>The original host's selected store, kept for a successor unless this is a dedicated server.</summary>
	public SuperuserHostState( SuperuserStore store )
	{
		var local = Connection.Local;
		_store = new SuperuserHandoffStore( store, local is null || !local.IsDedicatedServer );
		Storage.Begin( this, store );
	}

	/// <summary>
	/// A host that took over a player-hosted game: the previous host's files in memory (nothing is written to this
	/// machine's disk) and the players who hosted it before as its owners. <c>problem</c> says why nothing usable arrived;
	/// then <c>carried</c> is empty and the game runs without ranks, owners or bans.
	/// </summary>
	public SuperuserHostState( SuperuserSessionStore carried, List<string> hosts, int leftOut, string problem )
	{
		if ( carried is null || hosts is null ) throw new Exception( "The carried files and hosts are required." );
		_store = new SuperuserHandoffStore( carried, true );
		_migrated = true;
		_leftOut = leftOut > 0 ? leftOut : 0;
		_handoffProblem = problem;
		foreach ( var id in hosts )
			if ( _hosts.Count < SuperuserHandoffFiles.MaximumHosts && !_hosts.Contains( id ) ) _hosts.Add( id );
		_hostsText = SuperuserHandoffFiles.HostsText( _hosts );
		// Everything carried goes on to a later successor, also files this host never reads
		foreach ( var path in carried.Paths() ) _store.Read( path );
	}

	/// <summary>Whether this machine took over the game from another host (its data lives in memory for this game only).</summary>
	public bool IsMigrated => _migrated;

	/// <summary>Whether the handoff that started this host could be used (always true on the original host).</summary>
	public bool HasHandoff => _handoffProblem is null;

	/// <summary>What this host would hand a successor.</summary>
	public SuperuserHandoffStore Handoff => _store;

	/// <summary>Module files left out across this handoff and any earlier ones.</summary>
	public int HandoffLeftOut => Math.Min( SuperuserHandoffFiles.MaximumFiles, _leftOut + _store.LeftOut );
	/// <summary>The players who hosted this game, comma separated: this machine's player when it started the game, else those the previous host named.</summary>
	public string HandoffHosts
	{
		get
		{
			if ( _migrated || _hostsText != "" ) return _hostsText;
			var id = PlayerId( Connection.Local );
			if ( id is null ) return "";
			_hosts.Add( id );
			_hostsText = id;
			return _hostsText;
		}
	}

	/// <summary>Each caller's last /rollback preview, until they confirm it.</summary>
	public SuperuserRollbackPreviews Rollbacks { get; private set; } = new SuperuserRollbackPreviews();

	/// <summary>Requests waiting for their caller's confirmation (an IP ban that would keep staff out).</summary>
	public SuperuserConfirmations Confirmations { get; private set; } = new SuperuserConfirmations();
	SuperuserDepartures _departures;
	SuperuserJoinWatch _joinWatch;

	/// <summary>Players who left this session, newest first (made on first use, also after a hotload).</summary>
	public SuperuserDepartures Departures => _departures ??= new SuperuserDepartures();

	/// <summary>Alerts about returning offenders and flagged accounts online now (made on first use).</summary>
	public SuperuserJoinWatch JoinWatch => _joinWatch ??= new SuperuserJoinWatch();

	public SuperuserMenuHost Menu { get; private set; } = new SuperuserMenuHost();

	/// <summary>Ranks deleted since the host started, each as the edits that make it again (definition, then limits): /group restore.</summary>
	public Dictionary<string, List<SuperuserRankEdit>> DeletedRanks { get; private set; } = new Dictionary<string, List<SuperuserRankEdit>>();

	/// <summary>Why the last save failed ("" when saving works), and the last backup.</summary>
	public string SaveError => _saveError;
	public string BackupError => _backupError;
	public SuperuserData Data => _data;
	public SuperuserStore Store => _store;
	public SuperuserStorageHost Storage { get; private set; } = new SuperuserStorageHost();
	public SuperuserStorageService PlayerStorage => Storage.Buffered is null ? null : Storage.Buffered.Players;
	public SuperuserJournal Journal => _journal;
	public SuperuserDispatcher Dispatcher => _dispatcher;
	public SuperuserRankResolver Resolver => _resolver;
	public bool IsReady => _ready;

	// Made on first use, so a host already running when this field arrived (a hotload) gets one too
	SuperuserRankExpiry RankExpiry => _rankExpiry ??= new SuperuserRankExpiry();

	/// <summary>Screenshots asked of players' machines, kept and sent to staff.</summary>
	public SuperuserScreenshots Screenshots => _screenshots ??= new SuperuserScreenshots();

	/// <summary>Warnings on their way to the warned players (shown now, or on their next join).</summary>
	public SuperuserWarningDelivery Warnings => _warnings ??= new SuperuserWarningDelivery();

	/// <summary>Staff who vanished: hidden from players without admin.vanish while online.</summary>
	public SuperuserVanish Vanish => _vanish ??= new SuperuserVanish();

	/// <summary>Now as UTC Unix seconds, the clock every record is on.</summary>
	public static long Now() => SuperuserUtc.Seconds( DateTime.UtcNow );

	public void Update( SuperuserHost host )
	{
		if ( !_ready )
		{
			Load( host );
			return;
		}

		var now = RealTime.Now;
		if ( now - _trackedAt >= TrackSeconds )
		{
			_trackedAt = now;
			Track( host );
		}

		if ( now - _syncedAt >= SyncSeconds )
		{
			_syncedAt = now;
			RankExpiry.Check( this, host );
			Sync( host );
			Modules.Scan( this, host );
		}

		Save( host, now );
		Screenshots.Update( this, host );
		// Every change so far is in the documents: the journal files that held them can go
		if ( !_data.IsDirty && _journal.Waiting > 0 ) _journal.Drain( _store, Now() );
		// The audit log is on disk: a replay after a crash won't log what the waiting files hold again
		else if ( !_data.Audit.IsDirty && now - _auditedAt >= AuditedMarkSeconds )
		{
			_auditedAt = now;
			_journal.Audited( _store, Now() );
		}

		// The day's backup goes a file a frame once started; otherwise checked now and then. A host that took over keeps
		// its data in memory for this game only: no backups
		if ( !_migrated && (_backingUp || now - _backupAt >= BackupCheckSeconds) )
		{
			_backupAt = now;
			Backup( host );
		}

		// After the drain and the backup: ban evasion never holds up durability
		Evasion.Update( this, host );
		JoinWatch.Update( this, host );
		Menu.Update( this, host );
		Storage.Update( this, host, now );
		if ( _data.HasWarnings )
			foreach ( var warning in _data.TakeWarnings() ) NotifyStaff( host, warning );
		if ( _journal.HasWarnings )
			foreach ( var warning in _journal.TakeWarnings() ) NotifyStaff( host, warning );
	}

	// One loading step a frame: every frame stays inside the instruction budget, startup takes a few dozen frames.
	// Then the journal: what the last run changed but hadn't saved yet is replayed before anything else happens.
	void Load( SuperuserHost host )
	{
		if ( !_data.Step( _store, Now() ) ) return;
		if ( !_journalOpen )
		{
			_journal.Open( _store, Now() );
			_journalOpen = true;
			return;
		}

		if ( !_journal.Replay( _store, _data, Now() ) ) return;
		GrantNewKeys();
		// Superuser's own commands and settings first: they touch no game code, so whatever the game or a module does
		// next, the host never runs "ready" without them
		SuperuserCommands.Register( this );
		SuperuserCoreSettings.Declare( this );
		Claim.Begin( this );
		_ready = true;
		if ( !_migrated && Networking.IsHost && Networking.IsDedicatedServer )
		{
			try
			{
				host.Adapter?.RestoreGameSettings();
			}
			catch ( Exception e )
			{
				Log.Warning( "Superuser: couldn't restore the game's settings: " + e.Message );
			}
		}
		Rebuild( host );
		if ( _migrated ) TookOver( host );
		// Temporary ranks that ran out while the server was down end before anyone can use them
		RankExpiry.Check( this, host );
		Track( host );
		Modules.Scan( this, host );
		Log.Info( $"Superuser: ready ({_data.Ranks.Users().Count} ranked players, {_data.Ledger.Count} moderation records, {_data.Owners.Count} saved owners)." );
		foreach ( var warning in _data.TakeWarnings() ) NotifyStaff( host, warning );
		foreach ( var warning in _journal.TakeWarnings() ) NotifyStaff( host, warning );
		if ( _journal.Recovered > 0 && !_migrated ) InformStaff( host, $"Replayed {_journal.Recovered} journaled change(s) the last run may not have saved." );
	}

	// Staff hear what this host runs on; logged too
	void TookOver( SuperuserHost host )
	{
		if ( _handoffProblem is null )
		{
			InformStaff( host, "This machine took over as host. Superuser runs on the previous host's data, kept in memory for this game only: "
				+ "changes made from now on aren't saved to any disk, and this machine's own Superuser data is left as it was." );
			if ( HandoffLeftOut > 0 ) NotifyStaff( host, $"{HandoffLeftOut} module file(s) didn't fit in the handoff; those modules run without them." );
			return;
		}

		NotifyStaff( host, $"This machine took over as host, but the previous host's Superuser data couldn't be used ({_handoffProblem}). Superuser runs "
			+ "with no owners, ranks or bans until the game ends; this machine's own Superuser data is left as it was." );
	}

	// ---- Players

	// A player counts as online once fully connected: before that their machine doesn't have Superuser's object yet,
	// so the catalog and notices sent on joining would be lost. On a host that took over, Connection.All can still hold
	// MockConnection entries from when this machine was a client (Address "", no channel of their own); those aren't
	// connected to this host
	void Track( SuperuserHost host )
	{
		var owners = RuntimeOwners( host.Adapter );
		if ( !owners.SetEquals( _runtimeOwners ) )
		{
			_runtimeOwners = owners;
			Rebuild( host );
		}

		var seen = new HashSet<string>();
		foreach ( var connection in Connection.All )
		{
			if ( (!connection.IsActive && !connection.IsHost) || connection.Address == "" ) continue;
			var key = connection.Id.ToString();
			seen.Add( key );
			if ( _online.ContainsKey( key ) ) continue;
			_online[key] = connection;
			var joined = PlayerId( connection );
			if ( joined is not null ) _players[joined] = connection;
			Joined( host, connection );
		}

		foreach ( var key in _online.Keys.ToList() )
		{
			if ( seen.Contains( key ) ) continue;
			var left = _online[key];
			_online.Remove( key );
			Left( host, left );
		}
	}

	void Joined( SuperuserHost host, Connection connection )
	{
		_catalogsDirty = true;
		var id = PlayerId( connection );
		if ( id is null ) return;
		SuperuserActivityLog.Write( "connections", (connection.DisplayName ?? id) + " joined" );
		Settings.Joined( connection, id );
		var ban = BanFor( host.Adapter, connection, id );
		if ( ban is not null && !connection.IsHost )
		{
			var text = BanText( ban, ban.Target != id );
			AuditRefusal( "join|" + id, id, connection.DisplayName, "join", "", new List<string> { id }, text );
			Evasion.Refused( this, connection, id );
			connection.Kick( text );
			return;
		}

		Evasion.Joined( this, connection, id );
		Departures.Arrived( connection.Id.ToString(), id, connection.DisplayName );
		JoinWatch.Joined( this, connection, id );
		var gag = _data.Ledger.Active( id, SuperuserModerationKind.VoiceGag, Now() );
		if ( gag is not null ) Notify( host, connection, "You are gagged " + Until( gag ) + ": " + gag.Reason + ". Other players can't hear your voice or read your public chat." );
		Warnings.Joined( this, host, connection, id );
		if ( Has( id, SuperuserPermissions.AuditRead ) )
			foreach ( var notice in _notices.Skip( Math.Max( 0, _notices.Count - NoticesOnJoin ) ) ) host.SendNotice( connection, "Superuser: " + notice );
		Menu.Joined( connection, id );
		_joined.Add( connection.Id.ToString() );
		Modules.Join( this, connection );
	}

	/// <summary>After the modules (re)started: the new instances hear OnJoin for every player already online.</summary>
	public void RejoinModules()
	{
		foreach ( var connection in Connection.All )
			if ( _joined.Contains( connection.Id.ToString() ) ) Modules.Join( this, connection );
	}

	/// <summary>
	/// The engine says a connection went away (left, kicked or timed out). It tells the host while the connection still
	/// knows its Steam ID; polling only finds a departure after the engine forgot it, when its Steam ID reads 0.
	/// </summary>
	public void Disconnected( SuperuserHost host, Connection connection )
	{
		if ( !_ready || connection is null ) return;
		if ( !_online.Remove( connection.Id.ToString() ) ) return;
		Left( host, connection );
	}

	void Left( SuperuserHost host, Connection connection )
	{
		var key = connection.Id.ToString();
		ForgetPlayer( key );
		_limiter.Forget( key );
		_answered.Forget( key );
		ForgetCatalog( key );
		_slowNoticed.Remove( key );
		Screenshots.Left( this, host, connection );
		// Whether they leave vanished: then the recent list shows them only to those who may find vanished players
		var steamId = Departures.Connected( key ) ?? PlayerId( connection );
		SuperuserActivityLog.Write( "connections", (connection.DisplayName ?? steamId ?? "player") + " left" );
		var leftVanished = Vanish.IsVanished( steamId );
		Vanish.Left( this, host, connection );
		_catalogsDirty = true;
		Menu.Left( connection, steamId, leftVanished );
		Settings.Left( connection );
		Evasion.Left( connection );
		// A departure found by polling has lost its Steam ID: the one it arrived with is kept
		if ( steamId is not null ) JoinWatch.Left( steamId );
		Departures.Left( key, Now(), leftVanished );
		// Only players the modules were told joined, once: a departure found by polling has lost its Steam ID
		if ( _joined.Remove( key ) ) Modules.Leave( this, connection );
	}

	// The host of a listen server and everyone the game counts as an admin are owners while online. A host that took over
	// isn't: the players who hosted the game before are its owners (online or not), and nobody else is by the game's say
	// (the game counts its new host as an admin, and its admin list is this machine's, not the game's)
	HashSet<string> RuntimeOwners( SuperuserGameAdapter adapter )
	{
		var owners = new HashSet<string>();
		if ( _migrated )
		{
			foreach ( var id in _hosts ) owners.Add( id );
			return owners;
		}

		foreach ( var connection in Connection.All )
		{
			var id = PlayerId( connection );
			if ( id is not null && (connection.IsHost || IsGameAdmin( adapter, connection )) ) owners.Add( id );
		}

		return owners;
	}

	/// <summary>Whether a connection is an owner right now by hosting or by the game's admin list (never by either after taking over).</summary>
	public bool IsRuntimeOwner( SuperuserGameAdapter adapter, Connection connection )
	{
		var id = PlayerId( connection );
		if ( id is null ) return false;
		return _migrated ? _hosts.Contains( id ) : connection.IsHost || IsGameAdmin( adapter, connection );
	}

	// The adapter is the game's code: when it throws, that player isn't an owner and tracking carries on for everyone
	// else; each new error is logged once
	bool IsGameAdmin( SuperuserGameAdapter adapter, Connection connection )
	{
		if ( adapter is null || connection is null ) return false;
		try
		{
			return adapter.IsGameAdmin( connection );
		}
		catch ( Exception e )
		{
			if ( e.Message != _adminError ) Log.Warning( "Superuser: the game's adapter couldn't say whether a player is an admin, so they aren't an owner: " + e.Message );
			_adminError = e.Message;
			return false;
		}
	}

	/// <summary>A connection's Steam ID when it is a player (not a dedicated server itself); else null.</summary>
	public static string PlayerId( Connection connection )
	{
		if ( connection is null || connection.IsDedicatedServer ) return null;
		var id = connection.SteamId.ToString();
		return SuperuserSteamId.IsValid( id ) ? id : null;
	}

	// By connection, not Steam ID: a departure found by polling has lost its Steam ID
	void ForgetPlayer( string connectionId )
	{
		string found = null;
		foreach ( var steamId in _players.Keys )
		{
			if ( _players[steamId].Id.ToString() != connectionId ) continue;
			found = steamId;
			break;
		}
		if ( found is not null ) _players.Remove( found );
	}

	/// <summary>The online player with this Steam ID, or null.</summary>
	public Connection FindPlayer( string steamId )
	{
		return steamId is not null && _players.ContainsKey( steamId ) ? _players[steamId] : null;
	}

	/// <summary>The online players' connections (a copy).</summary>
	public List<Connection> Players()
	{
		var players = new List<Connection>();
		foreach ( var connection in _online.Values )
			if ( PlayerId( connection ) is not null ) players.Add( connection );
		return players;
	}

	/// <summary>
	/// The players <c>actor</c>'s player arguments can name: those online, then those who left this session (offline).
	/// Vanished players, and players who left while vanished, are left out (they read as offline) unless the actor may
	/// find them (the console, holders of admin.vanish).
	/// </summary>
	public List<SuperuserPlayerCandidate> Candidates( string actor )
	{
		var players = new List<SuperuserPlayerCandidate>();
		var all = Vanish.Count == 0 || Vanish.MayFind( this, actor );
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is not null && (all || !Vanish.IsVanished( id )) ) players.Add( new SuperuserPlayerCandidate( id, connection.DisplayName ) );
		}

		players.AddRange( Departures.Candidates( Vanish.MayFind( this, actor ) ) );
		return players;
	}

	/// <summary>"Name (Steam ID)" for an online player, else the Steam ID.</summary>
	public string Who( string steamId )
	{
		var connection = FindPlayer( steamId );
		return connection is null ? steamId : $"{connection.DisplayName} ({steamId})";
	}

	/// <summary><see cref="Who"/> as <c>viewer</c> may read it: a vanished player they can't find reads as offline (the Steam ID).</summary>
	public string WhoFor( string steamId, string viewer ) => Vanish.IsVanished( steamId ) && !Vanish.MayFind( this, viewer ) ? steamId : Who( steamId );

	// ---- Ranks

	/// <summary>Makes a new resolver over the current ranks, saved and runtime owners and every registered permission.</summary>
	public void Rebuild( SuperuserHost host )
	{
		var owners = new SuperuserOwners();
		foreach ( var id in _data.Owners.Ids() ) owners.Add( id );
		foreach ( var id in _runtimeOwners )
			if ( owners.Count < SuperuserOwners.MaximumOwners ) owners.Add( id );
		var known = SuperuserPermissions.All();
		foreach ( var key in _modulePermissions )
			if ( !known.Contains( key ) ) known.Add( key );
		var dropped = 0;
		_settingKeys = SuperuserPermissions.Settings( Settings.Keys( host ) );
		foreach ( var key in _settingKeys )
		{
			if ( known.Contains( key ) ) continue;
			if ( known.Count < SuperuserRankResolver.MaximumPermissions ) known.Add( key );
			else dropped++;
		}

		if ( dropped > 0 && !_settingKeysDropped ) NotifyStaff( host, $"{dropped} setting permission key(s) (admin.settings.<key>) don't fit in the {SuperuserRankResolver.MaximumPermissions} permissions Superuser knows; grant admin.settings.edit for those settings." );
		_settingKeysDropped = dropped > 0;

		try
		{
			_resolver = new SuperuserRankResolver( _data.Ranks, owners, known, false );
		}
		catch ( Exception e )
		{
			NotifyStaff( host, "The ranks couldn't be applied, the previous ones stay: " + e.Message );
			_resolver ??= new SuperuserRankResolver( SuperuserDefaultRanks.Create(), owners, known, false );
		}

		_catalogsDirty = true;
		_staffKeys = null;
		Menu.DataChanged();
	}

	public bool Has( string actor, string permission ) => _resolver is not null && _resolver.Explain( actor, permission ).IsAllowed;

	/// <summary>
	/// Whether the player is staff: an owner, or holding one of Superuser's staff keys, a server setting's key, or a
	/// key a module uses for one of its menu lists. Only staff get the admin menu's data.
	/// </summary>
	public bool IsStaff( string steamId )
	{
		if ( _resolver is null || steamId is null ) return false;
		if ( _resolver.RankGroup( steamId ) == SuperuserGroup.OwnerId ) return true;
		_staffKeys ??= StaffKeys();
		foreach ( var key in _staffKeys )
			if ( Has( steamId, key ) ) return true;
		return false;
	}

	/// <summary>The staff keys change (a module registered or dropped a menu list).</summary>
	public void StaffKeysChanged()
	{
		_staffKeys = null;
	}

	List<string> StaffKeys()
	{
		var keys = SuperuserPermissions.Staff();
		foreach ( var key in _settingKeys )
			if ( !keys.Contains( key ) ) keys.Add( key );
		foreach ( var key in Menu.ListPermissions() )
			if ( key != "" && !keys.Contains( key ) ) keys.Add( key );
		return keys;
	}

	/// <summary>Whether the player may see players and profiles (admin.players.view or any player action); owners may.</summary>
	public bool SeesPlayers( string steamId )
	{
		if ( _resolver is null || steamId is null ) return false;
		if ( _resolver.RankGroup( steamId ) == SuperuserGroup.OwnerId ) return true;
		foreach ( var key in SuperuserPermissions.PlayerViewers() )
			if ( Has( steamId, key ) ) return true;
		return false;
	}

	/// <summary>Every permission key known now: Superuser's and the running modules' (a copy).</summary>
	public List<string> KnownPermissions()
	{
		var keys = SuperuserPermissions.All();
		foreach ( var key in _modulePermissions )
			if ( !keys.Contains( key ) ) keys.Add( key );
		return keys;
	}

	/// <summary>The module that registered a permission key; "" for Superuser's own.</summary>
	public string PermissionOwner( string key )
	{
		var index = _modulePermissions.IndexOf( key ?? "" );
		return index < 0 ? "" : _modulePermissionOwners[index];
	}

	/// <summary>The permission keys a module registered.</summary>
	public List<string> ModulePermissions( string owner )
	{
		var keys = new List<string>();
		for ( var i = 0; i < _modulePermissions.Count; i++ )
			if ( _modulePermissionOwners[i] == owner ) keys.Add( _modulePermissions[i] );
		return keys;
	}


	/// <summary>
	/// Registers a module's permission key with its title and help, and applies its default grant ("" nobody, or player,
	/// moderator, admin) the first time this server ever sees the key; never again, so an owner's later change sticks.
	/// Null when registered, else why not.
	/// </summary>
	public string RegisterPermission( string owner, string key, string title, string description, string defaultRank )
	{
		if ( !SuperuserKey.IsValid( key ) || !key.StartsWith( owner + "." ) ) return $"Permission '{key}' must be a lowercase key starting with '{owner}.'.";
		if ( key.StartsWith( "admin." ) || SuperuserPermissions.All().Contains( key ) ) return $"Permission '{key}' is Superuser's own; a module registers keys of its own only.";
		var rank = defaultRank ?? "";
		if ( rank != "" && rank != SuperuserRanks.PlayerGroup && rank != "moderator" && rank != "admin" )
			return $"Permission '{key}': its default rank is \"\" (nobody), player, moderator or admin, not '{rank}'.";
		var label = (title ?? "").Trim();
		var help = (description ?? "").Trim();
		if ( label == "" || label.Length > MaximumPermissionTitle || help.Length > MaximumPermissionDescription )
			return $"Permission '{key}' needs a title of 1-{MaximumPermissionTitle} characters and a description of at most {MaximumPermissionDescription}.";
		if ( !_modulePermissions.Contains( key ) )
		{
			if ( _modulePermissions.Count >= MaximumModulePermissions ) return $"At most {MaximumModulePermissions} module permissions.";
			_modulePermissions.Add( key );
			_modulePermissionOwners.Add( owner );
		}

		_permissionTitles[key] = label;
		_permissionDescriptions[key] = help;
		if ( !_permissionCategories.ContainsKey( key ) ) _permissionCategories[key] = SuperuserPermissionCategories.Of( key );
		if ( !_data.Ranks.IsDefaulted( key ) ) GrantDefault( owner, key, rank );
		return null;
	}

	// Keys Superuser added after servers already had their ranks: each goes to its default rank once (as a module's
	// would), so an existing server gets it like a new one, and an owner's later change sticks
	void GrantNewKeys()
	{
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.Screenshot ) ) GrantDefault( "superuser", SuperuserPermissions.Screenshot, "moderator" );
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.Vanish ) ) GrantDefault( "superuser", SuperuserPermissions.Vanish, "moderator" );
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.Unwarn ) ) GrantDefault( "superuser", SuperuserPermissions.Unwarn, "moderator" );
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.PlayersView ) ) GrantDefault( "superuser", SuperuserPermissions.PlayersView, "moderator" );
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.ModulesView ) ) GrantDefault( "superuser", SuperuserPermissions.ModulesView, "admin" );
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.AuditRead ) ) GrantDefault( "superuser", SuperuserPermissions.AuditRead, "admin" );
		if ( !_data.Ranks.IsDefaulted( SuperuserPermissions.Ip ) ) GrantDefault( "superuser", SuperuserPermissions.Ip, "admin" );
	}

	// Journaled and audited as the module's default grant; a failure is retried at the module's next start
	void GrantDefault( string owner, string key, string rank )
	{
		var refused = Commit( SuperuserJournalChange.DefaultGrant( key, rank ) );
		if ( refused is not null )
		{
			Log.Warning( $"Superuser: the default grant of {key} wasn't applied yet: {refused.Message}" );
			return;
		}

		if ( rank == "" ) return;
		Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, SuperuserRankResolver.Console, "Module " + owner, "grant", $"{key} {rank}", null, "success",
			$"Default grant by {owner}: {rank} may use {key}." );
	}

	/// <summary>A module permission's title, or "" for one no module registered.</summary>
	public string PermissionTitle( string key ) => _permissionTitles.ContainsKey( key ) ? _permissionTitles[key] : "";

	public string PermissionCategory( string key )
	{
		if ( key is not null && _permissionCategories.ContainsKey( key ) && _permissionCategories[key] != "" ) return _permissionCategories[key];
		return SuperuserPermissionCategories.Of( key );
	}

	public void SetPermissionCategory( string key, string category )
	{
		if ( string.IsNullOrEmpty( key ) ) return;
		_permissionCategories[key] = string.IsNullOrWhiteSpace( category ) ? SuperuserPermissionCategories.Of( key ) : category.Trim();
	}

	/// <summary>A module permission's description, or "".</summary>
	public string PermissionDescription( string key ) => _permissionDescriptions.ContainsKey( key ) ? _permissionDescriptions[key] : "";

	public bool IsPermission( string key ) => SuperuserPermissions.All().Contains( key ) || _modulePermissions.Contains( key );

	public void UnregisterPermissions( string owner )
	{
		for ( var i = _modulePermissions.Count - 1; i >= 0; i-- )
		{
			if ( _modulePermissionOwners[i] != owner ) continue;
			_permissionTitles.Remove( _modulePermissions[i] );
			_permissionDescriptions.Remove( _modulePermissions[i] );
			_modulePermissions.RemoveAt( i );
			_modulePermissionOwners.RemoveAt( i );
		}
	}

	/// <summary>The commands or ranks changed: every player's catalog is sent again where it differs.</summary>
	public void CatalogsChanged()
	{
		_catalogsDirty = true;
		Menu.DataChanged();
	}

	// ---- Shared state

	void Sync( SuperuserHost host )
	{
		var now = RealTime.Now;
		if ( _catalogsDirty )
		{
			_catalogsDirty = false;
			foreach ( var connection in _online.Values ) SendCatalog( host, connection, now );
			var ranks = RanksJson();
			if ( host.Ranks != ranks ) host.Ranks = ranks;
		}
		else if ( _catalogSent.Count > 0 )
		{
			// Only the players who haven't confirmed theirs, while they have tries left
			foreach ( var key in _catalogSent.Keys.ToList() )
				if ( _online.ContainsKey( key ) && _catalogTries[key] < CatalogTries ) SendCatalog( host, _online[key], now );
		}

		SyncGags( host );
		Vanish.Sync( this, host );
	}

	// A catalog counts as delivered only once the player confirms its number; until then it is sent again now and then
	void SendCatalog( SuperuserHost host, Connection connection, float now )
	{
		var id = PlayerId( connection );
		if ( id is null ) return;
		var json = SuperuserCatalog.Write( _resolver, _dispatcher, id, SuperuserSettingActions.MayChangeAny( this, id ) );
		var key = connection.Id.ToString();
		if ( _catalogs.ContainsKey( key ) && _catalogs[key] == json )
		{
			ForgetSent( key );
			return;
		}

		var again = _catalogSent.ContainsKey( key ) && _catalogSent[key] == json;
		if ( again && now - _catalogSentAt[key] < CatalogResendSeconds ) return;
		var tries = again ? _catalogTries[key] : 0;
		if ( tries >= CatalogTries ) return;
		if ( tries == CatalogTries - 1 ) Log.Warning( $"Superuser: {connection.DisplayName} hasn't confirmed their command list after {CatalogTries} tries; it is sent again only when it changes." );
		_catalogTries[key] = tries + 1;
		_catalogNumber++;
		_catalogSent[key] = json;
		_catalogNumbers[key] = _catalogNumber;
		_catalogSentAt[key] = now;
		host.SendCatalog( connection, _catalogNumber, json );
	}

	/// <summary>Command lists sent so far (resends included), and how many players haven't confirmed theirs yet.</summary>
	public int CatalogsSent => _catalogNumber;
	public int CatalogsUnconfirmed => _catalogSent.Count;

	/// <summary>A player's machine confirms it received catalog number <c>number</c>.</summary>
	public void CatalogReceived( Connection caller, int number )
	{
		if ( caller is null ) return;
		var key = caller.Id.ToString();
		if ( !_catalogNumbers.ContainsKey( key ) || _catalogNumbers[key] != number || !_limiter.Allow( key, RealTime.Now, 1 ) ) return;
		_catalogs[key] = _catalogSent[key];
		ForgetSent( key );
	}

	void ForgetSent( string key )
	{
		_catalogSent.Remove( key );
		_catalogNumbers.Remove( key );
		_catalogSentAt.Remove( key );
		_catalogTries.Remove( key );
	}

	void ForgetCatalog( string key )
	{
		_catalogs.Remove( key );
		ForgetSent( key );
	}

	string RanksJson()
	{
		var players = new JsonArray();
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is null ) continue;
			var json = new JsonObject();
			json["steamId"] = JsonValue.Create( id );
			json["rank"] = JsonValue.Create( _resolver.RankGroup( id ) );
			json["immunity"] = JsonValue.Create( _resolver.Immunity( id ) );
			var user = _data.Owners.Contains( id ) ? null : _data.Ranks.User( id );
			if ( user is not null && user.IsTemporary ) json["until"] = JsonValue.Create( user.Until );
			players.Add( json );
		}

		var root = new JsonObject();
		root["players"] = players;
		return root.ToJsonString();
	}

	// Gags start and end (lifted or expired) with a line to the player; every machine reads the list
	void SyncGags( SuperuserHost host )
	{
		var now = Now();
		var gagged = new HashSet<string>();
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is null ) continue;
			if ( _data.Ledger.Active( id, SuperuserModerationKind.VoiceGag, now ) is not null ) gagged.Add( id );
			else if ( _gagged.Contains( id ) ) Notify( host, connection, "Your gag has ended: other players can hear you and read your public chat again." );
		}

		_gagged = gagged;
		var ids = gagged.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var text = string.Join( ",", ids );
		if ( host.Gagged != text ) host.Gagged = text;
	}

	/// <summary>A gag changed: the list is sent again within the frame.</summary>
	public void GagsChanged( SuperuserHost host )
	{
		SyncGags( host );
		Menu.Bump( "players" );
	}

	// ---- Requests

	/// <summary>Spends one request of <c>caller</c>'s command budget (the one typed commands spend); false when it is used up.</summary>
	public bool SpendRequest( Connection caller ) => caller is not null && _limiter.Allow( caller.Id.ToString(), RealTime.Now, 1 );

	/// <summary>A player's request from the network: rate limited, validated, run, answered privately.</summary>
	public void Ask( SuperuserHost host, Connection caller, string json )
	{
		if ( caller is null ) return;
		Modules.Requested( caller );
		var key = caller.Id.ToString();
		if ( !_limiter.Allow( key, RealTime.Now, 1 ) )
		{
			if ( _slowNoticed.ContainsKey( key ) && RealTime.Now - _slowNoticed[key] < SlowNoticeSeconds ) return;
			_slowNoticed[key] = RealTime.Now;
			host.SendAnswer( caller, SuperuserCommandRunner.AnswerJson( "", "cancelled", "You're sending commands too fast; wait a moment." ) );
			return;
		}

		var request = SuperuserRequest.Parse( json );
		if ( request.Error is not null )
		{
			Malformed( caller, request.Problem );
			host.SendAnswer( caller, SuperuserCommandRunner.AnswerJson( "", "invalid", "That request couldn't be read: " + request.Error ) );
			return;
		}

		if ( _answered.Seen( key, request.Id ) )
		{
			// The same request again (a client retrying after a lost answer) runs once; another line under its id doesn't run
			var again = _answered.AnswerFor( key, request.Id, request.Line );
			if ( again is null ) Malformed( caller, "a request id already used for another command" );
			host.SendAnswer( caller, again ?? SuperuserCommandRunner.AnswerJson( request.Id, "invalid", "That request id was already used for another command." ) );
			return;
		}

		var result = SuperuserCommandRunner.Run( this, host, caller, request.Line );
		var answer = SuperuserCommandRunner.ResultJson( request.Id, result );
		_answered.Remember( key, request.Id, request.Line, answer );
		host.SendAnswer( caller, answer );
	}

	// A request that isn't one: audited like a refusal (once a minute per player, never in the day's last parts), with
	// what was wrong in Superuser's own words, never the client's text
	void Malformed( Connection caller, string problem )
	{
		var id = PlayerId( caller );
		if ( id is null ) return;
		AuditThrottled( "malformed|" + id, id, caller.DisplayName, "request", "", null, "invalid", "Malformed request: " + problem + "." );
	}

	/// <summary>Someone is joining (the game's adapter asks before they load in): why they are turned away, or null.</summary>
	public string Refusal( SuperuserGameAdapter adapter, Connection client )
	{
		var id = _ready ? PlayerId( client ) : null;
		if ( id is null ) return null;
		var ban = BanFor( adapter, client, id );
		if ( ban is null ) return null;
		var reason = BanText( ban, ban.Target != id );
		AuditRefusal( "join|" + id, id, client.DisplayName, "join", "", new List<string> { id }, reason );
		Evasion.Refused( this, client, id );
		return reason;
	}

	/// <summary>
	/// The ban that keeps this player out: their own, else an IP ban on the address they join from (dedicated servers)
	/// whose author outranks them (<see cref="HoldsBack"/>), skipping the address check for game admins. Null when none.
	/// </summary>
	public SuperuserModerationRecord BanFor( SuperuserGameAdapter adapter, Connection connection, string id )
	{
		var now = Now();
		var gameAdmin = _data.Ledger.HasIpBans && IsRuntimeOwner( adapter, connection );
		var ipHash = _data.Ledger.HasIpBans && !gameAdmin ? SuperuserEvasionHost.IpHash( this, connection ) : "";
		return _data.Ledger.BanFor( _resolver, id, ipHash, gameAdmin, now );
	}

	/// <summary>Whether an IP ban keeps this account out, by its author's rank when it was made (see <see cref="Keeps"/>).</summary>
	public bool HoldsBack( SuperuserModerationRecord ban, string id ) => Keeps( ban.Actor, ban.IpRank, id );

	/// <summary>Whether an address ban by <c>author</c> at immunity <c>rank</c> keeps this account out (<see cref="SuperuserRankResolver.KeptByAddressBan"/>).</summary>
	public bool Keeps( string author, int rank, string id ) => _resolver is not null && _resolver.KeptByAddressBan( author, rank, id );

	/// <summary>The ban screen's text: length, reason, punishment ID and the server's appeal text (<see cref="SuperuserCoreSettings.Appeal"/>).</summary>
	public string BanText( SuperuserModerationRecord ban, bool byAddress )
	{
		var registry = Settings.Registry;
		var appeal = registry.Definition( SuperuserCoreSettings.Appeal ) is null ? "" : registry.Value( SuperuserCoreSettings.Appeal );
		var template = registry.Definition( SuperuserCoreSettings.BanJoin ) is null ? "" : registry.Value( SuperuserCoreSettings.BanJoin );
		return SuperuserBanNotice.Text( ban, appeal, byAddress, template );
	}

	/// <summary>"permanently" or "until 2026-12-06 14:00 UTC".</summary>
	public static string Until( SuperuserModerationRecord record ) => record.Expires == 0 ? "permanently" : "until " + SuperuserUtc.Text( record.Expires );

	// ---- Module calls: the command being run, and the event being forwarded

	public SuperuserInvocation Invocation => _invocation;

	public void BeginInvocation( SuperuserInvocation invocation ) => _invocation = invocation;

	public void EndInvocation() => _invocation = null;

	public void BeginEvent() => _cancelled = false;

	/// <summary>Whether a module cancelled the event since <see cref="BeginEvent"/>.</summary>
	public bool Cancelled => _cancelled;

	public void Cancel() => _cancelled = true;

	// ---- Audit, notices, saving

	/// <summary>
	/// Makes a change durable before it happens: checked, written to the journal with the command's audit intent and
	/// read back, then applied. Null when applied; else the refusal to answer with ("Not saved: …" when the journal
	/// couldn't be written), and nothing changed.
	/// </summary>
	public SuperuserCommandResult Commit( SuperuserJournalChange change )
	{
		var now = Now();
		var problem = change.Check( _data, now );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "conflict", problem );
		var unsaved = _journal.Commit( _store, change );
		if ( unsaved is not null ) return SuperuserCommandResult.Refused( "failed", "Not saved: " + unsaved );
		problem = change.Apply( _data, now );
		if ( problem is not null ) return SuperuserCommandResult.Refused( "failed", problem );
		Menu.DataChanged();
		return null;
	}

	/// <summary>
	/// Writes a module file (<c>json</c> null deletes it): checked, journaled and read back, then written over the older
	/// copy and read back. When the journal has it but the copy can't be written yet, it is kept and tried again with
	/// the other saves (staff hear why), reads see it meanwhile, and the journal holds it through a crash. Null when
	/// saved, else why not in plain words (nothing changed).
	/// </summary>
	public string WriteModuleData( string module, string name, string json )
	{
		var files = _data.ModuleData;
		var now = Now();
		var problem = files.Check( _store, module, name, json, now );
		if ( problem is not null ) return problem;
		if ( _journal.Live >= SuperuserJournal.MaximumFiles - JournalStaffReserve )
			return "Not saved: Superuser is still saving earlier changes; try again in a moment.";
		var generation = files.NextGeneration( _store, module, name, now );
		var unsaved = _journal.Commit( _store, SuperuserJournalChange.ModuleState( SuperuserModuleChanges.Data( module, name, generation, json ) ) );
		if ( unsaved is not null ) return "Not saved: " + unsaved;
		problem = files.Apply( _store, module, name, json, generation, now );
		if ( problem is null ) files.Settled( module, name );
		else if ( files.WriteProblem( module, name ) is null ) files.Defer( module, name, json, generation );
		else return "Not saved: " + problem;
		return null;
	}

	/// <summary>A module file's JSON, or null when it was never written. Throws in plain words when no good copy is left.</summary>
	public string ReadModuleData( string module, string name )
	{
		var problem = SuperuserModuleData.NameProblem( module, name );
		if ( problem is not null ) throw new Exception( problem );
		return _data.ModuleData.Read( _store, module, name, Now() );
	}

	/// <summary>Adds an audit entry (returned, or null when it couldn't be); a failure becomes a warning, never a failed command.</summary>
	public SuperuserAuditEntry Audit( string id, SuperuserAuditStage stage, string actor, string actorName, string command, string arguments, List<string> targets,
		string outcome, string message )
	{
		string failed;
		SuperuserAuditEntry entry = null;
		try
		{
			entry = SuperuserAuditEntry.Create( id, stage, Now(), actor, actorName, command, arguments, targets, outcome, message );
			failed = _data.Audit.Append( _store, entry );
		}
		catch ( Exception e )
		{
			failed = e.Message;
		}

		if ( failed is null )
		{
			Menu.Audited( entry );
			return entry;
		}

		Log.Warning( "Superuser: an audit entry wasn't logged: " + failed );
		return null;
	}

	/// <summary>Appends an entry made earlier (<see cref="SuperuserAuditEntry.Create"/>), e.g. one held back until it is worth logging.</summary>
	public void AuditMade( SuperuserAuditEntry entry )
	{
		string failed;
		try
		{
			failed = _data.Audit.Append( _store, entry );
		}
		catch ( Exception e )
		{
			failed = e.Message;
		}

		if ( failed is not null ) Log.Warning( "Superuser: an audit entry wasn't logged: " + failed );
	}

	/// <summary>
	/// Audits a refusal (no permission, a banned player joining) at most once a minute per key, with how many were left
	/// out since, and never in the day's last parts, which stay for staff actions.
	/// </summary>
	public void AuditRefusal( string key, string actor, string actorName, string command, string arguments, List<string> targets, string message )
	{
		AuditThrottled( key, actor, actorName, command, arguments, targets, "denied", message );
	}

	void AuditThrottled( string key, string actor, string actorName, string command, string arguments, List<string> targets, string outcome, string message )
	{
		if ( _data.Audit.Part >= SuperuserAuditFormat.MaximumPartsPerDay - StaffOnlyAuditParts ) return;
		var now = RealTime.Now;
		if ( _refusedAt.ContainsKey( key ) && now - _refusedAt[key] < RefusalAuditSeconds )
		{
			_refusedSince[key] = (_refusedSince.ContainsKey( key ) ? _refusedSince[key] : 0) + 1;
			return;
		}

		if ( _refusedAt.Count >= MaximumRefusalKeys )
		{
			_refusedAt.Clear();
			_refusedSince.Clear();
		}

		var skipped = _refusedSince.ContainsKey( key ) ? _refusedSince[key] : 0;
		_refusedAt[key] = now;
		_refusedSince[key] = 0;
		var more = skipped > 0 ? $" ({skipped} more like it in the last minute)" : "";
		var named = targets is null ? null : targets.Take( SuperuserAuditEntry.MaximumRefusalTargets ).ToList();
		Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, actor, actorName, command,
			SuperuserAuditEntry.Brief( arguments, SuperuserAuditEntry.MaximumRefusalText ), named, outcome,
			SuperuserAuditEntry.Brief( message, SuperuserAuditEntry.MaximumRefusalText ) + more );
	}

	/// <summary>A chat line for one player.</summary>
	public void Notify( SuperuserHost host, Connection connection, string text )
	{
		if ( connection is not null ) host.SendNotice( connection, text );
	}

	/// <summary>A problem for staff: logged as a warning, sent to every online player who reads the audit, kept for staff who join later.</summary>
	public void NotifyStaff( SuperuserHost host, string text )
	{
		Log.Warning( "Superuser: " + text );
		Menu.Warned( text );
		TellStaff( host, text );
	}

	/// <summary>News for staff (no problem): logged as information, sent and kept like <see cref="NotifyStaff"/>.</summary>
	public void InformStaff( SuperuserHost host, string text )
	{
		Log.Info( "Superuser: " + text );
		TellStaff( host, text );
	}

	/// <summary>A line for every online player holding <c>permission</c> (staff alerts), logged as information.</summary>
	/// <summary>
	/// <see cref="TellHolders"/> about player <c>subject</c>: while they are vanished, only to holders who may find
	/// vanished players (to the rest they read as offline, so nothing is said).
	/// </summary>
	public void TellHoldersAbout( SuperuserHost host, string permission, string subject, string text )
	{
		if ( !Vanish.IsVanished( subject ) )
		{
			TellHolders( host, permission, text );
			return;
		}

		Log.Info( "Superuser: " + text );
		if ( !ChatAlertsOn() ) return;
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is not null && Has( id, permission ) && Vanish.MayFind( this, id ) ) host.SendNotice( connection, "Superuser: " + text );
		}
	}

	public void TellHolders( SuperuserHost host, string permission, string text )
	{
		Log.Info( "Superuser: " + text );
		if ( !ChatAlertsOn() ) return;
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is not null && Has( id, permission ) ) host.SendNotice( connection, "Superuser: " + text );
		}
	}

	/// <summary>Whether staff chat notifications (<see cref="SuperuserCoreSettings.AlertsChat"/>) are on.</summary>
	public bool ChatAlertsOn() => Settings.Registry.Value( SuperuserCoreSettings.AlertsChat ) != "false";

	/// <summary>
	/// Records what a join showed for ban evasion (<see cref="SuperuserEvasionChanges.Identity"/>): journaled like
	/// every change while the journal has room left for staff changes; past that (a join flood), or when the journal
	/// can't be written, kept in memory and saved with the next save.
	/// </summary>
	public void Observe( JsonObject change )
	{
		var made = SuperuserJournalChange.Evasion( change );
		if ( _journal.Live < SuperuserJournal.MaximumFiles - JournalStaffReserve && Commit( made ) is null ) return;
		var now = Now();
		var problem = made.Check( _data, now ) ?? made.Apply( _data, now ) ?? "";
		if ( problem != "" && problem != _observeError ) Log.Warning( "Superuser: a join's ban-evasion identifiers weren't kept: " + problem );
		_observeError = problem;
	}

	void TellStaff( SuperuserHost host, string text )
	{
		_notices.Add( text );
		if ( _notices.Count > KeptNotices ) _notices.RemoveAt( 0 );
		if ( !ChatAlertsOn() ) return;
		foreach ( var connection in _online.Values )
		{
			var id = PlayerId( connection );
			if ( id is not null && Has( id, SuperuserPermissions.AuditRead ) ) host.SendNotice( connection, "Superuser: " + text );
		}
	}
	void Save( SuperuserHost host, float now )
	{
		if ( !_data.IsDirty || now < _saveAt ) return;
		var failed = _data.SaveNext( _store, Now() );
		Confirm( host, _data.LastKind, failed );
		if ( failed is null )
		{
			_saveError = "";
			return;
		}

		_saveAt = now + SaveRetrySeconds;
		if ( failed == _saveError ) return;
		_saveError = failed;
		NotifyStaff( host, failed + " Trying again every few seconds; changes are kept until then." );
	}

	/// <summary>
	/// The caller's change is in memory; they hear "Saved." once each changed kind is on disk, or why not yet. A host
	/// that took over saves to no disk, so nobody waits there.
	/// </summary>
	public void AwaitSave( Connection caller )
	{
		if ( caller is null || _migrated || Storage.Buffered is not null ) return;
		foreach ( var kind in _data.ChangedKinds() )
		{
			if ( _awaiting.Count >= MaximumAwaiting ) return;
			_awaiting.Add( caller );
			_awaitingKinds.Add( kind );
			_awaitingSince.Add( _data.SavesStarted );
			_awaitingTold.Add( false );
		}
	}

	// Only a save begun after the change holds it: an earlier one still under way says nothing about it
	void Confirm( SuperuserHost host, string kind, string failed )
	{
		for ( var i = _awaiting.Count - 1; i >= 0; i-- )
		{
			if ( _awaitingKinds[i] != kind || _data.LastSaveStarted <= _awaitingSince[i] ) continue;
			if ( failed is null )
			{
				_awaiting.RemoveAt( i );
				_awaitingKinds.RemoveAt( i );
				_awaitingSince.RemoveAt( i );
				_awaitingTold.RemoveAt( i );
			}
			else if ( !_awaitingTold[i] )
			{
				_awaitingTold[i] = true;
				Notify( host, _awaiting[i], $"Not saved yet: {failed} Superuser keeps trying; the change is in force, and the journal keeps it across a restart." );
			}
		}
	}

	/// <summary>Saves what is still unsaved right away (the host object is going away), a bounded number of times.</summary>
	public void Flush()
	{
		if ( !_ready ) return;
		var problem = Checkpoint();
		if ( problem is not null ) Log.Warning( "Superuser: shutdown save failed: " + problem );
	}

	public string Checkpoint()
	{
		var now = Now();
		string error = null;
		for ( var i = 0; i < SuperuserData.MaximumSaveCalls && _data.IsDirty; i++ )
		{
			error = _data.SaveNext( _store, now );
			if ( error is not null ) break;
		}
		for ( var i = 0; i < SuperuserJournal.MaximumFiles && !_data.IsDirty && _journal.Waiting > 0; i++ )
		{
			var before = _journal.Waiting;
			_journal.Drain( _store, now );
			if ( before == _journal.Waiting ) break;
		}
		Menu.Flush( this );
		var playerError = PlayerStorage is null ? null : PlayerStorage.FlushDirty( now );
		if ( _data.IsDirty || _journal.Waiting > 0 ) return error ?? "The journal or documents could not be saved.";
		var diskError = Storage.Buffered is null ? null : Storage.Buffered.FlushDirty();
		return diskError ?? playerError;
	}

	/// <summary>This state gives way to another (a host that took over starts over on what it was handed): its modules stop and what it changed is saved where it keeps its data.</summary>
	public void Retire()
	{
		Modules.StopAll( this );
		Flush();
	}

	void Backup( SuperuserHost host )
	{
		// Old audit days go a batch a check, never while a backup writes a file a frame
		if ( !_backingUp ) PruneAudit( host );
		var day = SuperuserUtc.Day( Now() );
		if ( day == _backupDay ) return;
		_backingUp = !_data.BackupStep( _store, day );
		if ( _backingUp ) return;
		var problem = _data.BackupProblem;
		if ( problem is null )
		{
			// A kind waiting for its save is backed up at a later check
			if ( _data.BackupWaiting ) return;
			_backupDay = day;
			_backupError = "";
			return;
		}

		if ( problem == _backupError ) return;
		_backupError = problem;
		NotifyStaff( host, problem );
	}

	void PruneAudit( SuperuserHost host )
	{
		var days = Math.Clamp( (int)Settings.Registry.Number( SuperuserCoreSettings.AuditRetention ), SuperuserAuditFormat.MinimumKeptDays, SuperuserAuditFormat.MaximumKeptDays );
		var problem = (Storage.Buffered is null ? _data.PruneAudit( _store, Now(), days )
			: SuperuserDayParts.Prune( _store, SuperuserDailyLog.Folder, SuperuserUtc.Day( Now() - days * 86400L ), days )) ?? "";
		if ( problem != "" && problem != _pruneError ) NotifyStaff( host, problem );
		_pruneError = problem;
	}
}

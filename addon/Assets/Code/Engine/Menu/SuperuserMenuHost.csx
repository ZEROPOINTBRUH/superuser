/// <summary>
/// The admin menu's data on the host. A staff member's menu says hello; from then on the host pushes them, by RPC to
/// their connection alone, what they may see whenever it changes (their access, the server, problems, recent
/// activity, their commands, settings and modules) and the version of every paged list. They ask for one page of a
/// list at a time (<see cref="SuperuserMenuLists"/>), checked against their permissions on every request. Players
/// without a staff permission get nothing at all; someone demoted hears once that their access ended.
/// </summary>
public sealed class SuperuserMenuHost
{
	public const int PageSize = 20;

	/// <summary>The largest message sent to a client, in characters (RPC strings of 256 KB went through, probe 9).</summary>
	public const int MaximumMessage = 196608;

	const float PushSeconds = 0.25f;
	const float PingSeconds = 2f;
	const int PingStep = 25;
	const int MaximumSubscribers = 128;
	const int MaximumModuleLists = 256;
	const int KeptActivity = 10;
	const int KeptDeparted = 50;
	const int KeptWarnings = 8;
	const int KeptModuleProblems = 16;

	Dictionary<string, SuperuserMenuSubscriber> _subscribers = new Dictionary<string, SuperuserMenuSubscriber>();
	Dictionary<string, int> _versions = new Dictionary<string, int>();
	Dictionary<string, long> _joined = new Dictionary<string, long>();
	Dictionary<string, int> _pings = new Dictionary<string, int>();
	List<SuperuserMenuDeparted> _departed = new List<SuperuserMenuDeparted>();
	List<SuperuserAuditEntry> _activity = new List<SuperuserAuditEntry>();
	List<string> _lists = new List<string>();
	List<string> _listOwners = new List<string>();
	List<string> _listPermissions = new List<string>();
	List<SuperuserMenuModuleProblem> _problems = new List<SuperuserMenuModuleProblem>();
	SuperuserRateLimiter _limiter = new SuperuserRateLimiter( 40, 20 );
	SuperuserMenuSeen _seen = new SuperuserMenuSeen();
	List<string> _warnings = new List<string>();
	bool _changed = true;
	float _pushedAt = -100f;
	float _pingedAt = -100f;
	int _settingsVersion = -1;
	int _alertsVersion = -1;
	string _pushError = "";
	string _tooLarge = "";

	// Who is staff, worked out once per push round (every subscriber's online part asks for every player)
	Dictionary<string, bool> _roundStaff = new Dictionary<string, bool>();
	// The command list last sent to each player who isn't staff (by connection), so it goes again only when it changed
	Dictionary<string, string> _playerCommands = new Dictionary<string, string>();

	/// <summary>When the host started (UTC Unix seconds).</summary>
	public long Started { get; private set; } = SuperuserHostState.Now();

	/// <summary>The players seen across sessions (names, first and last seen, addresses).</summary>
	public SuperuserSeenBook Seen => _seen.Book;
	public bool CanConvert => _seen.CanConvert && !Audit.IsLoading && !Audit.Exporting;

	/// <summary>The audit log as the Logs section reads it.</summary>
	public SuperuserMenuAudit Audit { get; private set; } = new SuperuserMenuAudit();

	/// <summary>Bytes of menu data sent since the start, for measuring.</summary>
	public long BytesSent { get; private set; }

	/// <summary>The version of a paged list (goes up whenever it changed).</summary>
	public int Version( string list ) => _versions.ContainsKey( list ) ? _versions[list] : 0;

	/// <summary>A list changed: staff hear its new version and fetch again the pages they still show.</summary>
	public void Bump( string list )
	{
		_versions[list] = Version( list ) + 1;
		_changed = true;
	}

	/// <summary>Something every pushed part may depend on changed (ranks, modules, settings): everything is worked out again.</summary>
	public void Changed()
	{
		_changed = true;
	}

	/// <summary>Moderation, ranks or modules changed: every list built on them goes stale.</summary>
	public void DataChanged()
	{
		Bump( "players" );
		Bump( "recent" );
		Bump( "seen" );
		Bump( "restrictions" );
		Bump( "profile" );
		Bump( "history" );
		Bump( "notes" );
		Bump( "ranks" );
		Bump( "rank" );
		Bump( "members" );
		Bump( "user" );
		Bump( "permissions" );
		Bump( "granted" );
		Bump( "modules" );
		Bump( "module" );
		Bump( "commands" );
		Bump( "addresses" );
		Bump( "linked" );
		Bump( "evidence" );
		Bump( "reports" );
		foreach ( var list in _lists ) Bump( list );
	}

	// ---- Players coming and going

	public void Joined( Connection connection, string steamId )
	{
		_joined[steamId] = SuperuserHostState.Now();
		_seen.Join( connection, steamId );
		for ( var i = _departed.Count - 1; i >= 0; i-- )
			if ( _departed[i].SteamId == steamId ) _departed.RemoveAt( i );
		Bump( "players" );
		Bump( "recent" );
		Bump( "seen" );
		Bump( "profile" );
		Bump( "addresses" );
		Bump( "reports" );
		_changed = true;
	}

	public void Left( Connection connection, string steamId, bool vanished )
	{
		_subscribers.Remove( connection.Id.ToString() );
		_limiter.Forget( connection.Id.ToString() );
		if ( steamId is null ) return;
		var now = SuperuserHostState.Now();
		var joined = _joined.ContainsKey( steamId ) ? _joined[steamId] : now;
		_joined.Remove( steamId );
		_pings.Remove( steamId );
		_seen.Leave( steamId );
		_departed.Insert( 0, new SuperuserMenuDeparted( steamId, connection.DisplayName, joined, now, vanished ) );
		if ( _departed.Count > KeptDeparted ) _departed.RemoveAt( _departed.Count - 1 );
		Bump( "players" );
		Bump( "recent" );
		Bump( "seen" );
		Bump( "profile" );
		Bump( "reports" );
		_changed = true;
	}

	/// <summary>When an online player joined (UTC Unix seconds); 0 when unknown.</summary>
	public long JoinedAt( string steamId ) => _joined.ContainsKey( steamId ) ? _joined[steamId] : 0;

	/// <summary>Players who left this session, newest first (a copy).</summary>
	public List<SuperuserMenuDeparted> Departed() => _departed.ToList();

	/// <summary>An audit entry was written: it shows in the Logs section, and an outcome in staff's recent activity.</summary>
	public void Audited( SuperuserAuditEntry entry )
	{
		if ( entry is null ) return;
		Audit.Audited( entry );
		Bump( "audit" );
		if ( entry.Stage != SuperuserAuditStage.Outcome ) return;
		_activity.Insert( 0, entry );
		if ( _activity.Count > KeptActivity ) _activity.RemoveAt( _activity.Count - 1 );
	}

	/// <summary>A storage problem staff should see on Home this session (a damaged file read from its backup, a dropped change).</summary>
	public void Warned( string text )
	{
		if ( string.IsNullOrEmpty( text ) || _warnings.Contains( text ) ) return;
		_warnings.Add( text );
		if ( _warnings.Count > KeptWarnings ) _warnings.RemoveAt( 0 );
		_changed = true;
	}

	/// <summary>The storage problems of this session, oldest first (a copy).</summary>
	public List<string> Warnings() => _warnings.ToList();

	/// <summary>Every list with a version (Superuser's and modules'), for the client to compare.</summary>
	public List<string> ListNames() => _versions.Keys.ToList();

	/// <summary>The latest outcomes, newest first (a copy).</summary>
	public List<SuperuserAuditEntry> Activity() => _activity.ToList();

	// ---- Module lists

	/// <summary>A module's menu list: its name starts with the module id and a dot; reading it takes <paramref name="permission"/>. Null when registered, else why not.</summary>
	public string RegisterList( string owner, string list, string permission )
	{
		if ( list is null || !list.StartsWith( owner + "." ) || !SuperuserKey.IsValid( list ) ) return $"Menu list '{list}' must be a lowercase key starting with '{owner}.'.";
		if ( _lists.Contains( list ) ) return $"Menu list '{list}' is already registered.";
		if ( _lists.Count >= MaximumModuleLists ) return $"At most {MaximumModuleLists} module menu lists.";
		_lists.Add( list );
		_listOwners.Add( owner );
		_listPermissions.Add( permission ?? "" );
		Bump( list );
		return null;
	}

	public void UnregisterLists( string owner )
	{
		for ( var i = _lists.Count - 1; i >= 0; i-- )
		{
			if ( _listOwners[i] != owner ) continue;
			Bump( _lists[i] );
			_lists.RemoveAt( i );
			_listOwners.RemoveAt( i );
			_listPermissions.RemoveAt( i );
		}

		for ( var i = _problems.Count - 1; i >= 0; i-- )
			if ( _problems[i].Owner == owner ) _problems.RemoveAt( i );
		_changed = true;
	}

	/// <summary>A module's problem for staff's Home (same id replaces); null when kept, else why not.</summary>
	public string Problem( SuperuserMenuModuleProblem problem )
	{
		if ( !problem.Id.StartsWith( problem.Owner + "." ) || problem.Id.Length > SuperuserKey.MaximumLength ) return $"Problem id '{problem.Id}' must start with '{problem.Owner}.'.";
		if ( problem.Severity != "red" && problem.Severity != "amber" ) return "A problem's severity is \"red\" or \"amber\".";
		var kept = 0;
		for ( var i = _problems.Count - 1; i >= 0; i-- )
		{
			if ( _problems[i].Id == problem.Id ) _problems.RemoveAt( i );
			else if ( _problems[i].Owner == problem.Owner ) kept++;
		}

		if ( kept >= KeptModuleProblems ) return $"At most {KeptModuleProblems} problems per module.";
		_problems.Add( problem );
		_changed = true;
		return null;
	}

	public void ClearProblem( string id )
	{
		for ( var i = _problems.Count - 1; i >= 0; i-- )
			if ( _problems[i].Id == id ) _problems.RemoveAt( i );
		_changed = true;
	}

	/// <summary>The modules' problems (a copy).</summary>
	public List<SuperuserMenuModuleProblem> ModuleProblems() => _problems.ToList();

	/// <summary>The module owning a menu list and the permission to read it; null owner when no module has it.</summary>
	public string ListOwner( string list )
	{
		var index = _lists.IndexOf( list ?? "" );
		return index < 0 ? null : _listOwners[index];
	}

	/// <summary>The menu lists a module registered.</summary>
	public List<string> Lists( string owner )
	{
		var lists = new List<string>();
		for ( var i = 0; i < _lists.Count; i++ )
			if ( _listOwners[i] == owner ) lists.Add( _lists[i] );
		return lists;
	}

	public string ListPermission( string list )
	{
		var index = _lists.IndexOf( list ?? "" );
		return index < 0 ? "" : _listPermissions[index];
	}

	/// <summary>The permissions modules gave their menu lists (they make their holders staff).</summary>
	public List<string> ListPermissions() => _listPermissions.ToList();

	// ---- Each frame

	public void Update( SuperuserHostState state, SuperuserHost host )
	{
		_seen.Update( state, host, this );
		Audit.Update( state, host, this );
		var now = RealTime.Now;
		if ( now - _pingedAt >= PingSeconds )
		{
			_pingedAt = now;
			Pings( state );
		}

		// A setting changed (a value, a rank's own value, a module's settings coming or going): everyone's copy is redone
		if ( state.Settings.Version != _settingsVersion )
		{
			_settingsVersion = state.Settings.Version;
			_changed = true;
		}
		if ( state.JoinWatch.Version != _alertsVersion )
		{
			_alertsVersion = state.JoinWatch.Version;
			_changed = true;
		}


		// A hello inside the few seconds after the last reset was kept for when they have passed
		foreach ( var subscriber in _subscribers.Values )
			if ( subscriber.ResetDue( now ) ) _changed = true;
		if ( !_changed || now - _pushedAt < PushSeconds ) return;
		_pushedAt = now;
		_changed = false;
		_roundStaff.Clear();
		Enlist( state );
		foreach ( var subscriber in _subscribers.Values.ToList() )
		{
			try
			{
				Push( state, host, subscriber );
			}
			catch ( Exception e )
			{
				if ( e.Message != _pushError ) Log.Warning( "Superuser: the menu's data couldn't be sent: " + e.Message );
				_pushError = e.Message;
			}
		}

		try
		{
			PushPlayers( state, host );
		}
		catch ( Exception e )
		{
			if ( e.Message != _pushError ) Log.Warning( "Superuser: players' commands couldn't be sent: " + e.Message );
			_pushError = e.Message;
		}
	}

	// Players who aren't staff get no menu, but their command bar still suggests the commands they may run: only that
	// part, {"op":"state","commands":[…]}, whenever it changed for them (a rank change, a module's commands)
	void PushPlayers( SuperuserHostState state, SuperuserHost host )
	{
		var online = new HashSet<string>();
		foreach ( var connection in state.Players() )
		{
			var key = connection.Id.ToString();
			online.Add( key );
			var id = SuperuserHostState.PlayerId( connection );
			// Staff get theirs with the menu; forgetting what they last got here sends it again if they stop being staff
			if ( _subscribers.ContainsKey( key ) || id is null || IsStaffThisRound( state, id ) )
			{
				_playerCommands.Remove( key );
				continue;
			}

			var commands = SuperuserMenuCommandsJson.Catalog( state, id ).ToJsonString();
			if ( _playerCommands.ContainsKey( key ) && _playerCommands[key] == commands ) continue;
			if ( !_playerCommands.ContainsKey( key ) && _playerCommands.Count >= MaximumSubscribers * 2 ) continue;
			_playerCommands[key] = commands;
			Send( host, connection, "{\"op\":\"state\",\"commands\":" + commands + "}" );
		}

		foreach ( var key in _playerCommands.Keys.ToList() )
			if ( !online.Contains( key ) ) _playerCommands.Remove( key );
	}

	// Staff online whose menu hasn't said hello yet (made staff by a key, not a rank change) are fed all the same
	void Enlist( SuperuserHostState state )
	{
		foreach ( var connection in state.Players() )
		{
			var key = connection.Id.ToString();
			if ( _subscribers.ContainsKey( key ) || _subscribers.Count >= MaximumSubscribers ) continue;
			var id = SuperuserHostState.PlayerId( connection );
			if ( state.IsStaff( id ) ) _subscribers[key] = new SuperuserMenuSubscriber( connection, id );
		}
	}

	/// <summary>Saves the seen players now (the host is going away).</summary>
	public void Flush( SuperuserHostState state )
	{
		_seen.Flush( state );
	}

	// Pings move all the time: the players list is stale only when one moved enough to matter
	void Pings( SuperuserHostState state )
	{
		foreach ( var connection in state.Players() )
		{
			var id = SuperuserHostState.PlayerId( connection );
			var ping = (int)connection.Ping;
			if ( _pings.ContainsKey( id ) && Math.Abs( _pings[id] - ping ) < PingStep ) continue;
			_pings[id] = ping;
			Bump( "players" );
		}
	}

	void Push( SuperuserHostState state, SuperuserHost host, SuperuserMenuSubscriber subscriber )
	{
		if ( state.FindPlayer( subscriber.SteamId ) is null )
		{
			_subscribers.Remove( subscriber.Key );
			return;
		}

		if ( !state.IsStaff( subscriber.SteamId ) )
		{
			_subscribers.Remove( subscriber.Key );
			Send( host, subscriber.Connection, SuperuserMenuParts.Revoked() );
			return;
		}
		subscriber.ApplyReset( RealTime.Now );
		var message = SuperuserMenuParts.Changes( state, host, this, subscriber );
		if ( message is null ) return;
		if ( message.Length <= MaximumMessage )
		{
			Send( host, subscriber.Connection, message );
			subscriber.Commit();
			return;
		}

		// Too large as one: each part goes as its own message; only a part over the cap by itself stays unsent (and goes
		// again with its next change)
		for ( var i = 0; i < subscriber.PendingCount; i++ )
		{
			var part = subscriber.PendingMessage( i );
			if ( part.Length > MaximumMessage )
			{
				var warning = $"Superuser: the menu's {subscriber.PendingPart( i )} part for {subscriber.SteamId} is {part.Length} characters, over {MaximumMessage}; not sent.";
				if ( warning != _tooLarge ) Log.Warning( warning );
				_tooLarge = warning;
				continue;
			}
			Send( host, subscriber.Connection, part );
			subscriber.CommitPending( i );
		}
		subscriber.Discard();
	}

	/// <summary>Whether the player is staff, asked once per push round.</summary>
	public bool IsStaffThisRound( SuperuserHostState state, string steamId )
	{
		if ( _roundStaff.ContainsKey( steamId ) ) return _roundStaff[steamId];
		var staff = state.IsStaff( steamId );
		_roundStaff[steamId] = staff;
		return staff;
	}

	// ---- Requests

	/// <summary>A menu request from a client: rate limited, read strictly, answered only to staff (anyone else gets nothing).</summary>
	public void Ask( SuperuserHostState state, SuperuserHost host, Connection caller, string json )
	{
		var key = caller.Id.ToString();
		if ( !_limiter.Allow( key, RealTime.Now, 1 ) ) return;
		var id = SuperuserHostState.PlayerId( caller );
		if ( id is null ) return;
		var request = SuperuserMenuRequest.Parse( json );
		if ( request is null ) return;
		if ( !state.IsStaff( id ) )
		{
			// A player's menu data was made again (empty): their command list goes again with the next push. Nothing else
			// is answered to someone who isn't staff
			if ( request.Op == "hello" && _playerCommands.Remove( key ) ) _changed = true;
			return;
		}

		if ( request.Op == "hello" ) Hello( state, host, caller, id );
		else if ( _subscribers.ContainsKey( key ) ) Page( state, host, caller, id, request );
	}

	// The client's menu was made again: everything goes again with the next push (at most every few seconds)
	void Hello( SuperuserHostState state, SuperuserHost host, Connection caller, string id )
	{
		var key = caller.Id.ToString();
		if ( !_subscribers.ContainsKey( key ) )
		{
			if ( _subscribers.Count >= MaximumSubscribers ) return;
			_subscribers[key] = new SuperuserMenuSubscriber( caller, id );
		}

		_subscribers[key].Reset();
		_changed = true;
	}

	void Page( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, SuperuserMenuRequest request )
	{
		JsonObject answer;
		try
		{
			answer = request.Op == "log" ? Audit.Answer( state, actor, request ) : SuperuserMenuLists.Answer( state, host, this, caller, actor, request );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Superuser: the menu list '{request.List}' failed: {e.Message}" );
			answer = SuperuserMenuLists.Failed( "The host couldn't make that list: " + e.Message );
		}

		answer["op"] = JsonValue.Create( request.Op );
		answer["id"] = JsonValue.Create( request.Id );
		answer["version"] = JsonValue.Create( Version( request.Op == "log" ? "audit" : request.List ) );
		var text = answer.ToJsonString();
		if ( text.Length > MaximumMessage )
		{
			var refused = SuperuserMenuLists.Failed( "That page is too large to send." );
			refused["op"] = JsonValue.Create( request.Op );
			refused["id"] = JsonValue.Create( request.Id );
			text = refused.ToJsonString();
		}

		Send( host, caller, text );
	}

	void Send( SuperuserHost host, Connection to, string json )
	{
		BytesSent += json.Length;
		host.SendMenu( to, json );
	}
}

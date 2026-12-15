/// <summary>
/// Vanish on one machine, from the lists the host shares (<see cref="SuperuserHost.Vanished"/>,
/// <see cref="SuperuserHost.VanishSeers"/>). A machine that may not see vanished staff (its player lacks
/// admin.vanish) hides their bodies through the game's adapter every frame, so a respawned body, or one this machine
/// only just received (a late join), is hidden before it is drawn; it shows them again when the vanish ends. The game's
/// player lists leave them out there, or mark them for staff, and staff (and the vanished player) get the HUD marks
/// (<see cref="SuperuserVanishHud"/>). The host machine never hides anyone: it runs the game for everyone. Costs
/// nothing while nobody is vanished.
/// </summary>
public sealed class SuperuserVanishView
{
	const float MapSeconds = 1f;

	string _vanishedText = "";
	string _seersText = "";
	HashSet<string> _vanished = new HashSet<string>();
	// The vanished players' connections (Connection.Id), mapped from the Steam IDs when the list or the players
	// change, so the per-frame checks compare ids and make no strings
	HashSet<Guid> _connections = new HashSet<Guid>();
	int _connectionCount = -1;
	float _mappedAt = -100f;
	List<GameObject> _hidden = new List<GameObject>();
	bool _listed;
	bool _hasPlayer;
	Guid _local;
	string _adapterError = "";
	SuperuserVanishHud _hud;

	/// <summary>Whether this machine's own player is vanished now.</summary>
	public bool IsLocalVanished { get; private set; }

	/// <summary>Whether this machine sees vanished players (the host, or a player holding admin.vanish).</summary>
	public bool CanSee { get; private set; } = true;

	/// <summary>How many players are vanished.</summary>
	public int Count => _vanished.Count;

	/// <summary>How many bodies this machine hides now.</summary>
	public int Hidden => _hidden.Count;

	public bool IsVanished( string steamId ) => steamId is not null && _vanished.Contains( steamId );

	/// <summary>Whether this online player is vanished (no allocation: for per-frame checks).</summary>
	public bool IsOnlineVanished( Connection connection ) => connection is not null && _connections.Contains( connection.Id );

	public void Update( SuperuserHost host )
	{
		var local = Connection.Local is null ? Guid.Empty : Connection.Local.Id;
		if ( host.Vanished != _vanishedText || host.VanishSeers != _seersText || local != _local ) Read( host, local );
		if ( _vanished.Count == 0 && _hidden.Count == 0 && !_listed && _hud is null ) return;
		if ( Connection.All.Count != _connectionCount || RealTime.Now - _mappedAt >= MapSeconds ) Map();
		var adapter = host.Adapter;
		try
		{
			RevealEnded( adapter );
			if ( adapter is not null && !CanSee ) ConcealVanished( adapter );
			Lists( adapter );
		}
		catch ( Exception e )
		{
			// The adapter is the game's code: each new error is logged once, and the next frame tries again
			if ( e.Message != _adapterError ) Log.Warning( "Superuser: the game's adapter failed at vanish: " + e.Message );
			_adapterError = e.Message;
		}

		Marks( host );
	}

	// The host's lists, and what they mean for this machine
	void Read( SuperuserHost host, Guid local )
	{
		_local = local;
		_vanishedText = host.Vanished ?? "";
		_seersText = host.VanishSeers ?? "";
		_vanished = SuperuserVanishList.Read( _vanishedText );
		var seers = SuperuserVanishList.Read( _seersText );
		var id = SuperuserHostState.PlayerId( Connection.Local );
		_hasPlayer = id is not null;
		IsLocalVanished = id is not null && _vanished.Contains( id );
		CanSee = SuperuserHost.IsHostMachine() || (id is not null && seers.Contains( id ));
		Map();
	}

	// Which online connections the vanished Steam IDs belong to
	void Map()
	{
		_connectionCount = Connection.All.Count;
		_mappedAt = RealTime.Now;
		_connections = new HashSet<Guid>();
		if ( _vanished.Count == 0 ) return;
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > SuperuserVanishList.MaximumIds ) break;
			if ( _vanished.Contains( SuperuserHostState.PlayerId( connection ) ?? "" ) ) _connections.Add( connection.Id );
		}
	}

	// Bodies hidden here whose vanish ended (or that this player may see now) come back; destroyed ones are forgotten
	void RevealEnded( SuperuserGameAdapter adapter )
	{
		for ( var i = _hidden.Count - 1; i >= 0; i-- )
		{
			var body = _hidden[i];
			if ( body is null || !body.IsValid() || body.IsDestroyed )
			{
				_hidden.RemoveAt( i );
				continue;
			}

			if ( !CanSee && _connections.Contains( body.Network.OwnerId ) ) continue;
			_hidden.RemoveAt( i );
			if ( adapter is null ) body.Enabled = true;
			else adapter.Reveal( body );
		}
	}

	// Every vanished player's active body is hidden here (a new one, a respawn, or one the network enabled again)
	void ConcealVanished( SuperuserGameAdapter adapter )
	{
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > SuperuserVanishList.MaximumIds ) break;
			if ( connection == Connection.Local || !_connections.Contains( connection.Id ) ) continue;
			var body = adapter.Body( connection );
			if ( body is null || !body.IsValid() || !body.Enabled ) continue;
			adapter.Conceal( body );
			if ( !_hidden.Contains( body ) ) _hidden.Add( body );
		}
	}

	// The game's player lists, each frame while anyone is vanished and once after
	void Lists( SuperuserGameAdapter adapter )
	{
		if ( adapter is null ) return;
		if ( _vanished.Count == 0 && !_listed ) return;
		adapter.ShowVanished( _connections, CanSee );
		_listed = _vanished.Count > 0;
	}

	// The marks: the vanished player's own reminder, and staff's markers over vanished players
	void Marks( SuperuserHost host )
	{
		// Only a machine with a player of its own has a screen to mark (not a dedicated server)
		var wanted = _vanished.Count > 0 && (IsLocalVanished || CanSee) && !host.Scene.IsEditor && _hasPlayer;
		if ( wanted && (_hud is null || !_hud.IsValid()) ) _hud = SuperuserVanishHud.Create( host.Scene );
		if ( wanted || _hud is null ) return;
		if ( _hud.IsValid() ) _hud.GameObject.Destroy();
		_hud = null;
	}

	/// <summary>Superuser's object is going away: every hidden body is shown again and the marks go.</summary>
	public void Clear( SuperuserHost host )
	{
		_vanished = new HashSet<string>();
		_connections = new HashSet<Guid>();
		_vanishedText = "";
		_seersText = "";
		IsLocalVanished = false;
		CanSee = true;
		var adapter = host.Adapter;
		try
		{
			RevealEnded( adapter );
			Lists( adapter );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: the game's adapter failed showing vanished players again: " + e.Message );
		}

		_hidden.Clear();
		if ( _hud is not null && _hud.IsValid() ) _hud.GameObject.Destroy();
		_hud = null;
	}
}

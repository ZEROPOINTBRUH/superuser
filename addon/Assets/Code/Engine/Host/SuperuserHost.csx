/// <summary>
/// Superuser on the network: one object the host spawns and owns. Players ask the host to run commands
/// (<see cref="Ask"/>, a JSON request) and get private answers back; the host holds every bit of state in
/// <see cref="SuperuserHostState"/> (only on the host), shares what every machine needs as synced strings, and
/// forwards damage and departures to the modules (the game's adapter forwards the game's own events). A component, not
/// a system: it survives scripts republishing mid-play. Spawned unowned, so it stays when the host of a player-hosted
/// game leaves and another player takes over (host migration): the host keeps a <see cref="SuperuserHandoff"/> for that,
/// and the new host's Superuser runs on what it carried (<see cref="OnBecameHost"/>).
/// </summary>
public sealed class SuperuserHost : Component, Component.IDamageable.IEvents, Component.INetworkListener, IChatEvent
{
	/// <summary>Online players' ranks: {"players":[{"steamId","rank","immunity"}]}.</summary>
	[Sync( SyncFlags.FromHost )] public string Ranks { get; set; } = "";

	/// <summary>Online players who are gagged now, comma separated Steam IDs: every machine stops playing their voice.</summary>
	[Sync( SyncFlags.FromHost )] public string Gagged { get; set; } = "";

	/// <summary>Grabs the game's adapter says the modules refuse, for every machine (in Sandbox "grabber>target" Steam ID pairs).</summary>
	[Sync( SyncFlags.FromHost )] public string NoGrab { get; set; } = "";

	/// <summary>Vanished staff, comma separated Steam IDs: every machine without admin.vanish hides their bodies.</summary>
	[Sync( SyncFlags.FromHost )] public string Vanished { get; set; } = "";

	/// <summary>Online players who may see vanished staff (they hold admin.vanish), comma separated Steam IDs; "" while nobody is vanished.</summary>
	[Sync( SyncFlags.FromHost )] public string VanishSeers { get; set; } = "";

	SuperuserHostState _state;
	bool _storageFailed;
	SuperuserClientState _client = new SuperuserClientState();
	SuperuserScreenshotClient _shots;
	SuperuserVanishView _vanish;
	SuperuserHandoff _handoff;
	bool _tookOver;

	/// <summary>The host's state; null on other machines.</summary>
	public SuperuserHostState State => _state;

	/// <summary>What this machine heard from the host (every machine).</summary>
	public SuperuserClientState Client => _client;

	/// <summary>Screenshots on this machine: answering the host as a player, what staff asked and received (every machine).</summary>
	public SuperuserScreenshotClient Shots => _shots ??= new SuperuserScreenshotClient();

	/// <summary>Vanish on this machine: the vanished bodies it hides, or marks for staff (every machine).</summary>
	public SuperuserVanishView Vanish => _vanish ??= new SuperuserVanishView();

	/// <summary>The game's adapter on this object, or null when the game has none.</summary>
	public SuperuserGameAdapter Adapter => GameObject.Components.Get<SuperuserGameAdapter>();

	/// <summary>Whether this machine is the host (or playing alone).</summary>
	public static bool IsHostMachine() => !Networking.IsActive || Networking.IsHost;

	/// <summary>Arranging the scene in the editor. Play, including play started from the editor, is not editing.</summary>
	public static bool IsEditing( Scene scene ) => scene is null || (scene.IsEditor && !Game.IsPlaying);

	protected override void OnUpdate()
	{
		if ( IsHostMachine() )
		{
			if ( _state is null && !_storageFailed ) Begin();
			if ( _state is null ) return;
			if ( Networking.IsActive && !GameObject.Network.Active ) GameObject.NetworkSpawn( true, null );
			_state.Update( this );
			if ( Networking.IsActive && _state.Handoff.IsCarrying ) _handoff = SuperuserHandoff.Keep( Scene, _handoff, _state );
		}

		_client.Update( this );
		Shots.Update( this );
		Vanish.Update( this );
	}

	// The host's state: from this machine's disk, or, on a host that took over, from what the previous host handed over
	// (only that: never this machine's own data, which stays as it was)
	void Begin()
	{
		if ( !_tookOver )
		{
			SuperuserStore store;
			try
			{
				store = SuperuserStorage.Open();
			}
			catch ( Exception e )
			{
				// Never start fresh on disk when a configured database is missing.
				_storageFailed = true;
				Log.Error( "Superuser stopped: storage could not open. " + e.Message );
				return;
			}
			_state = new SuperuserHostState( store );
			return;
		}

		var carriers = SuperuserHandoff.Received( Scene, _handoff );
		var received = carriers.Count == 1 ? carriers[0] : null;
		var carried = new SuperuserSessionStore();
		var hosts = new List<string>();
		var problem = carriers.Count == 0 ? "nothing arrived from it"
			: carriers.Count > 1 ? $"more than one handoff arrived ({carriers.Count})"
			: SuperuserHandoffFiles.Receive( received.Schema, received.Complete, received.Hosts, received.LeftOut, received.Files, carried, hosts );
		if ( problem is not null )
		{
			carried = new SuperuserSessionStore();
			hosts.Clear();
		}

		var leftOut = problem is null && received is not null ? received.LeftOut : 0;
		foreach ( var carrier in carriers )
			if ( carrier.GameObject is not null && !carrier.GameObject.IsDestroyed ) carrier.GameObject.Destroy();
		_state = new SuperuserHostState( carried, hosts, leftOut, problem );
	}

	/// <summary>Continues a host that took over after a save load replaced Superuser's object in the scene.</summary>
	public void ResumeMigrated( SuperuserHostState previous )
	{
		_tookOver = true;
		if ( previous is not null && Scene is not null ) SuperuserHandoff.Keep( Scene, null, previous );
		Begin();
	}

	/// <summary>
	/// The host left and this machine is the new host; the scene, this object with it, came from the previous host's
	/// snapshot. Superuser starts over on what that host handed over (a state already begun here, on this machine's
	/// own data while the snapshot loaded, is stopped first).
	/// </summary>
	public bool AcceptConnection( Connection channel, ref string reason )
	{
		if ( _state is null || !_state.IsReady || channel is null ) return true;
		var banned = _state.Refusal( Adapter, channel );
		if ( banned is not null )
		{
			reason = banned;
			return false;
		}

		var cap = Networking.MaxPlayers;
		if ( cap <= 0 || Connection.All.Count < cap ) return true;
		var id = channel.SteamId.ToString();
		if ( _state.Has( id, "playercommands.map" ) ) return true;
		reason = "The server is full.";
		return false;
	}

	public void OnBecameHost( Connection previousHost )
	{
		_tookOver = true;
		var started = _state;
		_state = null;
		if ( started is not null ) started.Retire();
		Begin();
	}

	/// <summary>Another player took over as host: this machine reports its client token to them as it did to the last one.</summary>
	public void OnHostChanged( Connection previousHost, Connection newHost )
	{
		_client.HostChanged();
	}

	// The object is going away (scene change, shutdown): save what is still unsaved
	protected override void OnDestroy()
	{
		if ( _state is not null ) _state.Flush();
		if ( _shots is not null ) _shots.Stop();
		if ( _vanish is not null ) _vanish.Clear( this );
	}

	/// <summary>A player's command request (see <see cref="SuperuserRequest"/>); validated, rate limited and answered privately.</summary>
	[Rpc.Host]
	public void Ask( string json )
	{
		if ( _state is null ) return;
		_state.Ask( this, Rpc.Caller, json );
	}

	/// <summary>The host's answer to one of this player's requests (only they receive it, reliably).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Answer( string json )
	{
		if ( !FromHost() ) return;
		_client.Answered( json );
	}

	/// <summary>The commands this player may run, numbered (only they receive it, reliably); confirmed back to the host.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Catalog( int number, string json )
	{
		if ( !FromHost() ) return;
		_client.Cataloged( json );
		CatalogReceived( number );
	}

	/// <summary>A player's machine confirms catalog <c>number</c> arrived; the host stops sending it again.</summary>
	[Rpc.Host]
	public void CatalogReceived( int number )
	{
		if ( _state is null ) return;
		_state.CatalogReceived( Rpc.Caller ?? Connection.Local, number );
	}

	/// <summary>
	/// A player's machine reports its client token (a random id it keeps in its data folder) for ban-evasion matching;
	/// the host takes the first valid one per connection.
	/// </summary>
	[Rpc.Host]
	public void Identify( string token )
	{
		if ( _state is null || token is null || token.Length != SuperuserNetworkHash.HexLength ) return;
		_state.Evasion.Token( _state, Rpc.Caller, token );
	}

	/// <summary>A line for this player's chat box (only they receive it, reliably).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Notice( string text )
	{
		if ( !FromHost() ) return;
		_client.Noticed( text );
	}

	/// <summary>A menu request (<see cref="SuperuserMenuRequest"/>): answered only to staff, and only to the asker.</summary>
	[Rpc.Host]
	public void MenuAsk( string json )
	{
		if ( _state is null || !_state.IsReady || Rpc.Caller is null ) return;
		_state.Menu.Ask( _state, this, Rpc.Caller, json );
	}

	/// <summary>Menu data for this staff member (only they receive it): pushed parts or a page they asked for.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Menu( string json )
	{
		if ( !FromHost() ) return;
		_client.Menu( json );
	}

	/// <summary>The host: menu data for one staff member (the host's own player gets it directly).</summary>
	public void SendMenu( Connection to, string json )
	{
		if ( to is null ) return;
		if ( Connection.Local is not null && to.Id.ToString() == Connection.Local.Id.ToString() )
		{
			_client.Menu( json );
			return;
		}

		using ( Rpc.FilterInclude( to ) ) Menu( json );
	}

	/// <summary>The host: answers one player.</summary>
	public void SendAnswer( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Answer( json );
	}

	/// <summary>The host: sends one player their command catalog, numbered so they can confirm it.</summary>
	public void SendCatalog( Connection to, int number, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Catalog( number, json );
	}

	/// <summary>The host: a chat line for one player.</summary>
	public void SendNotice( Connection to, string text )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Notice( text );
	}

	/// <summary>Warnings for this player (JSON array of <see cref="SuperuserWarningNotice"/>; only they receive it): chat lines and the centre notice.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Warned( string json )
	{
		if ( !FromHost() ) return;
		_client.Warned( this, json );
	}

	/// <summary>A player's machine showed these warnings (comma-separated record ids); the host stops keeping them for the next join.</summary>
	[Rpc.Host]
	public void WarningsSeen( string ids )
	{
		if ( _state is null || !_state.IsReady ) return;
		_state.Warnings.Seen( _state, this, Rpc.Caller ?? Connection.Local, ids );
	}

	/// <summary>The host: warnings for one player.</summary>
	public void SendWarnings( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Warned( json );
	}

	/// <summary>The host asks this player's machine for a screenshot (only they receive it); it answers with <see cref="ScreenshotPart"/>.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void ScreenshotCapture( string nonce )
	{
		if ( !FromHost() ) return;
		Shots.Capture( this, nonce );
	}

	/// <summary>
	/// A player's machine sends part <c>index</c> of <c>count</c> of the screenshot the host asked for with
	/// <c>nonce</c> (base64 text; the first part carries its details as JSON), or a count of 0 and why it couldn't.
	/// </summary>
	[Rpc.Host]
	public void ScreenshotPart( string nonce, int index, int count, string text, string details )
	{
		if ( _state is null || !_state.IsReady ) return;
		_state.Screenshots.Part( _state, this, Rpc.Caller ?? Connection.Local, nonce, index, count, text, details );
	}

	/// <summary>A staff machine asks to take, list, fetch or delete screenshots (JSON, see <see cref="SuperuserScreenshots.Ask"/>).</summary>
	[Rpc.Host]
	public void ScreenshotAsk( string json )
	{
		if ( _state is null || !_state.IsReady ) return;
		_state.Screenshots.Ask( _state, this, Rpc.Caller ?? Connection.Local, json );
	}

	/// <summary>Screenshot news for this staff member (only they receive it): a record, a list, a request waiting, a refusal.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void ScreenshotNews( string json )
	{
		if ( !FromHost() ) return;
		Shots.Heard( json );
	}

	/// <summary>Part of a screenshot's image for this staff member (only they receive it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void ScreenshotPiece( string id, int index, int count, string text )
	{
		if ( !FromHost() ) return;
		Shots.Piece( id, index, count, text );
	}

	/// <summary>The host: asks one player's machine for a screenshot.</summary>
	public void SendScreenshotCapture( Connection to, string nonce )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) ScreenshotCapture( nonce );
	}

	/// <summary>The host: screenshot news for one staff member.</summary>
	public void SendScreenshotNews( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) ScreenshotNews( json );
	}

	/// <summary>The host: part of an image for one staff member.</summary>
	public void SendScreenshotPiece( Connection to, string id, int index, int count, string text )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) ScreenshotPiece( id, index, count, text );
	}

	static bool FromHost() => Rpc.Caller is null || Rpc.Caller.IsHost;

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		if ( _state is null ) return;
		if ( _state.Vanish.Shields( Adapter, e.Victim, e.Instigator ) )
		{
			e.Cancelled = true;
			return;
		}

		_state.Modules.Damaging( _state, e );
	}

	// The engine tells the host here while the leaving connection still has its Steam ID
	public void OnDisconnected( Connection channel )
	{
		if ( _state is not null ) _state.Disconnected( this, channel );
	}

	/// <summary>
	/// Public chat stays the game's box. A gagged player's line is dropped here, and every other line is kept for Logs.
	/// </summary>
	public void OnChatMessage( ChatMessageEvent e )
	{
		if ( !IsHostMachine() || e is null || e.Suppress || _state is null ) return;
		var sender = e.Sender;
		var who = sender is null ? "Server" : (sender.DisplayName ?? "Player");
		var text = e.Message ?? "";
		if ( sender is not null && OpensMenu( text ) && _state.IsStaff( sender.SteamId.ToString() ) )
		{
			e.Suppress = true;
			if ( Connection.Local is not null && Connection.Local.Id == sender.Id ) SuperuserMenu.OpenIn( Scene );
			else using ( Rpc.FilterInclude( sender ) ) ShowMenu();
			return;
		}
		if ( sender is not null && _state.Data.Ledger.Active( sender.SteamId.ToString(), SuperuserModerationKind.VoiceGag, SuperuserHostState.Now() ) is not null )
		{
			e.Suppress = true;
			SuperuserActivityLog.Write( "chat", who + " (gagged, hidden): " + text );
			_state.Notify( this, sender, "You are gagged. That message was not sent." );
			return;
		}

		SuperuserActivityLog.Write( "chat", who + ": " + text );
	}

	/// <summary>Staff typed !menu or /menu in chat. Opens the admin menu on their machine and keeps the line out of chat.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void ShowMenu()
	{
		if ( !FromHost() ) return;
		SuperuserMenu.OpenIn( Scene );
	}

	static bool OpensMenu( string text )
	{
		var line = (text ?? "").Trim();
		if ( line.Length < 2 || (line[0] != '!' && line[0] != '/') ) return false;
		line = line.Substring( 1 ).TrimStart();
		var space = line.IndexOf( ' ' );
		var word = space < 0 ? line : line.Substring( 0, space );
		return word.ToLowerInvariant() == "menu";
	}

	/// <summary>The Superuser object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserHost Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var host in scene.GetAllComponents<SuperuserHost>() )
			if ( !host.GameObject.IsDestroyed ) return host;
		return null;
	}
}

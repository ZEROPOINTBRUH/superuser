/// <summary>
/// The host's seen players. The original A/B file is saved every minute and on shutdown until conversion.
/// Sharded storage owns its checkpoints; joins and departures follow the current host mode immediately.
/// </summary>
public sealed class SuperuserMenuSeen
{
	const float SaveSeconds = 60f;
	const float PruneSeconds = 300f;
	const int MaximumRejects = 8;

	SuperuserDocumentFile _file = SuperuserDocumentFile.OfKind( SuperuserSeenFormat.Kind, SuperuserSeenFormat.Schema );
	SuperuserHostState _state;
	bool _loaded;
	int _savedVersion;
	float _savedAt;
	float _prunedAt = -1000f;
	string _saveError = "";
	List<Connection> _waiting = new List<Connection>();
	List<string> _waitingIds = new List<string>();
	public SuperuserSeenBook Book { get; private set; } = new SuperuserSeenBook();
	public bool CanConvert => _loaded && _file.CanWrite && _saveError == "";

	public void Update( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu )
	{
		if ( !state.IsReady ) return;
		if ( !_loaded )
		{
			Load( state, host, menu );
			return;
		}

		var clock = RealTime.Now;
		var now = SuperuserHostState.Now();
		if ( clock - _prunedAt >= PruneSeconds )
		{
			_prunedAt = clock;
			Prune( state, menu, now );
		}

		if ( state.PlayerStorage is not null )
		{
			var warning = state.PlayerStorage.TakeWarning();
			if ( warning is not null ) state.NotifyStaff( host, warning );
			return;
		}
		if ( clock - _savedAt < SaveSeconds ) return;
		_savedAt = clock;
		foreach ( var connection in state.Players() )
		{
			var player = Book.Player( SuperuserHostState.PlayerId( connection ) );
			if ( player is not null ) player.Touch( now );
		}

		// Someone playing moves last seen and playtime: saved each minute, so a crash loses at most that
		if ( Book.Version != _savedVersion || state.Players().Count > 0 ) Save( state, host, now );
	}

	public void Join( Connection connection, string steamId )
	{
		if ( !_loaded )
		{
			// Players already here while the file loads are counted once it has
			_waiting.Add( connection );
			_waitingIds.Add( steamId );
			return;
		}

		Arrive( connection, steamId, SuperuserHostState.Now() );
	}

	void Arrive( Connection connection, string steamId, long now )
	{
		var storage = _state.PlayerStorage;
		if ( storage is null ) Book.Join( steamId, connection.DisplayName, Address( connection ), now );
		else
		{
			storage.RetentionDays = RetentionDays( _state );
			Report( storage.Join( steamId, connection.DisplayName, Address( connection ), now ) );
			Report( storage.TakeWarning() );
		}
	}

	public void Leave( string steamId )
	{
		var index = _waitingIds.IndexOf( steamId );
		if ( index >= 0 )
		{
			_waiting.RemoveAt( index );
			_waitingIds.RemoveAt( index );
		}

		if ( !_loaded ) return;
		var storage = _state.PlayerStorage;
		if ( storage is null ) Book.Leave( steamId, SuperuserHostState.Now() );
		else Report( storage.Leave( steamId, SuperuserHostState.Now() ) );
	}

	void Report( string problem )
	{
		if ( problem is null ) return;
		var message = "Player storage: " + problem;
		Log.Warning( "Superuser: " + message );
		_state.Menu.Warned( message );
	}

	public void Flush( SuperuserHostState state )
	{
		if ( state.PlayerStorage is null && _loaded && Book.Version != _savedVersion ) Save( state, null, SuperuserHostState.Now() );
	}

	void Load( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu )
	{
		_state = state;
		_loaded = true;
		var now = SuperuserHostState.Now();
		if ( state.PlayerStorage is null ) LoadLegacy( state, host, now );
		else Book = state.PlayerStorage.Book;

		for ( var i = 0; i < _waiting.Count; i++ ) Arrive( _waiting[i], _waitingIds[i], now );
		_waiting.Clear();
		_waitingIds.Clear();
		_savedVersion = Book.Version;
		menu.Bump( "seen" );
		Prune( state, menu, now );
		_savedAt = RealTime.Now;
		_prunedAt = RealTime.Now;
	}

	void LoadLegacy( SuperuserHostState state, SuperuserHost host, long now )
	{
		_file.Open( state.Store, now );
		for ( var i = 0; i < MaximumRejects && _file.Document is not null; i++ )
		{
			try
			{
				Book = SuperuserSeenFormat.Read( _file.Document.Data );
				break;
			}
			catch ( Exception e )
			{
				Book = new SuperuserSeenBook();
				if ( !_file.Reject( state.Store, e.Message, now ) ) break;
			}
		}

		foreach ( var warning in _file.TakeWarnings() ) state.NotifyStaff( host, warning );
		if ( !_file.CanWrite ) state.NotifyStaff( host, $"Superuser is running without the saved {_file.Name} and won't save it: {_file.Error}" );
	}

	void Prune( SuperuserHostState state, SuperuserMenuHost menu, long now )
	{
		var storage = state.PlayerStorage;
		var days = RetentionDays( state );
		var removed = storage is null ? Book.PruneAddresses( now, days ) : storage.PruneAddresses( now, days );
		if ( removed == 0 ) return;
		menu.Bump( "addresses" );
		menu.Bump( "profile" );
	}

	void Save( SuperuserHostState state, SuperuserHost host, long now )
	{
		if ( !_file.CanWrite ) return;
		var failed = _file.Save( state.Store, SuperuserSeenFormat.Write( Book, now ) );
		if ( failed is null )
		{
			_savedVersion = Book.Version;
			_saveError = "";
			return;
		}

		if ( failed == _saveError ) return;
		_saveError = failed;
		var message = "The seen players couldn't be saved: " + failed;
		if ( host is not null ) state.NotifyStaff( host, message );
		else
		{
			Log.Warning( "Superuser: " + message );
			state.Menu.Warned( message );
		}
	}

	static int RetentionDays( SuperuserHostState state )
	{
		var days = (int)state.Settings.Registry.Number( SuperuserCoreSettings.EvasionRetention );
		return days > 0 ? days : SuperuserSeenBook.DefaultAddressRetentionDays;
	}
	// The address a dedicated server sees, without its port ("" for the listen server's own host, or when the engine gives none)
	static string Address( Connection connection )
	{
		var address = connection.Address ?? "";
		if ( address == "local" ) return "";
		if ( address.StartsWith( "[" ) && address.IndexOf( "]" ) > 0 ) return address.Substring( 1, address.IndexOf( "]" ) - 1 );
		var colon = address.LastIndexOf( ':' );
		return colon > 0 && address.IndexOf( ':' ) == colon ? address.Substring( 0, colon ) : address;
	}
}

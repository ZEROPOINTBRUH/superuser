/// <summary>
/// The host's active players and bounded offline lookup. Only boot, conversion, joins and flushes access the store.
/// The book is shared with the menu; dropping an active key never removes its offline profile.
/// </summary>
public sealed class SuperuserStorageService
{
	SuperuserPlayerFiles _files;
	Dictionary<string, SuperuserSeenPlayer> _active = new Dictionary<string, SuperuserSeenPlayer>();
	Dictionary<string, string> _rows = new Dictionary<string, string>();
	HashSet<string> _dirty = new HashSet<string>();
	HashSet<string> _pruned = new HashSet<string>();
	HashSet<string> _forgotten = new HashSet<string>();
	List<string> _pending = new List<string>();
	bool _indexDirty;
	bool _ready;
	public int RetentionDays { get; set; } = SuperuserSeenBook.DefaultAddressRetentionDays;

	public SuperuserSeenBook Book { get; private set; } = new SuperuserSeenBook();

	public SuperuserStorageService( SuperuserStore disk, string root )
	{
		_files = new SuperuserPlayerFiles( disk, root );
	}

	/// <summary>Reads the offline index once at startup. Null on success, else the file problem.</summary>
	public string Load()
	{
		if ( _ready ) return null;
		try
		{
			_rows.Clear();
			Book = _files.ReadIndex( _rows );
			_ready = true;
			return null;
		}
		catch ( Exception e )
		{
			return "Couldn't load index_players.json: " + e.Message;
		}
	}

	/// <summary>Writes and verifies every profile before publishing the index. The caller switches only on success.</summary>
	public string Convert( SuperuserSeenBook book, long now )
	{
		if ( _ready ) return "Player storage is already open.";
		try
		{
			_files.CheckIndex();
			_rows.Clear();
			_active.Clear();
			foreach ( var player in book.All() )
			{
				var id = player.SteamId;
				_files.ReadPlayer( id, null );
				if ( player.Since > 0 )
				{
					player.Touch( now );
					_active[id] = player;
				}
				_rows[id] = _files.WritePlayer( player, now );
			}
			_files.WriteIndex( _rows );
			Book = book;
			_ready = true;
			return null;
		}
		catch ( Exception e )
		{
			return "Couldn't convert players: " + e.Message;
		}
	}

	/// <summary>RAM only. Null if this player isn't known.</summary>
	public SuperuserSeenPlayer Get( string id ) => Book.Player( id );

	/// <summary>Replaces a RAM record and schedules its shard and index row for the next flush.</summary>
	public void Set( SuperuserSeenPlayer player )
	{
		var id = player.SteamId;
		var displaced = Book.Put( player );
		if ( displaced is not null )
		{
			_dirty.Remove( displaced );
			_pruned.Remove( displaced );
			_active.Remove( displaced );
			_rows.Remove( displaced );
			_forgotten.Add( displaced );
			_indexDirty = true;
		}
		_forgotten.Remove( id );
		if ( _active.ContainsKey( id ) ) _active[id] = player;
		MarkDirty( id );
	}

	/// <summary>Queues a known player changed in place. No disk access.</summary>
	public void MarkDirty( string id )
	{
		if ( Get( id ) is null ) return;
		_pruned.Remove( id );
		_dirty.Add( id );
	}

	/// <summary>Loads one shard. A failed last save takes precedence over a stale or partial copy on disk.</summary>
	public string Join( string id, string name, string address, long now )
	{
		if ( !SuperuserSteamId.IsValid( id ) ) return "Not a Steam ID.";
		var player = Get( id );
		if ( !_active.ContainsKey( id ) )
		{
			try
			{
				var shard = _files.ReadPlayer( id, player );
				if ( !_dirty.Contains( id ) ) player = shard;
			}
			catch ( Exception e )
			{
				return e.Message;
			}
		}
		if ( player is null ) player = new SuperuserSeenPlayer( id, name, now, now, 0, 0 );
		player.PruneAddresses( now, RetentionDays );
		player.Join( name, address, now );
		Set( player );
		_active[id] = player;
		return null;
	}

	/// <summary>Ends and saves this session now. Failed writes remain in RAM for the next flush.</summary>
	public string Leave( string id, long now )
	{
		if ( !_active.ContainsKey( id ) ) return null;
		Book.Leave( id, now );
		MarkDirty( id );
		return FlushKey( id, now );
	}

	/// <summary>Expires addresses in the offline lookup immediately and schedules just the affected shards.</summary>
	public int PruneAddresses( long now, int days )
	{
		RetentionDays = days;
		return Book.PruneTracked( now, days, _pruned );
	}

	/// <summary>Checkpoints active sessions and retries any unsaved departures, retention changes and index writes.</summary>
	public string FlushDirty( long now )
	{
		if ( !_ready ) return "Player storage isn't open.";
		foreach ( var player in _active.Values )
		{
			if ( player.Since <= 0 ) continue;
			player.Touch( now );
			_dirty.Add( player.SteamId );
		}
		if ( _dirty.Count == 0 && _pruned.Count == 0 && _forgotten.Count == 0 ) return SaveIndex();
		_pending.Clear();
		_pending.AddRange( _dirty );
		foreach ( var id in _pruned )
			if ( !_dirty.Contains( id ) ) _pending.Add( id );
		_pending.AddRange( _forgotten );
		string problem = null;
		foreach ( var id in _pending )
		{
			var failed = SavePlayer( id, now );
			if ( problem is null ) problem = failed;
		}
		_pending.Clear();
		var indexError = SaveIndex();
		return problem ?? indexError;
	}

	/// <summary>Flushes one changed player and the index. Null on success, else the first write problem.</summary>
	public string FlushKey( string id, long now )
	{
		if ( !_ready ) return "Player storage isn't open.";
		if ( !_dirty.Contains( id ) && !_pruned.Contains( id ) && !_forgotten.Contains( id ) ) return SaveIndex();
		return SavePlayer( id, now ) ?? SaveIndex();
	}

	string SavePlayer( string id, long now )
	{
		try
		{
			if ( _forgotten.Contains( id ) )
			{
				_files.Forget( id );
				_forgotten.Remove( id );
				return null;
			}
			var player = Get( id );
			if ( !_active.ContainsKey( id ) )
			{
				// Offline edits have not yet checked the shard version. For retention alone, preserve a
				// more recent session if the previous host saved the shard but not the index.
				var shard = _files.ReadPlayer( id, player );
				if ( !_dirty.Contains( id ) && shard is not null )
				{
					player = shard;
					player.PruneAddresses( now, RetentionDays );
					Book.Put( player );
				}
				_active[id] = player;
			}
			_rows[id] = _files.WritePlayer( player, now );
			_indexDirty = true;
			_dirty.Remove( id );
			_pruned.Remove( id );
			Evict( id );
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	string SaveIndex()
	{
		if ( !_indexDirty ) return null;
		try
		{
			_files.WriteIndex( _rows );
			_indexDirty = false;
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Releases a clean, disconnected cache entry. Its profile stays searchable in the book.</summary>
	public void Evict( string id )
	{
		if ( _active.ContainsKey( id ) && _active[id].Since == 0 && !_dirty.Contains( id ) && !_pruned.Contains( id ) ) _active.Remove( id );
	}

	/// <summary>Consumes the latest recovery notice for the host.</summary>
	public string TakeWarning()
	{
		var warning = _files.Warning;
		if ( warning is not null ) _files.Warning = null;
		return warning;
	}
}

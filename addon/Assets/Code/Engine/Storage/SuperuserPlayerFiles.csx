/// <summary>Versioned player files. A shard may be reset only after its damaged text has been preserved.</summary>
public sealed class SuperuserPlayerFiles
{
	const int Schema = 1;
	SuperuserStore _disk;
	string _folder;
	string _index;
	string _saved;
	// Field order of the compact v1 offline index. Profiles and searches need every one of these without I/O.
	string[] _fields = "id,name,names,first,last,sessions,playtime,addresses,addressTimes".Split( ',' );

	public SuperuserPlayerFiles( SuperuserStore disk, string root )
	{
		_disk = disk;
		_folder = root + "/players/";
		_index = root + "/index_players.json";
	}

	string PathFor( string id )
	{
		if ( !SuperuserSteamId.IsValid( id ) ) throw new Exception( "Not a Steam ID." );
		return _folder + id.Substring( 0, Math.Min( id.Length, 2 ) ) + "/" + id + ".json";
	}

	/// <summary>Loads only the index. Refuses an unreadable index instead of saving an empty one over it.</summary>
	public SuperuserSeenBook ReadIndex( Dictionary<string, string> rows )
	{
		var text = _disk.Read( _index );
		if ( text is not null )
		{
			try { return DecodeIndex( text, rows ); }
			catch ( Exception e )
			{
				if ( e.Message.Contains( "unsupported version" ) ) throw new Exception( e.Message );
				KeepDamaged( _index, text, e.Message );
				rows.Clear();
			}
		}
		var backup = _disk.Read( _index + ".bak" );
		if ( backup is null )
		{
			if ( text is not null ) throw new Exception( "The offline index is damaged and no backup is available." );
			return new SuperuserSeenBook();
		}
		var restored = DecodeIndex( backup, rows );
		WriteChecked( _index, backup );
		return restored;
	}

	SuperuserSeenBook DecodeIndex( string text, Dictionary<string, string> rows )
	{
		var book = new SuperuserSeenBook();
		var root = SuperuserJson.Parse( text );
		CheckVersion( SuperuserJson.Long( root, "v", _index ), _index );
		SuperuserJson.Fields( root, "v,players", _index );
		var players = SuperuserJson.Array( root, "players", SuperuserSeenBook.MaximumPlayers, _index );
		for ( var i = 0; i < players.Count; i++ )
		{
			if ( players[i] is not JsonArray row || row.Count != _fields.Length ) throw new Exception( $"Invalid player row {i + 1} in {_index}." );
			var encoded = row.ToJsonString();
			var json = new JsonObject();
			for ( var j = _fields.Length - 1; j >= 0; j-- )
			{
				var value = row[j];
				row.RemoveAt( j );
				json[_fields[j]] = value;
			}
			var player = SuperuserSeenFormat.ReadPlayer( json, $"{_index}: player {i + 1}" );
			book.Add( player );
			rows[player.SteamId] = encoded;
		}
		_saved = text;
		return book;
	}

	/// <summary>Verifies an existing destination before conversion can replace it.</summary>
	public void CheckIndex()
	{
		var text = _disk.Read( _index );
		if ( text is null ) return;
		long version;
		try
		{
			version = SuperuserJson.Long( SuperuserJson.Parse( text ), "v", _index );
		}
		catch ( Exception e )
		{
			// A previous conversion may have stopped partway through the final index write.
			KeepDamaged( _index, text, e.Message );
			return;
		}
		CheckVersion( version, _index );
	}

	static void CheckVersion( long version, string path )
	{
		if ( version != Schema ) throw new Exception( $"{path} uses unsupported version {version}. It wasn't changed." );
	}

	/// <summary>A missing shard falls back to the index. A damaged one starts fresh, an unknown version is refused.</summary>
	public SuperuserSeenPlayer ReadPlayer( string id, SuperuserSeenPlayer fallback )
	{
		var path = PathFor( id );
		var text = _disk.Read( path );
		if ( text is null ) return fallback;
		long version = Schema;
		try
		{
			var json = SuperuserJson.Parse( text );
			version = SuperuserJson.Long( json, "v", path );
			CheckVersion( version, path );
			json.Remove( "v" );
			var player = SuperuserSeenFormat.ReadPlayer( json, path );
			if ( player.SteamId != id ) throw new Exception( "The Steam ID doesn't match the file name." );
			return player;
		}
		catch ( Exception e )
		{
			CheckVersion( version, path );
			KeepDamaged( path, text, e.Message );
			return null;
		}
	}

	void KeepDamaged( string path, string text, string reason )
	{
		if ( text == "" && _disk.Size( path ) > 0 ) throw new Exception( $"Couldn't read {path}." );
		var backup = path + ".corrupt";
		var previous = _disk.Read( backup );
		if ( previous is not null && previous != text ) backup = path + "." + Guid.NewGuid().ToString() + ".corrupt";
		if ( previous != text ) WriteChecked( backup, text );
		Warning = $"{path} was damaged: {reason} A copy was kept at {backup}.";
	}

	/// <summary>Last recovery, for the host's staff notice.</summary>
	public string Warning { get; set; }

	/// <summary>Writes one shard and returns its compact index row only on verified success.</summary>
	public string WritePlayer( SuperuserSeenPlayer player, long now )
	{
		var json = SuperuserSeenFormat.WritePlayer( player, now );
		json["v"] = JsonValue.Create( (long)Schema );
		WriteChecked( PathFor( player.SteamId ), json.ToJsonString() );
		var row = new JsonArray();
		foreach ( var name in _fields )
		{
			var value = json[name];
			json.Remove( name );
			row.Add( value );
		}
		return row.ToJsonString();
	}

	/// <summary>Unchanged profiles reuse their already encoded rows.</summary>
	public void WriteIndex( Dictionary<string, string> rows )
	{
		var text = "{\"v\":1,\"players\":[" + string.Join( ",", rows.Values ) + "]}";
		WriteChecked( _index + ".bak", _saved ?? text );
		WriteChecked( _index, text );
		_saved = text;
	}

	/// <summary>Forgets an expired profile only if it belongs to a schema this server understands.</summary>
	public void Forget( string id )
	{
		ReadPlayer( id, null );
		var path = PathFor( id );
		if ( !_disk.Delete( path ) ) throw new Exception( $"Couldn't delete {path}." );
	}

	void WriteChecked( string path, string text )
	{
		var error = _disk.Write( path, text );
		if ( error is not null ) throw new Exception( $"{path}: {error}" );
		if ( _disk.Read( path ) != text ) throw new Exception( $"{path} didn't read back as written." );
	}
}

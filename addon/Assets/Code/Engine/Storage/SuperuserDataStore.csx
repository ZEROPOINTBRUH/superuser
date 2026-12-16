/// <summary>
/// Superuser's files in FileSystem.Data (the game's data folder on the host, shared with Sandbox and other addons, so
/// everything stays under superuser/). Engine failures become results, never exceptions.
/// </summary>
public sealed class SuperuserDataStore : SuperuserStore
{
	SuperuserRecordFile _records = new SuperuserRecordFile();
	List<string> _retire = new List<string>();

	public override string Read( string path )
	{
		if ( IsRecord( path ) && _records.Contains( path ) ) return _records.Get( path );
		return ReadText( path );
	}

	public override string Write( string path, string text )
	{
		if ( !IsRecord( path ) ) return WriteText( path, text );
		_records.Put( path, text ?? "" );
		var problem = _records.Save();
		if ( problem is not null ) return problem;
		Retire( path );
		return null;
	}

	/// <summary>
	/// Copies the previous table, leftover JSON documents, sidecars, and backup JSON into the row table,
	/// writes that table and its backup in the new format, then deletes the old files. A record already in the
	/// table is kept. The storage marker, menu layout, and append-only logs stay files.
	/// </summary>
	public string MigrateRecords()
	{
		_records.Open();
		var imported = ImportFile( SuperuserRecordFile.Backup );
		Absorb( "superuser" );
		imported += AbsorbBackups( "superuser/backups" );
		var problem = _records.Save();
		if ( problem is not null ) return problem;
		if ( _records.Legacy || imported > 0 || _retire.Count > 0 )
		{
			problem = _records.WriteSnapshot();
			if ( problem is not null ) return problem;
		}
		for ( var i = 0; i < _retire.Count; i++ ) DeleteFile( _retire[i] );
		if ( imported > 0 || _retire.Count > 0 || _records.Legacy )
			Log.Info( "Superuser: " + _records.Count + " records in superuser/store.db. Upgraded " + imported + " old records and retired " + _retire.Count + " JSON files." );
		_retire.Clear();
		return null;
	}

	int ImportFile( string path )
	{
		var text = ReadText( path );
		if ( string.IsNullOrEmpty( text ) ) return 0;
		try
		{
			return _records.ImportMissing( text );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: " + path + " was not a record table (" + e.Message + ")." );
			return 0;
		}
	}

	int AbsorbBackups( string folder )
	{
		if ( !FileSystem.Data.DirectoryExists( folder ) ) return 0;
		var added = 0;
		var files = DiskList( folder, false );
		for ( var i = 0; i < files.Count; i++ )
		{
			var name = files[i];
			if ( !name.EndsWith( ".json" ) && !name.EndsWith( ".json.bak" ) ) continue;
			var path = folder + "/" + name;
			if ( _records.Contains( path ) ) 
			{
				Remember( path );
				continue;
			}
			var text = ReadText( path );
			if ( text is null ) continue;
			_records.Put( path, text );
			Remember( path );
			added++;
		}
		var folders = DiskList( folder, true );
		for ( var i = 0; i < folders.Count; i++ ) added += AbsorbBackups( folder + "/" + folders[i] );
		return added;
	}

	string ReadText( string path )
	{
		try
		{
			return FileSystem.Data.FileExists( path ) ? FileSystem.Data.ReadAllText( path ) ?? "" : null;
		}
		catch ( Exception )
		{
			return "";
		}
	}

	string WriteText( string path, string text )
	{
		try
		{
			var slash = path.LastIndexOf( '/' );
			if ( slash > 0 ) FileSystem.Data.CreateDirectory( path.Substring( 0, slash ) );
			FileSystem.Data.WriteAllText( path, text );
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Retry only the unwritten suffix of a batch. Never truncate an earlier day's entries.</summary>
	public string Append( string path, string text, long expected )
	{
		try
		{
			var bytes = Encoding.UTF8.GetBytes( text );
			var slash = path.LastIndexOf( '/' );
			if ( slash > 0 ) FileSystem.Data.CreateDirectory( path.Substring( 0, slash ) );
			var present = FileSystem.Data.FileExists( path ) ? FileSystem.Data.FileSize( path ) : 0L;
			if ( present < expected || present > expected + bytes.Length ) return $"Unexpected size for {path}.";
			var written = (int)(present - expected);
			if ( written > 0 )
			{
				var current = FileSystem.Data.ReadAllBytes( path );
				if ( !current.Slice( (int)expected ).SequenceEqual( bytes.AsSpan( 0, written ) ) ) return $"Unrecognized partial write in {path}.";
			}
			if ( written < bytes.Length )
			{
				var stream = FileSystem.Data.OpenWrite( path, FileMode.Append );
				try { stream.Write( bytes, written, bytes.Length - written ); }
				finally { stream.Dispose(); }
			}
			return FileSystem.Data.FileSize( path ) == expected + bytes.Length ? null : $"Append failed for {path}.";
		}
		catch ( Exception e ) { return path + ": " + e.Message; }
	}

	public override long Size( string path )
	{
		if ( IsRecord( path ) && _records.Contains( path ) )
		{
			var text = _records.Get( path );
			return text is null ? 0 : text.Length;
		}
		try
		{
			return FileSystem.Data.FileExists( path ) ? FileSystem.Data.FileSize( path ) : 0;
		}
		catch ( Exception )
		{
			return 0;
		}
	}

	public override bool Delete( string path )
	{
		if ( IsRecord( path ) && _records.Contains( path ) )
		{
			_records.Remove( path );
			if ( _records.Save() is not null ) return false;
		}
		return DeleteFile( path ) && DeleteFile( path + ".rec" );
	}

	// During import and startup a failed listing must not look like an empty data set.
	public List<string> ListRequired( string folder, bool directories )
	{
		var names = DiskList( folder, directories );
		var extra = directories ? _records.Folders( folder ) : _records.Names( folder );
		for ( var i = 0; i < extra.Count; i++ )
			if ( !names.Contains( extra[i] ) ) names.Add( extra[i] );
		return names;
	}

	public override List<string> Files( string folder )
	{
		try
		{
			return ListRequired( folder, false );
		}
		catch ( Exception )
		{
			return new List<string>();
		}
	}

	public override List<string> Folders( string folder )
	{
		try
		{
			return ListRequired( folder, true );
		}
		catch ( Exception )
		{
			return new List<string>();
		}
	}

	public override bool DeleteFolder( string folder )
	{
		try
		{
			if ( folder is not null ) _records.RemovePrefix( folder + "/" );
			if ( _records.Save() is not null ) return false;
			if ( FileSystem.Data.DirectoryExists( folder ) ) FileSystem.Data.DeleteDirectory( folder, true );
			return !FileSystem.Data.DirectoryExists( folder );
		}
		catch ( Exception )
		{
			return false;
		}
	}

	static bool IsRecord( string path )
	{
		if ( string.IsNullOrEmpty( path ) || !path.StartsWith( "superuser/" ) ) return false;
		if ( path == "superuser/storage.json" || path == "superuser/owners.json" || path == "superuser/ui.json" ) return false;
		if ( path.StartsWith( "superuser/windows/" ) || path.StartsWith( "superuser/logs/" ) || path.StartsWith( "superuser/audit/" ) ) return false;
		if ( path.StartsWith( "superuser/chat/" ) || path.StartsWith( "superuser/backups/" ) || path.StartsWith( "superuser/damaged/" ) ) return false;
		if ( path.StartsWith( "superuser/screenshots/" ) ) return false;
		if ( path.EndsWith( ".corrupt" ) || path.EndsWith( ".ndjson" ) || path.EndsWith( ".rec" ) ) return false;
		return path.EndsWith( ".json" ) || path.EndsWith( ".json.bak" ) || path.EndsWith( ".row" );
	}

	void Absorb( string folder )
	{
		if ( SkipFolder( folder ) ) return;
		var files = DiskList( folder, false );
		for ( var i = 0; i < files.Count; i++ )
		{
			var path = folder + "/" + files[i];
			if ( files[i].EndsWith( ".rec" ) )
			{
				RememberSidecar( path );
				continue;
			}
			if ( !IsRecord( path ) || _records.Contains( path ) ) continue;
			var text = ReadText( path );
			if ( string.IsNullOrEmpty( text ) ) continue;
			_records.Put( path, text );
			Remember( path );
		}
		var folders = DiskList( folder, true );
		for ( var i = 0; i < folders.Count; i++ ) Absorb( folder + "/" + folders[i] );
	}

	void RememberSidecar( string path )
	{
		var json = path.Substring( 0, path.Length - 4 );
		if ( !_records.Contains( json ) && string.IsNullOrEmpty( ReadText( json ) ) )
		{
			var packed = ReadText( path );
			if ( !string.IsNullOrEmpty( packed ) )
			{
				try
				{
					var records = SuperuserRecordStore.Read( Convert.FromBase64String( packed ) );
					if ( records.Count > 0 ) _records.Put( json, records[0] );
				}
				catch ( Exception )
				{
				}
			}
		}
		if ( _records.Contains( json ) ) Remember( path );
	}

	void Remember( string path )
	{
		if ( !_retire.Contains( path ) ) _retire.Add( path );
		var sidecar = path.EndsWith( ".rec" ) ? null : path + ".rec";
		if ( sidecar is not null && !_retire.Contains( sidecar ) ) _retire.Add( sidecar );
	}

	static bool SkipFolder( string folder ) =>
		folder == "superuser/windows" || folder == "superuser/logs" || folder == "superuser/audit" || folder == "superuser/chat"
		|| folder == "superuser/backups" || folder == "superuser/damaged" || folder == "superuser/screenshots";

	static List<string> DiskList( string folder, bool directories )
	{
		if ( !FileSystem.Data.DirectoryExists( folder ) ) return new List<string>();
		var found = directories ? FileSystem.Data.FindDirectory( folder, "*", false ) : FileSystem.Data.FindFile( folder, "*", false );
		var names = new List<string>();
		foreach ( var name in found )
		{
			if ( name == "store.db" || name == "store.db.bak" || name == "store.db.new" ) continue;
			names.Add( name );
		}
		return names;
	}

	void Retire( string path )
	{
		DeleteFile( path );
		DeleteFile( path + ".rec" );
	}

	static bool DeleteFile( string path )
	{
		try
		{
			if ( FileSystem.Data.FileExists( path ) ) FileSystem.Data.DeleteFile( path );
			return !FileSystem.Data.FileExists( path );
		}
		catch ( Exception )
		{
			return false;
		}
	}
}

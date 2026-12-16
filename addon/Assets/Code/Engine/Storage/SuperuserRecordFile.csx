/// <summary>
/// The host's embedded record table at superuser/store.db. Documents live here instead of one JSON file each.
/// A backup is kept at store.db.bak. Client layout, the storage marker, owners import, and append-only logs stay files.
/// </summary>
public sealed class SuperuserRecordFile
{
	public const string Path = "superuser/store.db";
	public const string Backup = "superuser/store.db.bak";
	public const string Temporary = "superuser/store.db.new";

	List<string> _keys = new List<string>();
	List<string> _values = new List<string>();
	bool _open;
	bool _dirty;
	bool _legacy;

	public int Count => _keys.Count;

	/// <summary>The file that was opened was the previous table. The next save writes the current one.</summary>
	public bool Legacy => _legacy;

	public void Open()
	{
		if ( _open ) return;
		_open = true;
		if ( !FileSystem.Data.FileExists( Path ) )
		{
			if ( FileSystem.Data.FileExists( Backup ) ) Load( Backup, true );
			return;
		}
		try { Load( Path, false ); }
		catch ( Exception e )
		{
			Log.Warning( "Superuser: " + Path + " could not be read (" + e.Message + "). Trying the backup." );
			_keys.Clear();
			_values.Clear();
			Load( Backup, true );
		}
	}

	void Load( string path, bool required )
	{
		if ( !FileSystem.Data.FileExists( path ) )
		{
			if ( required ) throw new Exception( path + " is missing." );
			return;
		}
		var text = FileSystem.Data.ReadAllText( path ) ?? "";
		if ( SuperuserDatabase.IsPrevious( text ) ) _legacy = true;
		SuperuserDatabase.Read( text, _keys, _values );
		if ( _legacy ) _dirty = true;
	}

	/// <summary>Copies records this table does not already have. Returns how many were added.</summary>
	public int ImportMissing( string text )
	{
		Open();
		if ( string.IsNullOrEmpty( text ) ) return 0;
		if ( SuperuserDatabase.IsPrevious( text ) ) _legacy = true;
		var keys = new List<string>();
		var values = new List<string>();
		SuperuserDatabase.Read( text, keys, values );
		var added = 0;
		for ( var i = 0; i < keys.Count; i++ )
		{
			if ( Index( keys[i] ) >= 0 ) continue;
			_keys.Add( keys[i] );
			_values.Add( values[i] ?? "" );
			added++;
		}
		if ( added > 0 ) _dirty = true;
		return added;
	}

	/// <summary>Writes the current table in the new format over the backup.</summary>
	public string WriteSnapshot()
	{
		Open();
		return WriteChecked( Backup, SuperuserDatabase.Write( _keys, _values ) );
	}

	public bool Contains( string key )
	{
		Open();
		return Index( key ) >= 0;
	}

	public string Get( string key )
	{
		Open();
		var at = Index( key );
		return at < 0 ? null : _values[at];
	}

	public void Put( string key, string value )
	{
		Open();
		var at = Index( key );
		if ( at < 0 )
		{
			_keys.Add( key );
			_values.Add( value ?? "" );
		}
		else _values[at] = value ?? "";
		_dirty = true;
	}

	public void Remove( string key )
	{
		Open();
		var at = Index( key );
		if ( at < 0 ) return;
		_keys.RemoveAt( at );
		_values.RemoveAt( at );
		_dirty = true;
	}

	public void RemovePrefix( string prefix )
	{
		Open();
		for ( var i = _keys.Count - 1; i >= 0; i-- )
		{
			if ( !_keys[i].StartsWith( prefix ) ) continue;
			_keys.RemoveAt( i );
			_values.RemoveAt( i );
			_dirty = true;
		}
	}

	public List<string> Names( string folder )
	{
		Open();
		var names = new List<string>();
		var prefix = folder + "/";
		for ( var i = 0; i < _keys.Count; i++ )
		{
			if ( !_keys[i].StartsWith( prefix ) ) continue;
			var rest = _keys[i].Substring( prefix.Length );
			if ( rest.IndexOf( '/' ) >= 0 || names.Contains( rest ) ) continue;
			names.Add( rest );
		}
		return names;
	}

	public List<string> Folders( string folder )
	{
		Open();
		var names = new List<string>();
		var prefix = folder + "/";
		for ( var i = 0; i < _keys.Count; i++ )
		{
			if ( !_keys[i].StartsWith( prefix ) ) continue;
			var rest = _keys[i].Substring( prefix.Length );
			var slash = rest.IndexOf( '/' );
			if ( slash <= 0 ) continue;
			var name = rest.Substring( 0, slash );
			if ( !names.Contains( name ) ) names.Add( name );
		}
		return names;
	}

	public string Save()
	{
		Open();
		if ( !_dirty ) return null;
		KeepRowsOnDisk();
		var text = SuperuserDatabase.Write( _keys, _values );
		var problem = WriteChecked( Temporary, text );
		if ( problem is not null ) return problem;
		if ( FileSystem.Data.FileExists( Path ) )
		{
			var previous = FileSystem.Data.ReadAllText( Path );
			if ( previous is not null )
			{
				problem = WriteChecked( Backup, previous );
				if ( problem is not null ) return problem;
			}
		}
		problem = WriteChecked( Path, text );
		if ( problem is not null ) return problem;
		try { if ( FileSystem.Data.FileExists( Temporary ) ) FileSystem.Data.DeleteFile( Temporary ); }
		catch ( Exception ) { }
		_dirty = false;
		return null;
	}

	// A session that opened an older copy must not write that copy over records added since.
	void KeepRowsOnDisk()
	{
		if ( !FileSystem.Data.FileExists( Path ) ) return;
		var text = FileSystem.Data.ReadAllText( Path );
		if ( string.IsNullOrEmpty( text ) ) return;
		try
		{
			var keys = new List<string>();
			var values = new List<string>();
			SuperuserDatabase.Read( text, keys, values );
			for ( var i = 0; i < keys.Count; i++ )
			{
				if ( Index( keys[i] ) >= 0 ) continue;
				_keys.Add( keys[i] );
				_values.Add( values[i] ?? "" );
			}
		}
		catch ( Exception )
		{
		}
	}

	static string WriteChecked( string path, string text )
	{
		try
		{
			FileSystem.Data.CreateDirectory( "superuser" );
			FileSystem.Data.WriteAllText( path, text );
			return FileSystem.Data.ReadAllText( path ) == text ? null : path + " failed verification.";
		}
		catch ( Exception e )
		{
			return path + ": " + e.Message;
		}
	}

	int Index( string key )
	{
		for ( var i = 0; i < _keys.Count; i++ )
			if ( _keys[i] == key ) return i;
		return -1;
	}
}

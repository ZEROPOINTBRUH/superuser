/// <summary>Logical A/B files stay in RAM for the existing readers, journal and host handoff. Checkpoint changed records before their manifests. Operational files (exports, screenshots, backups) are not gameplay state.</summary>
public sealed class SuperuserBufferedStore : SuperuserStore
{
	public const string Marker = "superuser/storage.json";
	public const string Version = "{\"v\":1,\"mode\":\"sharded\"}";
	const string Root = "superuser/";
	const string Records = "superuser/records/";
	const string Kinds = "owners,ranks,moderation,punishment,modules,reports,evasion-identities,journal-mark,logs";
	const string Shards = "ranks,moderation,evasion-identities";
	SuperuserDataStore _disk;
	SuperuserSessionStore _memory = new SuperuserSessionStore();
	SuperuserStorageConfig _settings = new SuperuserStorageConfig();
	HashSet<string> _dirty = new HashSet<string>();
	List<string> _batch = new List<string>();
	bool _removeImport;

	public SuperuserStorageService Players { get; private set; }
	public SuperuserDailyLog Logs { get; private set; }

	public SuperuserBufferedStore( SuperuserDataStore disk )
	{
		_disk = disk;
		Players = new SuperuserStorageService( disk, SuperuserStoragePaths.Root );
		Logs = new SuperuserDailyLog( disk );
	}

	public void Load()
	{
		var problem = Players.Load();
		if ( problem is not null ) throw new Exception( problem );
		_settings.Load( _disk, Root + "config.json", _memory );
		Documents( false );
		problem = _disk.MigrateRecords();
		if ( problem is not null ) throw new Exception( problem );
	}

	public void Import( SuperuserSeenBook book, long now )
	{
		Documents( true );
		var problem = Players.Convert( book, now ) ?? FlushDirty();
		if ( problem is not null ) throw new Exception( problem );
	}

	void Documents( bool legacy )
	{
		foreach ( var kind in Kinds.Split( ',' ) )
		{
			Fetch( Root + kind + ".a.json", legacy );
			Fetch( Root + kind + ".b.json", legacy );
		}
		foreach ( var shard in Shards.Split( ',' ) ) Folder( shard, legacy );
		var folders = _disk.ListRequired( (legacy ? Root : Records) + "modules", true );
		if ( folders.Count > SuperuserBackups.MaximumListed ) throw new Exception( "Too many module folders to load safely." );
		foreach ( var id in folders )
			if ( SuperuserKey.IsValid( id ) ) Folder( "modules/" + id, legacy );
	}

	void Folder( string name, bool legacy )
	{
		var names = _disk.ListRequired( (legacy ? Root : Records) + name, false );
		if ( names.Count > SuperuserSessionStore.MaximumFiles ) throw new Exception( $"Too many files in {name}." );
		foreach ( var file in names )
		{
			if ( !Copy( file ) ) continue;
			var path = Root + name + "/" + file;
			if ( Setting( path ) && !legacy ) continue;
			Fetch( path, legacy );
		}
	}

	static bool Copy( string path ) => path.EndsWith( ".a.json" ) || path.EndsWith( ".b.json" );
	static bool Setting( string path ) => path.StartsWith( "superuser/modules/" ) && (path.EndsWith( "/settings.a.json" ) || path.EndsWith( "/settings.b.json" ));
	static bool IsIndex( string path ) => path.LastIndexOf( '/' ) == Root.Length - 1 && Copy( path );
	static bool Cached( string path ) => IsIndex( path ) || path.StartsWith( "superuser/modules/" ) || path.StartsWith( "superuser/journal/" )
		|| path.StartsWith( "superuser/ranks/" ) || path.StartsWith( "superuser/moderation/" ) || path.StartsWith( "superuser/evasion-identities/" );

	static string Physical( string path )
	{
		var name = path.Substring( Root.Length );
		if ( !IsIndex( path ) ) return Records + name;
		return Root + "index_" + (name.EndsWith( ".a.json" ) ? name.Substring( 0, name.Length - 7 ) + ".json" : name);
	}

	void Fetch( string key, bool legacy )
	{
		var path = legacy ? key : Physical( key );
		var text = _disk.Read( path );
		if ( text is null ) return;
		if ( !legacy ) text = Decode( path, text );
		else if ( text == "" ) throw new Exception( $"Cannot convert unreadable {path}." );
		var problem = legacy ? Write( key, text ) : _memory.Write( key, text );
		if ( problem is not null ) throw new Exception( $"{path}: {problem}" );
	}

	string Decode( string path, string text )
	{
		try
		{
			var json = SuperuserJson.Parse( text );
			if ( SuperuserJson.Long( json, "v", path ) != 1 ) throw new Exception( "Unsupported storage version: " + path );
			json.Remove( "v" );
			SuperuserJson.Fields( json, "kind,schema,generation,data", path );
			return json.ToJsonString();
		}
		catch ( Exception e )
		{
			if ( e.Message.StartsWith( "Unsupported" ) ) throw new Exception( e.Message );
			Quarantine( _disk, path, text, e.Message );
			// Let the existing A/B reader recover from the twin or a daily backup, not an apparent missing file.
			return "";
		}
	}

	public static void Quarantine( SuperuserStore disk, string path, string text, string error )
	{
		Log.Warning( $"Superuser: damaged {path}: {error}" );
		if ( text == "" && disk.Size( path ) > 0 ) throw new Exception( $"Couldn't read {path}." );
		var backup = path + ".corrupt";
		var previous = disk.Read( backup );
		if ( previous == text ) return;
		if ( previous is not null ) backup = path + "." + Guid.NewGuid().ToString() + ".corrupt";
		var failed = Verified( disk, backup, text );
		if ( failed is not null ) throw new Exception( failed );
	}

	public static string Verified( SuperuserStore disk, string path, string text )
	{
		var problem = disk.Write( path, text );
		if ( problem is not null ) return $"{path}: {problem}";
		return disk.Read( path ) == text ? null : $"{path} failed verification.";
	}

	public override string Read( string path ) => Cached( path ) ? _memory.Read( path ) : _disk.Read( path );
	public override long Size( string path ) => Cached( path ) ? _memory.Size( path ) : _disk.Size( path );
	public override List<string> Files( string folder ) => Cached( folder + "/" ) ? _memory.Files( folder ) : _disk.Files( folder );
	public override List<string> Folders( string folder ) => Cached( folder + "/" ) ? _memory.Folders( folder ) : _disk.Folders( folder );
	public override bool DeleteFolder( string folder ) => !Cached( folder + "/" ) && _disk.DeleteFolder( folder );

	public override string Write( string path, string text )
	{
		if ( !Cached( path ) ) return _disk.Write( path, text );
		var failed = _memory.Write( path, text );
		if ( failed is not null || path.StartsWith( "superuser/journal/" ) ) return failed;
		if ( Setting( path ) )
		{
			var folder = path.Substring( 0, path.LastIndexOf( '/' ) );
			_settings.Put( folder.Substring( SuperuserSettingsFiles.Folder.Length + 1 ), text );
		}
		else _dirty.Add( path );
		return null;
	}

	public override bool Delete( string path )
	{
		if ( path == SuperuserStoragePaths.OwnersImport )
		{
			_removeImport = true;
			return true;
		}
		if ( !Cached( path ) ) return _disk.Delete( path );
		if ( !path.StartsWith( "superuser/journal/" ) ) _dirty.Add( path );
		return _memory.Delete( path );
	}

	public string FlushDirty()
	{
		try
		{
			var problem = Logs.Flush() ?? _settings.Save( _disk, Root + "config.json" );
			if ( problem is not null ) return problem;
			_batch.Clear();
			foreach ( var path in _dirty ) if ( !IsIndex( path ) && _memory.Read( path ) is not null ) _batch.Add( path );
			foreach ( var path in _dirty ) if ( IsIndex( path ) ) _batch.Add( path );
			foreach ( var path in _dirty ) if ( !IsIndex( path ) && _memory.Read( path ) is null ) _batch.Add( path );
			foreach ( var key in _batch )
			{
				var physical = Physical( key );
				var text = _memory.Read( key );
				if ( text is null )
				{
					if ( !_disk.Delete( physical ) ) return "Could not delete " + physical;
				}
				else
				{
					var json = SuperuserJson.Parse( text );
					json["v"] = JsonValue.Create( 1 );
					var encoded = json.ToJsonString();
					if ( encoded.Length > SuperuserJson.MaximumLength ) return physical + " exceeds the file size limit.";
					problem = Verified( _disk, physical, encoded );
					if ( problem is not null ) return problem;
				}
				_dirty.Remove( key );
			}
			if ( _removeImport && !_disk.Delete( SuperuserStoragePaths.OwnersImport ) ) return "Failed to retire the owners import.";
			_removeImport = false;
			return null;
		}
		catch ( Exception e ) { return e.Message; }
	}
}

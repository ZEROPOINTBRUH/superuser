/// <summary>Legacy stays authoritative until the final marker verifies. Process sealed log parts oldest first, then checkpoint the still-live host and take its newest part at cutover.</summary>
public sealed class SuperuserStorageMigration
{
	public const string Pending = "superuser/storage.pending";
	const string Audit = "superuser/audit";
	SuperuserDataStore _disk;
	List<string> _parts;
	int _next;
	HashSet<string> _started = new HashSet<string>();
	public SuperuserBufferedStore Target { get; private set; }

	public SuperuserStorageMigration( SuperuserDataStore disk )
	{
		_disk = disk;
		Target = new SuperuserBufferedStore( disk );
	}

	public static SuperuserBufferedStore CreateFresh( SuperuserDataStore disk )
	{
		var migration = new SuperuserStorageMigration( disk );
		migration.Begin();
		migration.Finish( new SuperuserSeenBook() );
		return migration.Target;
	}

	void Begin()
	{
		if ( _disk.Read( SuperuserBufferedStore.Marker ) is not null || _disk.Read( SuperuserStorage.Config ) is not null )
			throw new Exception( "Storage selection changed. Restart the server before converting." );
		var pending = _disk.Read( Pending );
		if ( pending is null )
		{
			SuperuserStorage.InspectDestination( _disk );
			var failed = SuperuserBufferedStore.Verified( _disk, Pending, SuperuserBufferedStore.Version );
			if ( failed is not null ) throw new Exception( failed );
		}
		else if ( pending != SuperuserBufferedStore.Version ) throw new Exception( "Unknown pending storage conversion." );
		else ClearPartial();
		_parts = ListParts();
	}

	// Only a pending migration owns these destinations. Never clean a selected store or a legacy folder.
	void ClearPartial()
	{
		foreach ( var name in _disk.ListRequired( "superuser", false ) )
		{
			if ( !name.StartsWith( "index_" ) && name != "config.json" && name != "config.json.bak" ) continue;
			if ( !_disk.Delete( "superuser/" + name ) ) throw new Exception( $"Could not replace {name}." );
		}
		foreach ( var folder in new string[] { "superuser/records", "superuser/players", "superuser/logs" } )
			if ( !_disk.DeleteFolder( folder ) ) throw new Exception( $"Could not replace unfinished {folder}." );
	}

	List<string> ListParts()
	{
		var names = _disk.ListRequired( Audit, false );
		if ( names.Count > SuperuserDayParts.MaximumListed ) throw new Exception( "Too many audit files to convert safely." );
		var unique = new HashSet<string>();
		var parts = new List<string>();
		foreach ( var name in names )
		{
			if ( !name.EndsWith( ".a.json" ) && !name.EndsWith( ".b.json" ) ) continue;
			var key = name.Substring( 0, name.Length - 7 );
			if ( key.Length < 10 || !SuperuserBackups.IsDay( key.Substring( 0, 10 ) ) ) throw new Exception( $"Invalid audit name: {name}." );
			if ( unique.Add( key ) ) parts.Add( key );
		}
		parts.Sort( ( a, b ) => SuperuserMenuAudit.Compare( a, b ) );
		return parts;
	}

	public bool Step( SuperuserHostState state )
	{
		if ( _parts is null ) Begin();
		if ( _next + 1 < _parts.Count )
		{
			CopyPart( _parts[_next++] );
			return false;
		}
		var problem = state.Checkpoint();
		if ( problem is not null ) throw new Exception( problem );
		if ( !state.Menu.CanConvert || !state.Journal.CanConvert || _disk.ListRequired( SuperuserJournal.Folder, false ).Count != 0 )
			throw new Exception( "Resolve any outstanding player, export or journal problems and retry." );
		var final = ListParts();
		if ( final.Count < _parts.Count ) throw new Exception( "Audit retention changed the files. Retry conversion." );
		for ( var i = 0; i < _parts.Count; i++ )
			if ( final[i] != _parts[i] ) throw new Exception( "Audit files changed during conversion. Retry conversion." );
		_parts = final;
		if ( _next + 1 < _parts.Count ) return false;
		if ( _next < _parts.Count ) CopyPart( _parts[_next] );
		if ( _disk.Read( SuperuserBufferedStore.Marker ) is not null || _disk.Read( SuperuserStorage.Config ) is not null )
			throw new Exception( "Storage selection changed during conversion." );
		Finish( state.Menu.Seen );
		return true;
	}

	void Finish( SuperuserSeenBook seen )
	{
		Target.Import( seen, SuperuserHostState.Now() );
		var problem = SuperuserBufferedStore.Verified( _disk, SuperuserBufferedStore.Marker, SuperuserBufferedStore.Version );
		if ( problem is not null )
		{
			if ( !_disk.Delete( SuperuserBufferedStore.Marker ) ) Log.Error( "Superuser: check the storage marker before restarting." );
			throw new Exception( problem );
		}
		_disk.Delete( Pending );
	}

	void CopyPart( string name )
	{
		var day = name.Substring( 0, 10 );
		var file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, Audit + "/" + name );
		file.Open( _disk, SuperuserHostState.Now() );
		if ( file.Document is null || file.IsNewer ) throw new Exception( $"Cannot read {name}: {file.Error}" );
		var data = file.Document.Data;
		if ( SuperuserJson.Text( data, "day", 10, name ) != day ) throw new Exception( $"Wrong audit day in {name}." );
		var entries = SuperuserJson.Array( data, "entries", SuperuserAuditFormat.MaximumEntriesPerFile, name );
		var lines = new List<string>();
		for ( var i = 0; i < entries.Count; i++ ) lines.Add( SuperuserJson.Item( entries, i, name ).ToJsonString() );
		if ( lines.Count == 0 ) return;
		var path = SuperuserDailyLog.Folder + "/" + day + ".ndjson";
		var text = string.Join( "\n", lines ) + "\n";
		var problem = _started.Add( day ) ? SuperuserBufferedStore.Verified( _disk, path, text ) : _disk.Append( path, text, _disk.Size( path ) );
		if ( problem is not null ) throw new Exception( problem );
	}
}

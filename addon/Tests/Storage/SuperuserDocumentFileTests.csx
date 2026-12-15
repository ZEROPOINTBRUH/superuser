/// <summary>Data safety on disk: a write killed halfway, damaged copies, the backup as last resort, and audit parts rolling over.</summary>
public static class SuperuserDocumentFileTests
{
	const long Noon = 1796472000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var file = Open( store );
		Check( failures, "a fresh file saves to A then B", file.Document is null && Save( store, file, 1 ) is null && Save( store, file, 2 ) is null
			&& Open( store ).LoadedFrom == "b" );

		store.CutWrites = true;
		Check( failures, "a write cut short reports failure", Save( store, file, 3 ) is not null );
		store.CutWrites = false;
		file = Open( store );
		var warning = string.Join( " ", file.TakeWarnings() );
		Check( failures, "a write cut short keeps the last good copy", file.LoadedFrom == "b" && Revision( file ) == 2
			&& warning.StartsWith( "superuser/ranks.a.json is damaged" ) && store.Files( SuperuserBackups.DamagedFolder ).Count == 1 );
		Check( failures, "the next save goes over the damaged copy", Save( store, file, 3 ) is null && Open( store ).LoadedFrom == "a" );

		Check( failures, "a backup is written once a day", SuperuserBackups.Write( store, "2026-12-04", "ranks", file.Text ) is null
			&& SuperuserBackups.Write( store, "2026-12-04", "ranks", "changed" ) is null && store.Read( SuperuserBackups.Path( "2026-12-04", "ranks" ) ) == file.Text );
		store.Damage( file.PathOf( "a" ), "{" );
		store.Damage( file.PathOf( "b" ), "" );
		file = Open( store );
		Check( failures, "both copies damaged: the newest backup loads and saves go on", file.LoadedFrom == "2026-12-04" && Revision( file ) == 3
			&& file.CanWrite && string.Join( " ", file.TakeWarnings() ).Contains( "Loaded the backup of 2026-12-04" ) && Save( store, file, 4 ) is null
			&& Open( store ).LoadedFrom == "a" );

		store.Damage( SuperuserBackups.Path( "2026-12-04", "ranks" ), "x" );
		store.Damage( file.PathOf( "a" ), "x" );
		file = Open( store );
		Check( failures, "nothing good left: nothing loads or saves", file.Document is null && !file.CanWrite && file.Error.EndsWith( "No backup reads either." ) );

		for ( var day = 1; day <= 20; day++ ) SuperuserBackups.Write( store, $"2026-11-{day:00}", "ranks", "x" );
		Check( failures, "backups keep the newest days", SuperuserBackups.Prune( store ) is null && SuperuserBackups.Days( store ).Count == SuperuserBackups.KeptDays
			&& SuperuserBackups.Days( store )[0] == "2026-12-04" );
		CheckAudit( failures );
		return failures;
	}

	// A full part rolls over; reopening the day loads its newest part to append to
	static void CheckAudit( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var log = new SuperuserAuditLog();
		log.Open( store, Noon );
		var added = true;
		for ( var i = 0; i <= SuperuserAuditFormat.MaximumEntriesPerFile; i++ )
			added = added && log.Append( store, Entry( i, Noon + i ) ) is null;
		Check( failures, "a full audit part rolls over", added && log.Flush( store ) is null && store.Read( "superuser/audit/2026-12-05.1.a.json" ) is not null );

		log = new SuperuserAuditLog();
		log.Open( store, Noon );
		for ( var frame = 0; frame < 20 && !log.Step( store, Noon ); frame++ ) { }
		Check( failures, "reopening appends to the newest part", log.Append( store, Entry( 9999, Noon ) ) is null && log.Flush( store ) is null
			&& store.Read( "superuser/audit/2026-12-05.1.b.json" ) is not null );
		Check( failures, "midnight starts the next day's file", log.Append( store, Entry( 10000, Noon + 86400 ) ) is null && log.Flush( store ) is null
			&& store.Read( "superuser/audit/2026-12-06.a.json" ) is not null );
	}

	static SuperuserAuditEntry Entry( int index, long time )
		=> SuperuserAuditEntry.Create( "e" + index, SuperuserAuditStage.Intent, time, "76561199000000001", "Admin", "kick", "", null, "", "" );

	static SuperuserDocumentFile Open( SuperuserMemoryStore store )
	{
		var file = SuperuserDocumentFile.OfKind( SuperuserRanksFormat.Kind, SuperuserRanksFormat.Schema );
		file.Open( store, Noon );
		return file;
	}

	static string Save( SuperuserMemoryStore store, SuperuserDocumentFile file, long revision )
	{
		var data = SuperuserRanksFormat.WriteSingle( SuperuserDefaultRanks.Create() );
		data["revision"] = JsonValue.Create( revision );
		return file.Save( store, data );
	}

	static long Revision( SuperuserDocumentFile file ) => file.Document is null ? -1 : SuperuserJson.Long( file.Document.Data, "revision", "test" );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "DocumentFile: " + what );
	}
}

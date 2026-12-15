/// <summary>
/// When sharded files are found damaged at rest: a shard written once still has a twin, and with both copies damaged
/// the backup's copy at the same generation loads; a merge keeps the dropped shard until the other manifest copy is
/// overwritten; a day's backup is complete only with every file of it and matches its manifest after a fallback load;
/// an older Superuser refuses sharded data instead of reading or overwriting it.
/// </summary>
public static class SuperuserShardFallbackTests
{
	const long Noon = 1796472000;
	const string Day = "2026-12-05";
	const string Admin = "76561199000000000";
	const string Bob = "76561199010000001";

	public static List<string> Run()
	{
		var failures = new List<string>();
		DamagedShard( failures );
		ManifestFallback( failures );
		BackupRestore( failures );
		Rollback( failures );
		return failures;
	}

	// One save writes a new shard once; damaging its copies one, then both, still loads it
	static void DamagedShard( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Fresh( store );
		for ( var i = 0; i < 3; i++ ) Note( data, $"0000000{i}" );
		Save( data, store );
		store.Damage( "superuser/moderation/records-1.a.json", "{" );
		var twin = Fresh( store );
		Check( failures, "a shard written once loads from its twin", twin.Ledger.All().Count == 3 && twin.WriteProblem( "moderation" ) is null );

		Backup( data, store );
		store.Damage( "superuser/moderation/records-1.b.json", "{" );
		var backup = Fresh( store );
		Check( failures, "with both copies damaged the backup's copy at that generation loads, and the damaged ones are kept",
			backup.Ledger.All().Count == 3 && backup.WriteProblem( "moderation" ) is null && store.Files( SuperuserBackups.DamagedFolder ).Count >= 2 );
	}

	// A save that drops a shard keeps its files until the manifest after it, so the older manifest copy still loads
	static void ManifestFallback( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var file = Sharded( store );
		Walk( file, new List<string> { "k1", "k2", "k3" }, 1 );
		Commit( store, file );
		Walk( file, new List<string> { "k1", "k3" }, 1 );
		Commit( store, file );

		var newest = Newest( store );
		var text = store.Read( newest );
		store.Damage( newest, "{" );
		Check( failures, "the older manifest loads with the shard the newest dropped", Count( store ) == 3 );
		store.Damage( newest, text );

		Walk( file, new List<string> { "k1", "k3", "k4" }, 1 );
		Commit( store, file );
		Check( failures, "the dropped shard's files go one save later", store.Read( "superuser/moderation/records-2.a.json" ) is null
			&& store.Read( "superuser/moderation/records-2.b.json" ) is null && Count( store ) == 3 );
	}

	// A shard refused by the disk leaves the day without its manifest and is retried; after a fallback load the backup
	// waits for the save, and either day restores
	static void BackupRestore( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Fresh( store );
		Note( data, "00000001" );
		Save( data, store );
		store.RefusePrefix = $"superuser/backups/{Day}/moderation-records";
		Backup( data, store );
		var refused = data.BackupProblem is not null && store.Read( SuperuserBackups.Path( Day, "moderation" ) ) is null;
		store.RefusePrefix = "";
		Backup( data, store );
		Check( failures, "a day missing a shard isn't complete, and the retry completes it", refused && data.BackupProblem is null && Restored( store ) == 1 );

		store = new SuperuserMemoryStore();
		data = Fresh( store );
		data.Ledger.Restrict( "00000002", SuperuserModerationKind.Ban, Bob, Admin, "Cheating", "", SuperuserDuration.Permanent(), Noon );
		data.MarkModeration();
		Save( data, store );
		data.Ledger.Lift( Bob, SuperuserModerationKind.Ban, SuperuserRankResolver.Console, "Appeal", Noon + 5 );
		data.MarkModeration();
		Save( data, store );
		store.Damage( "superuser/moderation/records-1.b.json", "{" );
		var fallback = Fresh( store );
		Backup( fallback, store );
		var waited = fallback.BackupWaiting && store.Read( SuperuserBackups.Path( Day, "moderation" ) ) is null;
		Save( fallback, store );
		Backup( fallback, store );
		Check( failures, "after a fallback load the backup waits for the save, then restores", waited && !fallback.BackupWaiting && Restored( store ) == 1 );
	}

	// Moderation saved sharded (schema 3) over a schema 2 file: Superuser at schema 2 neither loads nor writes it
	static void Rollback( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var ledger = new SuperuserModerationLedger();
		ledger.Log( "00000001", SuperuserModerationKind.Note, Bob, Admin, "note", "", 0, Noon );
		var single = SuperuserDocumentFile.OfKind( SuperuserModerationFormat.Kind, 2 );
		single.Open( store, Noon );
		var failed = single.Save( store, SuperuserModerationFormat.WriteSingle( ledger ) );
		var data = Fresh( store );
		Save( data, store );
		var older = SuperuserDocumentFile.OfKind( SuperuserModerationFormat.Kind, 2 );
		older.Open( store, Noon );
		Check( failures, "an older Superuser refuses the sharded moderation", failed is null && data.Ledger.All().Count == 1
			&& older.Document is null && !older.CanWrite );
	}

	static SuperuserData Fresh( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var i = 0; i < 400 && !data.Step( store, Noon ); i++ ) { }
		return data;
	}

	static void Note( SuperuserData data, string id )
	{
		data.Ledger.Log( id, SuperuserModerationKind.Note, Bob, Admin, "note", "", 0, Noon );
		data.MarkModeration();
	}

	static void Save( SuperuserData data, SuperuserStore store )
	{
		for ( var i = 0; i < 100 && data.IsDirty; i++ ) data.SaveNext( store, Noon );
	}

	static void Backup( SuperuserData data, SuperuserStore store )
	{
		for ( var i = 0; i < 100 && !data.BackupStep( store, Day ); i++ ) { }
	}

	// The day's backup alone, with both live manifests damaged: the records it loads (-1 when it refuses writes)
	static int Restored( SuperuserMemoryStore store )
	{
		var restore = new SuperuserMemoryStore();
		foreach ( var name in store.Files( $"{SuperuserBackups.Folder}/{Day}" ) )
			restore.Damage( $"{SuperuserBackups.Folder}/{Day}/{name}", store.Read( $"{SuperuserBackups.Folder}/{Day}/{name}" ) );
		restore.Damage( "superuser/moderation.a.json", "{" );
		restore.Damage( "superuser/moderation.b.json", "{" );
		var data = Fresh( restore );
		return data.WriteProblem( "moderation" ) is null ? data.Ledger.All().Count : -1;
	}

	static SuperuserShardedFile Sharded( SuperuserStore store )
	{
		var file = new SuperuserShardedFile( SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema, SuperuserModerationFormat.FirstSharded,
			SuperuserModerationFormat.Lists );
		file.Open( store, Noon );
		return file;
	}

	// Items too large to share a shard: one shard each
	static void Walk( SuperuserShardedFile file, List<string> keys, long stamp )
	{
		file.BeginWalk();
		foreach ( var key in keys )
			if ( file.List( 0 ).Visit( key, key, stamp ) ) file.List( 0 ).Keep( "{\"v\":\"" + new string( 'x', 150000 ) + key + "\"}" );
		file.EndWalk();
	}

	static void Commit( SuperuserStore store, SuperuserShardedFile file )
	{
		for ( var i = 0; i < 20 && file.SaveStep( store, new JsonObject() ) is null && !file.IsSaved; i++ ) { }
	}

	static int Count( SuperuserStore store )
	{
		var file = Sharded( store );
		var count = 0;
		try
		{
			for ( var i = 0; i < 100 && file.NextItem() is not null; i++ ) count++;
		}
		catch ( Exception )
		{
			return -1;
		}

		return count;
	}

	static string Newest( SuperuserMemoryStore store )
	{
		var a = SuperuserDocumentFormat.Read( store.Read( "superuser/moderation.a.json" ), SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema );
		var b = SuperuserDocumentFormat.Read( store.Read( "superuser/moderation.b.json" ), SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema );
		return b.Document is not null && (a.Document is null || b.Document.Generation > a.Document.Generation) ? "superuser/moderation.b.json" : "superuser/moderation.a.json";
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ShardFallback: " + what );
	}
}

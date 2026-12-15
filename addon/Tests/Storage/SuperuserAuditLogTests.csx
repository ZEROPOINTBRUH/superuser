/// <summary>Player-length text fits the audit log, and one damaged entry costs only itself, not the day.</summary>
public static class SuperuserAuditLogTests
{
	const string Admin = "76561199000000001";
	const long Noon = 1796472000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var reply = "'target': no online player is named '" + new string( 'a', 300 ) + "'.\tUse a Steam ID.";
		var entries = new List<SuperuserAuditEntry>
		{
			SuperuserAuditEntry.Create( "a1", SuperuserAuditStage.Intent, Noon, Admin, "Admin", "kick", "\"" + new string( 'a', 600 ) + "\"", null, "", "" ),
			SuperuserAuditEntry.Create( "a1", SuperuserAuditStage.Outcome, Noon, Admin, "Admin", "kick", "", null, "invalid", reply ),
			SuperuserAuditEntry.Create( "a2", SuperuserAuditStage.Outcome, Noon + 1, Admin, "Admin", "ban", "", new List<string> { "76561199000000002" }, "success", "Banned." ),
		};
		var message = entries[1].Message;
		Check( failures, "an overlong reply is cut to fit", message.Length == SuperuserModerationRecord.MaximumReasonLength && message.EndsWith( "…" ) && !message.Contains( "\t" ) );

		var data = SuperuserAuditFormat.Write( "2026-12-05", entries );
		var reader = Read( data );
		Check( failures, "user-length text reads back", reader.Error is null && reader.Entries.Count == 3 && reader.Skipped == 0 && reader.Entries[1].Message == message );

		data["entries"].AsArray()[1]["message"] = JsonValue.Create( reply );
		reader = Read( data );
		Check( failures, "a damaged entry is skipped, the rest of the day stays", reader.Error is null && reader.Entries.Count == 2 && reader.Skipped == 1
			&& reader.Problems[0].StartsWith( "audit entry 2: The message is too long" ) );

		var tomorrow = SuperuserAuditEntry.Create( "a3", SuperuserAuditStage.Intent, Noon + 86400, Admin, "Admin", "kick", "", null, "", "" );
		Check( failures, "an entry from another day isn't written", Throws( new List<SuperuserAuditEntry> { tomorrow } ) );
		var store = new SuperuserMemoryStore();
		Check( failures, "a part of long entries rolls over before it outgrows a shard", LongPartsFit( store ) );
		Check( failures, "parts the folder listing missed are skipped, never started over", MissedPartsKept( store ) );
		return failures;
	}

	// 200 entries of the longest text: each part saved stays within the cap
	static bool LongPartsFit( SuperuserMemoryStore store )
	{
		var log = Opened( store );
		var text = new string( 'Ж', SuperuserAuditEntry.MaximumArgumentsLength );
		for ( var i = 0; i < 200; i++ )
			if ( log.Append( store, SuperuserAuditEntry.Create( "b" + i, SuperuserAuditStage.Intent, Noon, Admin, text, "kick", text, null, "", text ) ) is not null ) return false;
		if ( log.Flush( store ) is not null || log.Part == 0 ) return false;
		foreach ( var name in store.Files( "superuser/audit" ) )
			if ( store.Read( "superuser/audit/" + name ).Length > SuperuserAuditLog.MaximumPartChars + 200 ) return false;
		return true;
	}

	// A restart whose listing misses the day's parts reopens part 0 (full); the next part starts after every existing one
	static bool MissedPartsKept( SuperuserMemoryStore store )
	{
		var names = store.Files( "superuser/audit" );
		var texts = new List<string>();
		foreach ( var name in names ) texts.Add( store.Read( "superuser/audit/" + name ) );
		store.HiddenFolder = "superuser/audit";
		var log = Opened( store );
		var text = new string( 'Ж', SuperuserAuditEntry.MaximumArgumentsLength );
		var added = log.Append( store, SuperuserAuditEntry.Create( "c1", SuperuserAuditStage.Intent, Noon, Admin, text, "kick", text, null, "", text ) ) is null
			&& log.Flush( store ) is null;
		store.HiddenFolder = "";
		for ( var i = 0; i < names.Count; i++ )
			if ( store.Read( "superuser/audit/" + names[i] ) != texts[i] ) return false;
		// The new entry's files belong to a part that didn't exist (a new copy of an old part would be its newest)
		var bases = names.Select( name => name.Substring( 0, name.Length - ".a.json".Length ) ).ToList();
		var after = store.Files( "superuser/audit" );
		foreach ( var name in after )
			if ( !names.Contains( name ) && bases.Contains( name.Substring( 0, name.Length - ".a.json".Length ) ) ) return false;
		return added && after.Count > names.Count;
	}

	static SuperuserAuditLog Opened( SuperuserMemoryStore store )
	{
		var log = new SuperuserAuditLog();
		log.Open( store, Noon );
		for ( var frame = 0; frame < 10 && !log.Step( store, Noon ); frame++ ) { }
		return log;
	}

	static SuperuserAuditReader Read( JsonObject data )
	{
		var text = SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserAuditFormat.Kind, 1, 1, data ) );
		var reader = new SuperuserAuditReader( SuperuserDocumentFormat.Read( text, SuperuserAuditFormat.Kind, 1 ).Document.Data, "2026-12-05" );
		for ( var frame = 0; frame < 10 && !reader.Step(); frame++ ) { }
		return reader;
	}

	static bool Throws( List<SuperuserAuditEntry> entries )
	{
		try
		{
			SuperuserAuditFormat.Write( "2026-12-05", entries );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "AuditLog: " + what );
	}
}

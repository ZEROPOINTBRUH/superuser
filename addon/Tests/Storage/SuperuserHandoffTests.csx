/// <summary>
/// Host migration: what a leaving host hands over loads on the new host as the same state (saved and journaled changes
/// alike), private and bulky files never travel, module files stop at their share, and a bad handoff is refused whole.
/// </summary>
public static class SuperuserHandoffTests
{
	const long Noon = 1796472000;
	const string Admin = "76561199000000001";
	const string Player = "76561199000000002";
	const string OldHost = "76561199000000003";

	public static List<string> Run()
	{
		var failures = new List<string>();
		CarriesLiveState( failures );
		KeepsPrivateFilesHome( failures );
		ModuleFilesStopAtTheirShare( failures );
		RefusesWhole( failures );
		return failures;
	}

	// A rank saved in the documents and a ban only in the journal both arrive
	static void CarriesLiveState( List<string> failures )
	{
		var disk = new SuperuserMemoryStore();
		var host = new SuperuserHandoffStore( disk, true );
		var data = Load( host );
		var journal = new SuperuserJournal();
		journal.Open( host, Noon );
		var rank = SuperuserJournalChange.Rank( Player, "admin" );
		var ranked = journal.Commit( host, rank ) is null && rank.Apply( data, Noon ) is null;
		for ( var call = 0; call < 20 && data.IsDirty; call++ ) data.SaveNext( host, Noon );
		journal.Drain( host, Noon );
		var ban = SuperuserJournalChange.Record( data.Ledger.DraftRestriction( "000000b1", SuperuserModerationKind.Ban, Player, Admin, "cheating", "",
			SuperuserDuration.Parse( "1d" ), Noon ) );
		var banned = journal.Commit( host, ban ) is null && ban.Apply( data, Noon ) is null;

		var session = new SuperuserSessionStore();
		var hosts = new List<string>();
		var problem = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, OldHost, 0, host.Carried, session, hosts );
		var taken = Load( session );
		var replay = new SuperuserJournal();
		replay.Open( session, Noon );
		for ( var call = 0; call < 20 && !replay.Replay( session, taken, Noon ); call++ ) { }
		var user = taken.Ranks.User( Player );
		Check( failures, "the new host has the saved rank and the journaled ban", ranked && banned && problem is null && hosts.Count == 1 && hosts[0] == OldHost
			&& user is not null && user.Groups().Contains( "admin" ) && taken.Ledger.Active( Player, SuperuserModerationKind.Ban, Noon ) is not null );
	}

	static void KeepsPrivateFilesHome( List<string> failures )
	{
		var kept = "superuser/owners.a.json,superuser/ranks/users-1.b.json,superuser/moderation.b.json,superuser/journal/000000000001.json,"
			+ "superuser/journal-mark.a.json,superuser/modules/prefixes/settings.a.json,superuser/modules/canticheat/flags.a.json";
		var home = "superuser/evasion-identities.a.json,superuser/evasion-identities/accounts-1.a.json,superuser/audit/2026-12-05.json,"
			+ "superuser/chat/2026-12-05.json,superuser/backups/2026-12-05/ranks.json,superuser/damaged/journal/000000000001.json,"
			+ "superuser/moderation-archive/2026-12-05.g4.json,superuser/screenshots/x.json,superuser/owners.json,superuser/client-token.txt,"
			+ "superuser/ui.json,superuser/windows/menu.json,superuser/modules/a/b/c.json,superuser/../ranks.a.json,sandbox/ranks.a.json,"
			+ "superuser/modules/../owners.a.json,superuser/modules/./.json,superuser/modules/m/bad.json,superuser/journal/.json,"
			+ "superuser/modules/m/evil\\a.json,superuser/players.a.json";
		var wrong = new List<string>();
		foreach ( var path in kept.Split( ',' ) )
			if ( !SuperuserHandoffFiles.IsCarried( path ) ) wrong.Add( path );
		foreach ( var path in home.Split( ',' ) )
			if ( SuperuserHandoffFiles.IsCarried( path ) ) wrong.Add( path );
		Check( failures, "only Superuser's live state is carried, never logs, backups, identities or a player's own files: " + string.Join( " ", wrong ), wrong.Count == 0 );
	}

	static void ModuleFilesStopAtTheirShare( List<string> failures )
	{
		var host = new SuperuserHandoffStore( new SuperuserMemoryStore(), true );
		var big = new string( 'x', SuperuserHandoffFiles.MaximumOptionalChars + 1 );
		host.Write( "superuser/modules/m/big.a.json", big );
		host.Write( "superuser/modules/m/settings.a.json", big );
		var left = host.LeftOut == 1 && !host.Carried.ContainsKey( "superuser/modules/m/big.a.json" ) && host.Carried.ContainsKey( "superuser/modules/m/settings.a.json" );
		host.Write( "superuser/modules/m/big.a.json", "{}" );
		var recovered = host.LeftOut == 0 && host.Carried["superuser/modules/m/big.a.json"] == "{}" && host.IsComplete;

		host.Write( "superuser/modules/m/ab.a.json", "{\"gen\":1}" );
		host.Write( "superuser/modules/m/ab.b.json", big );
		var pairDroppedOnWrite = host.LeftOut == 1 && !host.Carried.ContainsKey( "superuser/modules/m/ab.a.json" )
			&& !host.Carried.ContainsKey( "superuser/modules/m/ab.b.json" ) && host.Carried["superuser/modules/m/big.a.json"] == "{}";
		host.Read( "superuser/modules/m/ab.a.json" );
		var staysDroppedOnRead = host.LeftOut == 1 && !host.Carried.ContainsKey( "superuser/modules/m/ab.a.json" );

		var inner = new SuperuserMemoryStore();
		inner.Write( "superuser/modules/m/pair.a.json", big );
		inner.Write( "superuser/modules/m/pair.b.json", "{\"gen\":1}" );
		inner.Write( "superuser/modules/m/rev.a.json", "{\"gen\":1}" );
		inner.Write( "superuser/modules/m/rev.b.json", big );
		var reader = new SuperuserHandoffStore( inner, true );
		reader.Read( "superuser/modules/m/pair.a.json" );
		reader.Read( "superuser/modules/m/pair.b.json" );
		reader.Read( "superuser/modules/m/rev.a.json" );
		reader.Read( "superuser/modules/m/rev.b.json" );
		var pairDroppedOnRead = reader.LeftOut == 2 && reader.Carried.Count == 0;

		Check( failures, "module files past the share stay behind as A/B pairs, settings never do, and small writes travel again",
			left && recovered && pairDroppedOnWrite && staysDroppedOnRead && pairDroppedOnRead );
	}

	static void RefusesWhole( List<string> failures )
	{
		var files = new Dictionary<string, string>();
		files["superuser/owners.a.json"] = "{}";
		files["superuser/audit/2026-12-05.json"] = "{}";
		var foreign = new SuperuserSessionStore();
		var foreignHosts = new List<string>();
		var path = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, OldHost, 0, files, foreign, foreignHosts );
		files.Remove( "superuser/audit/2026-12-05.json" );
		var badHost = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, "abc", 0, files, new SuperuserSessionStore(), new List<string>() );
		var longHosts = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, new string( ',', SuperuserHandoffFiles.MaximumHostsTextLength + 1 ), 0, files, new SuperuserSessionStore(), new List<string>() );
		var badLeftOutNeg = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, OldHost, -1, files, new SuperuserSessionStore(), new List<string>() );
		var badLeftOutHigh = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, OldHost, SuperuserHandoffFiles.MaximumFiles + 1, files, new SuperuserSessionStore(), new List<string>() );
		var validLeftOut = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, OldHost, 2, files, new SuperuserSessionStore(), new List<string>() );
		var partial = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, false, OldHost, 0, files, new SuperuserSessionStore(), new List<string>() );
		var newer = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema + 1, true, OldHost, 0, files, new SuperuserSessionStore(), new List<string>() );
		Check( failures, "a handoff with a foreign file, a bad or oversized host list, an invalid left-out count, a partial load or another format is refused",
			path is not null && foreign.Count == 0 && foreignHosts.Count == 0 && badHost is not null && longHosts is not null
			&& badLeftOutNeg is not null && badLeftOutHigh is not null && validLeftOut is null && partial is not null && newer is not null );
	}
	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 50 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Handoff: " + what );
	}
}

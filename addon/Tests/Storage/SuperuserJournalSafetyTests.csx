/// <summary>
/// The journal never loses or undoes a confirmed change: a change whose data can't be saved stays in the journal, an
/// audit problem during replay doesn't stop the change, and an old file that couldn't be deleted doesn't come back.
/// </summary>
public static class SuperuserJournalSafetyTests
{
	const long Noon = 1796472000;
	const string Admin = "76561199000000001";
	const string Player = "76561199000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		KeepsWhatCantBeSaved( failures );
		AppliesDespiteAudit( failures );
		LeftoverDoesntReturn( failures );
		LeftoverDoesntReturnPastKept( failures );
		return failures;
	}

	// Moderation was written by a newer Superuser: the journaled ban isn't applied, and its file survives every drain
	static void KeepsWhatCantBeSaved( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var journal = Journaled( store, Noon, Ban( Load( store ), "000000b1" ) );
		store.Write( "superuser/moderation.a.json", "{\"kind\":\"moderation\",\"schema\":99,\"generation\":9,\"data\":{}}" );

		var data = Load( store );
		journal = Replay( store, data );
		for ( var call = 0; call < 20 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
		for ( var call = 0; call < 5; call++ ) journal.Drain( store, Noon );
		Check( failures, "a change into data a newer Superuser wrote stays in the journal", journal.Kept == 1 && data.Ledger.Count == 0
			&& store.Files( SuperuserJournal.Folder ).Count == 1 && Replay( store, Load( store ) ).Kept == 1 );
	}

	// Yesterday's audit log is full: the intent can't be logged, the ban is applied anyway
	static void AppliesDespiteAudit( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var yesterday = Noon - SuperuserDuration.Day;
		var journal = Journaled( store, yesterday, Ban( Load( store ), "000000b2" ) );
		store.Write( SuperuserDayParts.Base( SuperuserStoragePaths.AuditDay( yesterday, SuperuserAuditFormat.MaximumPartsPerDay - 1 ) ) + ".a.json", "{}" );

		var data = Load( store );
		journal = Replay( store, data );
		Check( failures, "an audit problem during replay doesn't stop the ban", journal.Kept == 0 && journal.Waiting == 1
			&& data.Ledger.Active( Player, SuperuserModerationKind.Ban, Noon ) is not null && !data.Audit.Contains( "00000001", SuperuserAuditStage.Intent ) );
	}

	// "rank admin" is saved but its file can't be deleted; a later "rank player" is saved: a restart keeps "player"
	static void LeftoverDoesntReturn( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		store.RefuseDelete = SuperuserJournal.Folder + "/000000000001.json";
		var applied = Rank( store, data, journal, "admin" ) && Rank( store, data, journal, SuperuserRanks.PlayerGroup );
		var restarted = Load( store );
		Replay( store, restarted );
		var user = restarted.Ranks.User( Player );
		Check( failures, "an old journal file that couldn't be deleted doesn't undo a later rank", applied
			&& store.Files( SuperuserJournal.Folder ).Count == 1 && (user is null || user.Groups().Count == 0) );
	}

	// The same while a file from a newer Superuser is kept: the mark still covers the later files and lists the kept one
	static void LeftoverDoesntReturnPastKept( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		store.Write( SuperuserJournal.Folder + "/000000000001.json", "{\"kind\":\"journal\",\"schema\":99,\"generation\":1,\"data\":{}}" );
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		for ( var call = 0; call < 20 && !journal.Replay( store, data, Noon ); call++ ) { }
		store.RefuseDelete = SuperuserJournal.Folder + "/000000000002.json";
		var applied = journal.Kept == 1 && Rank( store, data, journal, "admin" ) && Rank( store, data, journal, SuperuserRanks.PlayerGroup );
		var restarted = Load( store );
		var replayed = Replay( store, restarted );
		var user = restarted.Ranks.User( Player );
		Check( failures, "an undeletable file past a kept one doesn't undo a later rank", applied && replayed.Kept == 1
			&& store.Files( SuperuserJournal.Folder ).Count == 2 && (user is null || user.Groups().Count == 0) );
	}

	static bool Rank( SuperuserStore store, SuperuserData data, SuperuserJournal journal, string rank )
	{
		var change = SuperuserJournalChange.Rank( Player, rank );
		var ok = journal.Commit( store, change ) is null && change.Apply( data, Noon ) is null;
		for ( var call = 0; call < 20 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
		journal.Drain( store, Noon );
		return ok && !data.IsDirty;
	}

	static SuperuserJournalChange Ban( SuperuserData data, string id ) => SuperuserJournalChange.Record( data.Ledger.DraftRestriction( id,
		SuperuserModerationKind.Ban, Player, Admin, "cheating", "", SuperuserDuration.Parse( "1d" ), Noon ) );

	// The change in the journal with its intent at `time`, as a command left it before a crash
	static SuperuserJournal Journaled( SuperuserStore store, long time, SuperuserJournalChange change )
	{
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		journal.Begin( SuperuserAuditEntry.Create( "00000001", SuperuserAuditStage.Intent, time, Admin, "Hoar", "ban", "Ralph 1d", new List<string> { Player }, "", "" ) );
		if ( journal.Commit( store, change ) is not null ) throw new Exception( "The journal refused the change." );
		return journal;
	}

	static SuperuserJournal Replay( SuperuserStore store, SuperuserData data )
	{
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		for ( var call = 0; call < 20 && !journal.Replay( store, data, Noon ); call++ ) { }
		return journal;
	}

	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 50 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "JournalSafety: " + what );
	}
}

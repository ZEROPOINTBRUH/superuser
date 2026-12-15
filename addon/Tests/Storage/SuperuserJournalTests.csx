/// <summary>
/// A change in the journal survives a crash before the documents are saved: the next start replays it once (a second
/// replay changes nothing), a journal write that fails leaves nothing to replay, and files go once everything is saved.
/// </summary>
public static class SuperuserJournalTests
{
	const long Noon = 1796472000;
	const string Admin = "76561199000000001";
	const string Player = "76561199000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		journal.Begin( SuperuserAuditEntry.Create( "00000001", SuperuserAuditStage.Intent, Noon, Admin, "Hoar", "ban", "Ralph 1d", new List<string> { Player }, "", "" ) );
		var ban = SuperuserJournalChange.Record( data.Ledger.DraftRestriction( "000000b1", SuperuserModerationKind.Ban, Player, Admin, "cheating", "",
			SuperuserDuration.Parse( "1d" ), Noon ) );
		var rank = SuperuserJournalChange.Rank( Player, "moderator" );
		var written = journal.Commit( store, ban ) is null && ban.Apply( data, Noon ) is null && journal.Commit( store, rank ) is null && rank.Apply( data, Noon ) is null;

		// The process dies before any document is saved: the next start has only the journal
		var after = Replayed( store );
		Check( failures, "a journaled ban and rank survive a crash before the save", written && after.Ledger.Active( Player, SuperuserModerationKind.Ban, Noon ) is not null
			&& after.Ranks.User( Player ) is not null && after.Audit.Contains( "00000001", SuperuserAuditStage.Intent ) );
		var again = Replayed( store );
		Check( failures, "replaying twice changes nothing more", again.Ledger.Count == 1 && again.Ranks.Users().Count == 1 );

		store.RefusePrefix = SuperuserJournal.Folder;
		var lift = SuperuserJournalChange.Lift( data.Ledger, Player, SuperuserModerationKind.Ban, Admin, "appeal", Noon );
		var refused = journal.Commit( store, lift ) is not null;
		store.RefusePrefix = "";
		Check( failures, "a failed journal write leaves nothing to replay", refused && Replayed( store ).Ledger.Active( Player, SuperuserModerationKind.Ban, Noon ) is not null );

		for ( var call = 0; call < 20 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
		journal.Drain( store, Noon );
		Check( failures, "files go once everything is saved", !data.IsDirty && journal.Waiting == 0 && store.Files( SuperuserJournal.Folder ).Count == 0
			&& Load( store ).Ledger.Count == 1 );
		return failures;
	}

	static SuperuserData Replayed( SuperuserStore store )
	{
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		for ( var call = 0; call < 20 && !journal.Replay( store, data, Noon ); call++ ) { }
		return data;
	}

	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 50 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Journal: " + what );
	}
}

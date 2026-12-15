/// <summary>
/// Temporary ranks: kept through a crash and a save, ended exactly at their time back to the rank held before (a second
/// temporary rank returns to that same rank), never ended once replaced, and the groups they return to stay in use.
/// </summary>
public static class SuperuserTemporaryRankTests
{
	const long Noon = 1796472000;
	const string Ralph = "76561199000000002";
	const string Owner = "76561199000000009";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		var applied = Commit( store, journal, data, SuperuserJournalChange.Rank( Ralph, "moderator" ) )
			&& Commit( store, journal, data, SuperuserJournalChange.TemporaryRank( Ralph, "admin", Noon + 3600, SuperuserRankUser.ReturnTo( data.Ranks.User( Ralph ) ) ) );
		var later = Noon + 3600 + 1800;
		var again = SuperuserJournalChange.TemporaryRank( Ralph, "admin", later, SuperuserRankUser.ReturnTo( data.Ranks.User( Ralph ) ) );
		applied = applied && Commit( store, journal, data, again );

		// The process dies before the documents are saved: the journal alone brings it back
		var replayed = Replayed( store );
		var user = replayed.Ranks.User( Ralph );
		Check( failures, "a temporary rank survives a crash, returning to the rank before the first one", applied && user is not null
			&& user.Groups().SequenceEqual( new List<string> { "admin" } ) && user.Until == later && user.Restore().SequenceEqual( new List<string> { "moderator" } ) );

		for ( var call = 0; call < 40 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
		var saved = Load( store ).Ranks.User( Ralph );
		Check( failures, "a saved temporary rank loads back", saved is not null && saved.Until == later && saved.Restore().Count == 1 );

		Check( failures, "nothing ends a second early", data.Ranks.Ended( later - 1, 16 ).Count == 0 && data.Ranks.Ended( later, 16 ).Count == 1 );
		Check( failures, "a group a temporary rank returns to can't be deleted", data.Ranks.RemoveGroup( "moderator" ) is not null );
		var stale = SuperuserJournalChange.RankEnd( Ralph, Noon + 3600 );
		Check( failures, "the end of a replaced temporary rank changes nothing", stale.Check( data, later ) is not null
			&& stale.Apply( data, later ) is null && data.Ranks.User( Ralph ).Until == later );
		var ended = Commit( store, journal, data, SuperuserJournalChange.RankEnd( Ralph, later ) );
		var back = data.Ranks.User( Ralph );
		Check( failures, "at its end the player goes back to the rank before, for good", ended && back.Groups().SequenceEqual( new List<string> { "moderator" } )
			&& !back.IsTemporary && data.Ranks.Ended( later + 60, 16 ).Count == 0 );

		data.Owners.Add( Owner );
		Check( failures, "owners get no temporary rank", SuperuserJournalChange.TemporaryRank( Owner, "admin", later, new List<string>() ).Check( data, Noon ) is not null
			&& SuperuserJournalChange.TemporaryRank( Ralph, "owner", later, new List<string>() ).Check( data, Noon ) is not null );

		// Undo of a permanent rank given over a temporary one names the end and the return ranks itself
		var exact = Commit( store, journal, data, SuperuserJournalChange.TemporaryRank( Ralph, "admin", later + 600, new List<string> { "moderator" } ) )
			&& Commit( store, journal, data, SuperuserJournalChange.Rank( Ralph, "player" ) )
			&& Commit( store, journal, data, SuperuserJournalChange.TemporaryRank( Ralph, "admin", later + 600, new List<string> { "moderator" } ) );
		var undone = data.Ranks.User( Ralph );
		Check( failures, "a temporary rank put back keeps its end and return rank", exact && undone.Until == later + 600
			&& undone.Restore().SequenceEqual( new List<string> { "moderator" } ) );
		var promoted = Commit( store, journal, data, SuperuserJournalChange.Rank( Ralph, "owner" ) );
		Check( failures, "a new owner keeps no temporary rank", promoted && !data.Ranks.User( Ralph ).IsTemporary && data.Ranks.Ended( later + 3600, 16 ).Count == 0 );
		return failures;
	}

	static bool Commit( SuperuserStore store, SuperuserJournal journal, SuperuserData data, SuperuserJournalChange change )
		=> change.Check( data, Noon ) is null && journal.Commit( store, change ) is null && change.Apply( data, Noon ) is null;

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
		if ( !ok ) failures.Add( what );
	}
}

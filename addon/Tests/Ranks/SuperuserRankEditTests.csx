/// <summary>
/// Owners' rank edits: a definition that would break the ranks (a cycle) is refused and changes nothing, a journaled
/// edit replays once after a crash, and a group still in use can't be deleted.
/// </summary>
public static class SuperuserRankEditTests
{
	const long Noon = 1796472000;
	const string Player = "76561199000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var cycle = SuperuserRankEdit.Of( data.Ranks.Group( SuperuserRanks.PlayerGroup ) ).WithParents( new List<string> { "admin" } );
		var refused = SuperuserJournalChange.Edit( cycle ).Check( data, Noon );
		Check( failures, "a cycle is refused and the ranks stay as they were", refused is not null && data.Ranks.Group( SuperuserRanks.PlayerGroup ).Parents().Count == 0
			&& data.Ranks.Validate() is null );

		var journal = new SuperuserJournal();
		journal.Open( store, 1764950400 );
		var helper = SuperuserJournalChange.Edit( SuperuserRankEdit.Define( "helper", 5, new List<string> { SuperuserRanks.PlayerGroup }, new List<string>(), new List<string>() )
			.Allow( SuperuserPermissions.Warn ) );
		var grant = SuperuserJournalChange.Edit( SuperuserRankEdit.Grant( Player, SuperuserPermissions.Kick, SuperuserPermissionEffect.Deny ) );
		var written = helper.Check( data, Noon ) is null && journal.Commit( store, helper ) is null && helper.Apply( data, Noon ) is null
			&& journal.Commit( store, grant ) is null && grant.Apply( data, Noon ) is null;
		var after = Replayed( store );
		var group = after.Ranks.Group( "helper" );
		Check( failures, "a journaled group and direct deny survive a crash", written && group is not null && group.Immunity == 5
			&& group.Permissions.Effect( SuperuserPermissions.Warn ) == SuperuserPermissionEffect.Allow
			&& after.Ranks.User( Player ).Permissions.Effect( SuperuserPermissions.Kick ) == SuperuserPermissionEffect.Deny );
		Check( failures, "replaying twice changes nothing more", Replayed( store ).Ranks.Groups().Count == after.Ranks.Groups().Count );

		var rank = SuperuserJournalChange.Rank( Player, "helper" );
		rank.Apply( data, Noon );
		Check( failures, "a rank players still hold can't be deleted", SuperuserJournalChange.Edit( SuperuserRankEdit.Delete( "helper" ) ).Check( data, Noon ) is not null );
		return failures;
	}

	static SuperuserData Replayed( SuperuserStore store )
	{
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, 1764950400 );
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
		if ( !ok ) failures.Add( "RankEdit: " + what );
	}
}

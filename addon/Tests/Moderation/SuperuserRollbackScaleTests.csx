/// <summary>
/// A rollback at full size fits one frame's script budget: on a full history (5,000 records), a rogue's 500 bans are
/// previewed, planned again at confirmation, journaled, read back, applied and counted, as /rollback confirm does.
/// </summary>
public static class SuperuserRollbackScaleTests
{
	const string Owner = "76561199000000001";
	const string Rogue = "76561199000000002";
	const string Admin = "76561199000000003";
	const long Now = 1796000000;

	// The history, built without the live checks (fixture, not game code)
	public static SuperuserData Prepare()
	{
		var data = new SuperuserData();
		var steps = SuperuserModerationChanges.MaximumSteps;
		for ( var i = 0; i < SuperuserModerationLedger.MaximumRecords; i++ )
		{
			var rogue = i >= SuperuserModerationLedger.MaximumRecords - steps;
			var kind = rogue ? SuperuserModerationKind.Ban : SuperuserModerationKind.Note;
			var record = new SuperuserModerationRecord( i.ToString( "x8" ), kind, Player( i ), rogue ? Rogue : Admin, "Mass abuse", Now - 7200 + i, 0 );
			record.Classify( "", 0 );
			var problem = data.Ledger.Restore( record );
			if ( problem is not null ) throw new Exception( problem );
		}

		return data;
	}

	public static bool Step( SuperuserData data ) => true;

	public static List<string> Run( SuperuserData data )
	{
		var failures = new List<string>();
		var ledger = data.Ledger;
		var preview = SuperuserRollbackPlan.Make( ledger, "aa", Rogue, Owner, Now - 7200, Now );
		var newer = SuperuserRollbackPlan.Make( ledger, "ab", Rogue, Owner, Now - 7200, Now + 60 ).NewerThan( preview );
		var change = SuperuserJournalChange.Read( SuperuserJournalChange.Moderation( preview.Change() ).Write(), "test" );
		var applied = change.Apply( data, Now + 60 ) is null;
		var landed = SuperuserModerationChanges.Landed( preview.Change(), ledger );
		if ( preview.Count != SuperuserModerationChanges.MaximumSteps || newer != 0 || !applied || landed != preview.Count
			|| ledger.Active( Player( SuperuserModerationLedger.MaximumRecords - 1 ), SuperuserModerationKind.Ban, Now + 60 ) is not null )
			failures.Add( $"RollbackScale: {preview.Count} steps, {newer} newer, applied {applied}, {landed} landed" );
		return failures;
	}

	static string Player( int i ) => "765611991" + (10000000 + i);
}

/// <summary>
/// A full history keeps headroom from bans, prunes what nothing counts first, keeps a forever ladder through a
/// tally when a counted record has to go, and holds pruned records until the store confirms them archived.
/// </summary>
public static class SuperuserLedgerFullTests
{
	const string Admin = "76561199000000001";
	const long Now = 1796000000;

	public static SuperuserModerationLedger Prepare()
	{
		var ledger = new SuperuserModerationLedger();
		ledger.UseWindows( SuperuserDefaultPunishment.Create() );

		// Bob's expired 7d cheating ban, then warnings inside their expiry, then permanent bans
		var ban = new SuperuserModerationRecord( "00000000", SuperuserModerationKind.Ban, Player( 0 ), Admin, "Cheating", Now - 1000000, Now - 1000000 + 604800 );
		ban.Classify( "cheating", 0 );
		Require( ledger.Restore( ban ) );
		var bans = SuperuserModerationLedger.MaximumRecords - SuperuserModerationLedger.Headroom;
		for ( var i = 1; i < SuperuserModerationLedger.MaximumRecords; i++ )
		{
			var kind = i <= SuperuserModerationLedger.MaximumRecords - bans - 1 ? SuperuserModerationKind.Warn : SuperuserModerationKind.Ban;
			var record = new SuperuserModerationRecord( i.ToString( "x8" ), kind, Player( i ), Admin, "Reason", Now - 10000 + i, 0 );
			record.Classify( "", kind == SuperuserModerationKind.Warn ? 1 : 0 );
			Require( ledger.Restore( record ) );
		}

		return ledger;
	}

	public static bool Step( SuperuserModerationLedger ledger ) => true;

	public static List<string> Run( SuperuserModerationLedger ledger )
	{
		var failures = new List<string>();
		var settings = SuperuserDefaultPunishment.Create();
		var resolver = new SuperuserRankResolver( SuperuserDefaultRanks.Create(), new SuperuserOwners(), SuperuserPermissions.All(), false );
		var console = SuperuserRankResolver.Console;
		var refused = ledger.Restrict( "ffff0001", SuperuserModerationKind.Ban, Player( 9999 ), Admin, "Cheating", "", SuperuserDuration.Permanent(), Now );
		Check( failures, "bans stop at the headroom", refused == "4500 bans and gags are in force, the most the history keeps; lift some or let them expire." );
		Check( failures, "the ban counts before pruning", SuperuserPunishmentRules.FromTemplate( settings, "cheating", resolver, console, ledger, Player( 0 ), Now ).Offence == 2 );

		// Only counted records are inactive: the oldest goes, its offence kept as a tally
		Check( failures, "a note still fits", ledger.Log( "ffff0002", SuperuserModerationKind.Note, Player( 9998 ), Admin, "Watch him", "", 0, Now ) is null
			&& ledger.Count == SuperuserModerationLedger.MaximumRecords );
		Check( failures, "a pruned forever-template ban still counts",
			SuperuserPunishmentRules.FromTemplate( settings, "cheating", resolver, console, ledger, Player( 0 ), Now ).Reason == "2nd offence of 'Cheating': permanent ban." );

		// Now the note counts for nothing, so it goes before any warning
		Check( failures, "a warning still fits", ledger.Log( "ffff0003", SuperuserModerationKind.Warn, Player( 9997 ), Admin, "Rude", "", 1, Now + 1 ) is null );
		var pending = ledger.PendingPruned();
		Check( failures, "what nothing counts is pruned first", pending.Count == 2 && pending[0].Id == "00000000" && pending[1].Id == "ffff0002"
			&& ledger.WarningPoints( Player( 1 ), 0 ) == 1 );

		// The archive write failed: nothing is confirmed, the records stay waiting
		Check( failures, "pending records stay until confirmed", ledger.PendingPruned().Count == 2 && ledger.ConfirmArchived( 3 ) is not null );
		Check( failures, "confirmed records are forgotten", ledger.ConfirmArchived( 2 ) is null && ledger.PendingPruned().Count == 0 );
		return failures;
	}

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Require( string problem )
	{
		if ( problem is not null ) throw new Exception( problem );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "LedgerFull: " + what );
	}
}

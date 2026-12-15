/// <summary>What <see cref="SuperuserLoadAtCapTests"/> keeps between frames.</summary>
public sealed class SuperuserLoadAtCapState
{
	public SuperuserModerationLedger Ledger;
	public SuperuserReportBook Book;
	public SuperuserRanks Ranks;
	public List<SuperuserAuditEntry> Audit;
	public SuperuserEvasionIdentities Identities;
	public int Stage;
	public string Text = "";
	public SuperuserStepReader Reader;
	public List<string> Results = new List<string>();
}

/// <summary>
/// Every big file, full to its cap with worst-case text, is written in one frame and read back across frames, each
/// frame inside s&amp;box's 10M instructions. Guards the load that would otherwise fail on a busy server.
/// </summary>
public static class SuperuserLoadAtCapTests
{
	public const int StepBudget = 4000000;
	const int Kinds = 5;
	const long Noon = 1796472000;

	public static SuperuserLoadAtCapState Prepare()
	{
		var cap = new SuperuserLoadAtCapState();
		var reason = new string( 'Ж', SuperuserModerationRecord.MaximumReasonLength );
		// Lifted bans with the longest template and reasons, plus every tally: the largest moderation file
		var template = "t" + new string( 'x', SuperuserKey.MaximumLength - 1 );
		cap.Ledger = new SuperuserModerationLedger();
		for ( var i = 0; i < SuperuserModerationLedger.MaximumRecords; i++ )
		{
			var ban = new SuperuserModerationRecord( i.ToString( "x8" ) + "-0000-0000-0000-000000000000", SuperuserModerationKind.Ban, Player( i ), Player( 0 ), reason,
				1796000000 + i, SuperuserUtc.MaximumSeconds );
			ban.Classify( template, 0 );
			ban.Revoke( Player( 1 ), reason, 1796000000 + i );
			Require( cap.Ledger.Restore( ban ) );
		}

		for ( var i = 0; i < SuperuserModerationLedger.MaximumTallies; i++ )
			Require( cap.Ledger.RestoreTally( new SuperuserModerationTally( "f0000000-" + i.ToString( "x8" ), Player( i ), template, SuperuserModerationRecord.MaximumPoints, 1796000000 + i ) ) );

		cap.Book = new SuperuserReportBook();
		for ( var i = 0; i < SuperuserReportBook.MaximumReports; i++ )
			Require( cap.Book.File( i.ToString( "x8" ), Player( i + 1 ), Player( 0 ), reason, 1796000000 + i ) );

		cap.Ranks = SuperuserDefaultRanks.Create();
		for ( var g = 3; g < SuperuserRanks.MaximumGroups; g++ )
		{
			var group = new SuperuserGroup( "group" + g, g % 99 ).Inherit( SuperuserRanks.PlayerGroup );
			for ( var k = 0; k < SuperuserPermissionEntries.MaximumEntries; k++ ) group.Allow( "module" + g + ".permission.number" + k );
			cap.Ranks.AddGroup( group );
		}

		for ( var i = 0; i < SuperuserRanks.MaximumUsers; i++ )
		{
			var user = new SuperuserRankUser( Player( i ) ).Join( "admin" ).Join( "group" + (3 + i % (SuperuserRanks.MaximumGroups - 3)) );
			user.Permissions.Set( SuperuserPermissions.Ban, SuperuserPermissionEffect.Deny );
			cap.Ranks.AddUser( user );
		}

		cap.Audit = new List<SuperuserAuditEntry>();
		var arguments = new string( 'Ж', SuperuserAuditEntry.MaximumArgumentsLength );
		var name = new string( 'Ж', SuperuserAuditEntry.MaximumNameLength );
		for ( var i = 0; i < SuperuserAuditFormat.MaximumEntriesPerFile; i++ )
			cap.Audit.Add( SuperuserAuditEntry.Create( i.ToString( "x8" ), SuperuserAuditStage.Outcome, Noon + i, Player( 0 ), name, "admin.players.ban",
				arguments, new List<string> { Player( i ), Player( i + 1 ) }, "success", reason ) );
		cap.Identities = new SuperuserEvasionIdentities( SuperuserNetworkHash.NewRandom() );
		for ( var i = 0; i < SuperuserEvasionIdentities.MaximumAccounts; i++ ) Require( cap.Identities.Restore( SuperuserEvasionAtCapTests.Full( i ) ) );
		return cap;
	}

	/// <summary>Per kind: write (one frame), parse (one frame), then read step by step; last, a resolver over the full ranks (one frame).</summary>
	public static bool Step( SuperuserLoadAtCapState cap )
	{
		var kind = cap.Stage / 3;
		var phase = cap.Stage % 3;
		if ( kind > Kinds ) return true;
		if ( kind == Kinds ) cap.Results.Add( Resolve( cap ) );
		else if ( phase == 0 ) cap.Text = Write( cap, kind );
		else if ( phase == 1 ) cap.Reader = Reader( cap, kind );
		else if ( !cap.Reader.Step() ) return false;
		else cap.Results.Add( cap.Reader.Error ?? Count( cap, kind ) );
		cap.Stage += kind == Kinds ? 3 : 1;
		return false;
	}

	public static List<string> Run( SuperuserLoadAtCapState cap )
	{
		var failures = new List<string>();
		var expected = new List<string> { "moderation 5000 5000 tallies", "reports 1000", "ranks 4000 players", "audit 1000", "identities 2000", "resolver ready" };
		for ( var i = 0; i < expected.Count; i++ )
			if ( i >= cap.Results.Count || cap.Results[i] != expected[i] ) failures.Add( $"LoadAtCap: expected {expected[i]}, got {(i < cap.Results.Count ? cap.Results[i] : "nothing")}" );
		return failures;
	}

	// The resolver copies the ranks when it is made: that copy at the cap must fit a frame too
	static string Resolve( SuperuserLoadAtCapState cap )
	{
		var resolver = new SuperuserRankResolver( cap.Ranks, new SuperuserOwners(), SuperuserPermissions.All(), false );
		return resolver.Explain( "76561199010000001", SuperuserPermissions.Kick ).IsAllowed ? "resolver ready" : "resolver denied an admin";
	}

	static string Write( SuperuserLoadAtCapState cap, int kind )
	{
		if ( kind == 0 ) return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserModerationFormat.Kind, 2, 1, SuperuserModerationFormat.WriteSingle( cap.Ledger ) ) );
		if ( kind == 1 ) return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserReportsFormat.Kind, 1, 1, SuperuserReportsFormat.Write( cap.Book ) ) );
		if ( kind == 2 ) return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserRanksFormat.Kind, 1, 1, SuperuserRanksFormat.WriteSingle( cap.Ranks ) ) );
		if ( kind == 3 ) return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserAuditFormat.Kind, 1, 1, SuperuserAuditFormat.Write( "2026-12-05", cap.Audit ) ) );
		return SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserEvasionIdentitiesFormat.Kind, 1, 1, SuperuserEvasionIdentitiesFormat.WriteSingle( cap.Identities ) ) );
	}

	static SuperuserStepReader Reader( SuperuserLoadAtCapState cap, int kind )
	{
		if ( kind == 0 ) return new SuperuserModerationReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema ).Document.Data );
		if ( kind == 1 ) return new SuperuserReportsReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserReportsFormat.Kind, 1 ).Document.Data );
		if ( kind == 2 ) return new SuperuserRanksReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserRanksFormat.Kind, 1 ).Document.Data );
		if ( kind == 3 ) return new SuperuserAuditReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserAuditFormat.Kind, 1 ).Document.Data, "2026-12-05" );
		return new SuperuserEvasionIdentitiesReader( SuperuserDocumentFormat.Read( cap.Text, SuperuserEvasionIdentitiesFormat.Kind, 1 ).Document.Data );
	}

	static string Count( SuperuserLoadAtCapState cap, int kind )
	{
		if ( kind == 0 ) return "moderation " + (cap.Reader as SuperuserModerationReader).Ledger.Count + " " + (cap.Reader as SuperuserModerationReader).Ledger.Tallies().Count + " tallies";
		if ( kind == 1 ) return "reports " + (cap.Reader as SuperuserReportsReader).Book.Count;
		if ( kind == 2 ) return "ranks " + (cap.Reader as SuperuserRanksReader).Ranks.Users().Count + " players";
		if ( kind == 4 ) return "identities " + (cap.Reader as SuperuserEvasionIdentitiesReader).Identities.Count;
		var audit = cap.Reader as SuperuserAuditReader;
		return audit.Skipped == 0 ? "audit " + audit.Entries.Count : audit.Problems[0];
	}

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Require( string problem )
	{
		if ( problem is not null ) throw new Exception( problem );
	}
}

/// <summary>Ban-evasion menu projection: linked accounts priority, dismissal filtering, permission gating, signal labels, and zero raw IP/hash exposure.</summary>
public static class SuperuserEvasionMenuTests
{
	const string Salt = "0123456789abcdef0123456789abcdef";
	const string Player = "76561199000000001";
	const string StaffAlt = "76561199000000002";
	const string Lender = "76561199000000003";
	const string TokenAlt = "76561199000000004";
	const string IpAlt = "76561199000000005";
	const string SubnetAlt = "76561199000000006";
	const string DismissedAlt = "76561199000000007";
	const string FlaggedAlt = "76561199000000008";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var tokenHash = SuperuserNetworkHash.Hash( Salt, "deadbeefdeadbeefdeadbeefdeadbeef" );
		var ipHash = SuperuserNetworkHash.Hash( Salt, "203.0.113.42" );
		var subnetHash = SuperuserNetworkHash.Hash( Salt, "203.0.113.0/24" );
		var identities = Seed( tokenHash, ipHash, subnetHash );
		var evidence = new List<SuperuserEvasionEvidence>
		{
			new SuperuserEvasionEvidence( SuperuserEvasionSignal.LinkedAlt, 90, $"Linked to banned {FlaggedAlt} by staff or an earlier match." ),
			new SuperuserEvasionEvidence( SuperuserEvasionSignal.IpAddress, 40, $"Same IP address (hashed) as banned {FlaggedAlt}." ),
		};
		var result = new SuperuserEvasionResult( 130, SuperuserEvasionTier.Action, SuperuserEvasionAction.FlagOnly, FlaggedAlt, evidence, "Score 130" );
		CheckLinked( failures, identities, result, tokenHash, ipHash, subnetHash );
		CheckGatesAndEvidence( failures, result );
		CheckReverseDismissAndNoneTier( failures, identities, evidence );
		return failures;
	}

	static SuperuserEvasionIdentities Seed( string tokenHash, string ipHash, string subnetHash )
	{
		var identities = new SuperuserEvasionIdentities( Salt );
		var me = identities.Seen( Player, 1000 );
		me.AddFamilyOwner( Lender );
		me.AddToken( tokenHash );
		me.AddIp( ipHash );
		me.AddSubnet( subnetHash );
		me.AddLink( StaffAlt );
		me.Dismiss( DismissedAlt );
		var staffAlt = identities.Seen( StaffAlt, 1000 );
		staffAlt.AddLink( Player );
		staffAlt.AddSubnet( subnetHash );
		var tokenPeer = identities.Seen( TokenAlt, 1000 );
		tokenPeer.AddToken( tokenHash );
		tokenPeer.AddIp( ipHash );
		var ipPeer = identities.Seen( IpAlt, 1000 );
		ipPeer.AddIp( ipHash );
		ipPeer.AddSubnet( subnetHash );
		identities.Seen( SubnetAlt, 1000 ).AddSubnet( subnetHash );
		var dismissedPeer = identities.Seen( DismissedAlt, 1000 );
		dismissedPeer.AddToken( tokenHash );
		dismissedPeer.AddIp( ipHash );
		return identities;
	}

	static void CheckLinked( List<string> failures, SuperuserEvasionIdentities identities, SuperuserEvasionResult result,
		string tokenHash, string ipHash, string subnetHash )
	{
		var linked = SuperuserEvasionMenu.Linked( identities, result, Player );
		Check( failures, "returns 6 linked accounts in priority order", linked.Count == 6
			&& linked[0].SteamId == StaffAlt && linked[0].Why == "Linked by staff"
			&& linked[1].SteamId == Lender && linked[1].Why == "Family-share owner"
			&& linked[2].SteamId == TokenAlt && linked[2].Why == "Same client token"
			&& linked[3].SteamId == IpAlt && linked[3].Why == "Same IP address"
			&& linked[4].SteamId == FlaggedAlt && linked[4].Why == "Flagged match (score 130)"
			&& linked[5].SteamId == SubnetAlt && linked[5].Why == "Same network" );
		var safe = true;
		for ( var i = 0; i < linked.Count; i++ )
		{
			var why = linked[i].Why;
			if ( linked[i].SteamId == Player || linked[i].SteamId == DismissedAlt ) safe = false;
			if ( why.Contains( tokenHash ) || why.Contains( ipHash ) || why.Contains( subnetHash ) || why.Contains( "203.0.113" ) ) safe = false;
		}
		Check( failures, "excludes self and dismissed, never leaks raw IP or hashes", safe );
		Check( failures, "family owner resolves to newest lender", SuperuserEvasionMenu.FamilyOwner( identities, Player ) == Lender );
	}

	static void CheckGatesAndEvidence( List<string> failures, SuperuserEvasionResult result )
	{
		Check( failures, "permission gate hides count and score when denied",
			SuperuserEvasionMenu.VisibleCount( false, 6 ) == -1
			&& SuperuserEvasionMenu.VisibleScore( false, result ) == -1
			&& SuperuserEvasionMenu.VisibleCount( true, 6 ) == 6
			&& SuperuserEvasionMenu.VisibleScore( true, result ) == 130
			&& SuperuserEvasionMenu.VisibleScore( true, null ) == -1 );
		var rows = SuperuserEvasionMenu.Evidence( result );
		Check( failures, "evidence projection preserves rows", rows.Count == 2 && rows[0].Points == 90 && rows[1].Points == 40 );
		Check( failures, "empty evidence for null result", SuperuserEvasionMenu.Evidence( null ).Count == 0 );
		Check( failures, "signal titles cover signals", SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.LinkedAlt ) == "Linked account"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.FamilyShareOwner ) == "Family-share owner"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.ClientToken ) == "Same client token"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.IpAddress ) == "Same IP address"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.Subnet ) == "Same network"
			&& SuperuserEvasionMenu.SignalTitle( SuperuserEvasionSignal.NameSimilar ) == "Similar name" );
	}

	static void CheckReverseDismissAndNoneTier( List<string> failures, SuperuserEvasionIdentities identities, List<SuperuserEvasionEvidence> evidence )
	{
		var quiet = new SuperuserEvasionResult( 15, SuperuserEvasionTier.None, SuperuserEvasionAction.FlagOnly, FlaggedAlt, evidence, "Below alert" );
		var quietLinked = SuperuserEvasionMenu.Linked( identities, quiet, Player );
		var hasQuietFlag = false;
		for ( var i = 0; i < quietLinked.Count; i++ )
			if ( quietLinked[i].SteamId == FlaggedAlt ) hasQuietFlag = true;
		Check( failures, "None tier result does not add flagged match", !hasQuietFlag );
		identities.Seen( Lender, 1000 ).Dismiss( Player );
		identities.Seen( FlaggedAlt, 1000 ).Dismiss( Player );
		var alert = new SuperuserEvasionResult( 90, SuperuserEvasionTier.Review, SuperuserEvasionAction.FlagOnly, FlaggedAlt, evidence, "Review" );
		var after = SuperuserEvasionMenu.Linked( identities, alert, Player );
		var hidden = true;
		for ( var i = 0; i < after.Count; i++ )
			if ( after[i].SteamId == Lender || after[i].SteamId == FlaggedAlt ) hidden = false;
		Check( failures, "one-sided reverse dismissal hides family owner and flagged match", hidden );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "EvasionMenu: " + what );
	}
}

/// <summary>
/// Recently disconnected players: newest first, bounded, gone once back, nameable by offline actions only (and never
/// guessed when an online player shares the name). Returning offenders: a ban that ended or was lifted within the
/// window, active warning points, recent kicks; nothing for a clean player or one whose ban is still running.
/// </summary>
public static class SuperuserJoinAlertTests
{
	const string Ralph = "76561199000000011";
	const string Lisa = "76561199000000012";
	const string Mod = "76561199000000002";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var departures = new SuperuserDepartures();
		for ( var i = 0; i < SuperuserDepartures.MaximumKept + 5; i++ )
		{
			departures.Arrived( "c" + i, "7656119900000" + (1000 + i), "Player" + i );
			departures.Left( "c" + i, Now + i, false );
		}

		departures.Arrived( "r1", Ralph, "Ralph" );
		departures.Left( "r1", Now + 500, false );
		Check( failures, "the list keeps the newest, bounded", departures.Count == SuperuserDepartures.MaximumKept && departures.SteamId( 0 ) == Ralph
			&& departures.NameOf( "76561199000001000" ) is null );
		departures.Arrived( "r2", Ralph, "Ralph" );
		Check( failures, "a player who joins again leaves the list", departures.NameOf( Ralph ) is null && departures.Connected( "r2" ) == Ralph );
		departures.Left( "r2", Now + 600, false );

		var warn = Command( SuperuserTargetPolicy.PunitiveAnyPlayer );
		var kick = Command( SuperuserTargetPolicy.PunitiveOnlinePlayer );
		var players = new List<SuperuserPlayerCandidate> { new SuperuserPlayerCandidate( Lisa, "Lisa" ) };
		players.AddRange( departures.Candidates( false ) );
		var offline = SuperuserArgumentParser.Parse( warn, new List<string> { "ralph" }, players );
		Check( failures, "an offline action names a departed player", offline.Error is null && offline.Arguments.Player( "target" ) == Ralph );
		Check( failures, "an online-only action doesn't", SuperuserArgumentParser.Parse( kick, new List<string> { "Ralph" }, players ).Error is not null );
		players.Add( new SuperuserPlayerCandidate( "76561199000000013", "Ralph" ) );
		var twice = SuperuserArgumentParser.Parse( warn, new List<string> { "Ralph" }, players );
		Check( failures, "a name both an online and a departed player have is never guessed", twice.Error is not null && twice.PlayerChoices.Count == 2 );

		var staff = new SuperuserDepartures();
		staff.Arrived( "v1", Mod, "Hidden" );
		staff.Left( "v1", Now, true );
		Check( failures, "a player who left vanished is listed and nameable only for those who may find them",
			staff.Candidates( false ).Count == 0 && staff.Candidates( true ).Count == 1 && staff.Page( 0, Now, false ).Count == 1
			&& staff.Page( 0, Now, true ).Count == 2 );

		var policy = SuperuserDefaultPunishment.Create().Warnings;
		var ledger = new SuperuserModerationLedger();
		ledger.Restrict( "a0000001", SuperuserModerationKind.Ban, Ralph, Mod, "Cheating", "", SuperuserDuration.Parse( "7d" ), Now - 9 * Day );
		ledger.Log( "a0000002", SuperuserModerationKind.Warn, Ralph, Mod, "Spam", "", 2, Now - Day );
		ledger.Log( "a0000003", SuperuserModerationKind.Kick, Ralph, Mod, "Afk", "", 0, Now - 3 * Day );
		ledger.Restrict( "a0000004", SuperuserModerationKind.Ban, Lisa, Mod, "Griefing", "", SuperuserDuration.Parse( "30d" ), Now - Day );
		var reasons = SuperuserReturningOffender.Reasons( ledger, policy, Ralph, Now, 30 );
		Check( failures, "an ended ban, warning points and kicks are reported", reasons.Count == 3 && reasons[0] == "Ban for 'Cheating' ended 2d ago."
			&& reasons[1] == "2 active warning points." && reasons[2] == "Kicked once in the last 30 days." );
		Check( failures, "an older ban and kick fall outside the window", SuperuserReturningOffender.Reasons( ledger, policy, Ralph, Now, 1 ).Count == 1 );
		ledger.Lift( Lisa, SuperuserModerationKind.Ban, Mod, "Appeal", Now - 3600 );
		Check( failures, "a lifted ban says so", SuperuserReturningOffender.Reasons( ledger, policy, Lisa, Now, 30 )[0] == "Ban for 'Griefing' was lifted 1h ago." );
		Check( failures, "a clean player has none", SuperuserReturningOffender.Reasons( ledger, policy, Mod, Now, 30 ).Count == 0 );

		// Ban-evasion findings are only for those who may review ban evasion
		var alert = new SuperuserJoinAlert( Ralph, "Ralph", Now );
		alert.Add( "1 active warning point.", "admin.players.history" );
		alert.Add( "Linked by staff to 76561199000000005, a banned account.", "admin.evasion.review" );
		alert.Add( "Ban evasion: Score 105: likely evading the ban on 76561199000000005.", "admin.evasion.review" );
		var historyOnly = alert.For( new HashSet<string> { "admin.players.history" } );
		var both = alert.For( new HashSet<string> { "admin.players.history", "admin.evasion.review" } );
		Check( failures, "a history-only reader sees no ban-evasion line", historyOnly is not null && historyOnly.Count == 1
			&& historyOnly.Line( 0 ) == "1 active warning point." && both.Count == 3 );
		var evasionOnly = new SuperuserJoinAlert( Lisa, "Lisa", Now );
		evasionOnly.Add( "Ban evasion: Score 90.", "admin.evasion.review" );
		Check( failures, "an alert with no line a reader may see is left out", evasionOnly.For( new HashSet<string> { "admin.players.history" } ) is null );
		Check( failures, "control characters in a line become spaces", alert.Add( "CAnticheat:\n3 flags", "admin.players.history" ) && alert.Line( 3 ) == "CAnticheat: 3 flags" );
		return failures;
	}

	static SuperuserCommandDescriptor Command( SuperuserTargetPolicy policy )
		=> new SuperuserCommandDescriptor( "act", "admin.players.warn", "Test.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who.", policy ) );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( what );
	}
}

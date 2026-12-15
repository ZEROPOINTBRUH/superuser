/// <summary>What a flag does: strike thresholds, actions a check can't take, dry run, and strikes wearing off.</summary>
public static class CAnticheatDecisionTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var plain = CAnticheatActions.Decide( "", "block", CAnticheatActions.All, 1, 5, 10, false );
		Check( failures, "the default action applies and is enforced", plain.Action == "block" && plain.Enforced );
		var kick = CAnticheatActions.Decide( "block", "log", CAnticheatActions.All, 5, 5, 10, false );
		Check( failures, "a blocking flag reaching the kick threshold kicks", kick.Action == "kick" && kick.Why.Contains( "kick threshold" ) );
		var logged = CAnticheatActions.Decide( "log", "log", CAnticheatActions.All, 50, 5, 10, false );
		Check( failures, "a log-only flag never escalates, whatever the strikes", logged.Action == "log" && !logged.Enforced );
		Check( failures, "only flags that act add strikes, never in a dry run", !CAnticheatActions.Counts( "", "log", CAnticheatActions.All, false )
			&& CAnticheatActions.Counts( "", "block", CAnticheatActions.All, false ) && !CAnticheatActions.Counts( "block", "log", CAnticheatActions.All, true )
			&& !CAnticheatActions.Counts( "block", "log", "log,kick,ban", false ) );
		var ban = CAnticheatActions.Decide( "kick", "log", CAnticheatActions.All, 12, 5, 10, false );
		Check( failures, "reaching the ban threshold bans", ban.Action == "ban" );
		var off = CAnticheatActions.Decide( "log", "log", CAnticheatActions.All, 99, 0, 0, false );
		Check( failures, "thresholds at 0 never escalate", off.Action == "log" && !off.Enforced );
		var names = CAnticheatActions.Decide( "block", "log", "log,kick,ban", 1, 0, 0, false );
		Check( failures, "an action the check can't take falls to the one below", names.Action == "log" );
		var dry = CAnticheatActions.Decide( "ban", "log", CAnticheatActions.All, 1, 0, 0, true );
		Check( failures, "a dry run enforces nothing and says what it would do", !dry.Enforced && dry.Outcome() == "would ban (dry run)" );

		var strikes = new CAnticheatStrikes();
		strikes.Add( "1", 3, 0, 10 );
		Check( failures, "strikes wear off one per decay period", Near( strikes.Current( "1", 1200, 10 ), 1 ) );
		Check( failures, "added strikes count on top of what is left", Near( strikes.Add( "1", 2, 1200, 10 ), 3 ) );
		Check( failures, "strikes never go below zero", strikes.Current( "1", 100000, 10 ) == 0 );
		Check( failures, "no decay keeps strikes", Near( strikes.Current( "1", 100000, 0 ), 3 ) );
		return failures;
	}

	static bool Near( double a, double b ) => Math.Abs( a - b ) < 0.0001;

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatDecision: " + what );
	}
}

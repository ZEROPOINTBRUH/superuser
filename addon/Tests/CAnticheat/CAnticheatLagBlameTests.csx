/// <summary>Lag blame: a flag is laggy only when the player's own ping spiked just before it.</summary>
public static class CAnticheatLagBlameTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var blame = new CAnticheatLagBlame();
		// Non-positive ping on join is ignored so it never pins the 2-minute baseline to 0
		blame.Sample( "steady", 0, 0, 150 );
		blame.Sample( "steady", 1, -10, 150 );
		Check( failures, "non-positive ping readings are ignored", blame.Baseline( "steady" ) == 0 );
		for ( int t = 2; t < 10; t++ ) blame.Sample( "steady", t, 160, 150 );
		Check( failures, "steady 160 ms player after initial 0 ms ping is not flagged as laggy", blame.Baseline( "steady" ) == 160 && !blame.Flagged( "steady", 10, 5 ) );

		for ( int t = 0; t < 10; t++ ) blame.Sample( "p", t, 60, 150 );
		Check( failures, "a flag on a steady connection isn't laggy", !blame.Flagged( "p", 10, 5 ) );
		blame.Sample( "p", 11, 400, 150 );
		Check( failures, "a flag soon after a ping spike is laggy", blame.Flagged( "p", 13, 5 ) );
		Check( failures, "a flag long after the spike isn't", !blame.Flagged( "p", 30, 5 ) );
		blame.Sample( "p", 40, 260, 150 );
		Check( failures, "a smaller spike over the best counts too", blame.Flagged( "p", 41, 5 ) );
		Check( failures, "flags and laggy ones are counted", blame.Flags( "p", 41 ) == 4 && blame.Laggy( "p", 41 ) == 2 );
		Check( failures, "the best ping and the worst spike are kept", blame.Baseline( "p" ) == 60 && blame.Peak( "p" ) == 400 );
		Check( failures, "flags older than the window drop out", blame.Flags( "p", 41 + CAnticheatLagBlame.Window ) == 1 );
		// Spikes older than Window drop out of Peak on later samples
		blame.Sample( "p", 41 + CAnticheatLagBlame.Window, 60, 150 );
		Check( failures, "spikes older than the window drop out of Peak", blame.Peak( "p" ) == 0 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatLagBlame: " + what );
	}
}

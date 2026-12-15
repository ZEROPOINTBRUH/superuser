/// <summary>Automatic flag screenshot rate limits: per-player cooldown, global burst cap and bounded player tracking.</summary>
public static class CAnticheatScreenshotLimiterTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var limiter = new CAnticheatScreenshotLimiter();

		Check( failures, "empty player is refused", !limiter.CanTake( "", 100, 60 ) && !limiter.CanTake( null, 100, 60 ) );
		Check( failures, "first player allowed", limiter.CanTake( "76561198000000001", 100, 60 ) );
		limiter.Record( "76561198000000001", 100, 60 );
		Check( failures, "same player blocked within cooldown", !limiter.CanTake( "76561198000000001", 159.9, 60 ) );
		Check( failures, "other player allowed while first is on cooldown", limiter.CanTake( "76561198000000002", 110, 60 ) );

		// Fill global window across distinct players
		limiter.Record( "76561198000000002", 110, 60 );
		limiter.Record( "76561198000000003", 120, 60 );
		limiter.Record( "76561198000000004", 130, 60 );
		Check( failures, "global cap blocks 5th distinct player within 60 s", limiter.GlobalCount( 135 ) == 4 && !limiter.CanTake( "76561198000000005", 135, 60 ) );

		// At t = 160, the t = 100 entry leaves both global window and player 1's cooldown
		Check( failures, "global cap and player cooldown reopen at window edge", limiter.GlobalCount( 160 ) == 3
			&& limiter.CanTake( "76561198000000005", 160, 60 ) && limiter.CanTake( "76561198000000001", 160, 60 ) );
		Check( failures, "player 2 still on cooldown at t = 160", !limiter.CanTake( "76561198000000002", 160, 60 ) );
		Check( failures, "CanTake spends nothing", limiter.GlobalCount( 160 ) == 3 );

		// Bounded player table: churning past MostPlayers evicts expired/oldest without exceeding MostPlayers
		var churn = new CAnticheatScreenshotLimiter();
		for ( int i = 0; i < CAnticheatScreenshotLimiter.MostPlayers + 25; i++ )
			churn.Record( "7656119800000" + (1000 + i), i * 100.0, 60 );
		Check( failures, "tracked player table stays bounded", churn.TrackedPlayers <= CAnticheatScreenshotLimiter.MostPlayers );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatScreenshotLimiter: " + what );
	}
}

/// <summary>
/// The aim rules on made-up views: where a hit lies against the view, a jump there and back against a hand's flick,
/// the shapes of flicks, and fires handed out once. A wrong answer here flags honest players.
/// </summary>
public static class CAnticheatAimRulesTests
{
	const double Step = 1.0 / 30.0;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Angles( failures );
		Silent( failures );
		SnapBack( failures );
		Flicks( failures );
		Reactions( failures );
		Cursor( failures );
		TickHealth( failures );
		Recovery( failures );
		return failures;
	}

	static void Angles( List<string> failures )
	{
		Check( failures, "a quarter turn is 90°", Near( CAnticheatAim.Between( 0, 0, 0, 90 ), 90, 0.001 ) );
		Check( failures, "pitch down is positive", CAnticheatAim.PitchOf( 1, 0, -1 ) > 44.9 && CAnticheatAim.PitchOf( 1, 0, -1 ) < 45.1 );
		Check( failures, "a view the eyes swept across is 0° from the sweep", CAnticheatAim.ToTurn( 0, 10, 0, 0, 0, 20 ) < 0.001 );
		Check( failures, "a view past the sweep is as far as its end", Near( CAnticheatAim.ToTurn( 0, 30, 0, 0, 0, 20 ), 10, 0.01 ) );
		Check( failures, "a view on a body ahead meets it", CAnticheatAim.Beside( 0, 0, 64, 0, 0, 500, 0, 0, 16, 72 ) == 0 );
		var beside = CAnticheatAim.Beside( 0, 0, 64, 0, 10, 500, 0, 0, 16, 72 );
		Check( failures, "a view 10° beside a body misses it by 10° less its half width", Near( beside, 10 - Math.Asin( 16.0 / 500 ) * 180 / Math.PI, 0.2 ) );
		Check( failures, "a body behind the eye is never on the view", CAnticheatAim.Beside( 0, 0, 64, 0, 0, -500, 0, 0, 16, 72 ) == 180 );
	}

	static void Silent( List<string> failures )
	{
		var path = Path( new double[] { 0, 2, 4, 6, 8, 10 } );
		Check( failures, "a hit where the view swept is no gap", path.Gap( 0, 5 ) < 0.01 );
		Check( failures, "a hit 25° off the whole path is a 25° gap", Near( path.Gap( 0, 35 ), 25, 0.01 ) );
	}

	static void SnapBack( List<string> failures )
	{
		// The view sits at 0, is at 20° for one update (the shot), then at 0 again
		var spike = Path( new double[] { 0, 0, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0 } );
		Check( failures, "a one-update jump onto the shot and back is found", Near( spike.SnapBack( 0, 20, 3, 2, 5, 0.08 ), 20, 0.01 ) );
		// A hand turning 20° out and back over 0.3 s
		var hand = Path( new double[] { 0, 0, 0, 3, 8, 14, 19, 20, 19, 14, 8, 3, 0, 0 } );
		Check( failures, "a hand turning there and back over 0.3 s isn't a jump", hand.SnapBack( 0, 20, 3, 2, 5, 0.08 ) == 0 );
		var turn = Path( new double[] { 0, 10, 20, 30, 40, 50, 60, 70, 80 } );
		Check( failures, "a fast turn one way isn't a jump", turn.SnapBack( 0, 40, 1, 2, 5, 0.08 ) == 0 );
		Check( failures, "a shot away from the jump isn't counted", spike.SnapBack( 0, 40, 3, 2, 5, 0.08 ) == 0 );
	}

	static void Flicks( List<string> failures )
	{
		var flick = new CAnticheatAimFlick();
		var snap = Path( new double[] { 0, 0, 0, 0, 40, 40, 40 } );
		flick.Measure( snap, 6, 60, 0.12 );
		Check( failures, "a 40° jump in one update is a snap of one step", flick.Found && flick.Steps == 1 && Near( flick.Degrees, 40, 0.01 ) );
		// A hand: speeds up then slows down (minimum jerk), 30° over 8 updates
		var hand = new double[12];
		for ( int i = 0; i < 12; i++ )
		{
			var s = Math.Clamp( (i - 2) / 8.0, 0, 1 );
			hand[i] = 30 * (10 * Math.Pow( s, 3 ) - 15 * Math.Pow( s, 4 ) + 6 * Math.Pow( s, 5 ));
		}

		flick.Measure( Path( hand ), 11, 60, 0.12 );
		Check( failures, "a hand's flick changes speed and isn't fastest first", flick.Found && flick.SpeedSpread > 0.3 && !flick.FastestFirst );
		flick.Measure( Path( new double[] { 0, 0, 5, 10, 15, 20, 25, 30, 30, 30 } ), 9, 60, 0.12 );
		Check( failures, "a flick at one speed has no speed spread", flick.Found && flick.Steps == 6 && flick.SpeedSpread < 0.01 );
		var closing = new double[12];
		var at = 0.0;
		for ( int i = 0; i < 12; i++ )
		{
			if ( i >= 2 ) at += (40 - at) * 0.4;
			closing[i] = at;
		}

		// The shot when the gap is under a degree (8 updates in)
		flick.Measure( Path( closing ), 10, 60, 0.12 );
		Check( failures, "closing 40% of the gap each update is fastest first at a ratio of 0.6", flick.Found && flick.FastestFirst && Near( flick.Ratio, 0.6, 0.01 ) && flick.RatioSpread < 0.01 );

		// Resampled so the first update holds only a third of the first step: still closing at 0.6
		var partial = new double[12];
		at = 0.0;
		for ( int i = 0; i < 12; i++ )
		{
			if ( i == 2 ) at = 16 / 3.0;
			else if ( i > 2 ) at += 16 * Math.Pow( 0.6, i - 2 );
			partial[i] = at;
		}

		flick.Measure( Path( partial ), 10, 60, 0.12 );
		Check( failures, "a partial first step doesn't hide a gap-closing flick", flick.Found && flick.FastestFirst && Near( flick.Ratio, 0.6, 0.01 ) && flick.RatioSpread < 0.01 );

		// Shot once the gap is under 0.4° (12 updates in): the tail under 60°/s lasts longer than 0.12 s
		var tail = new double[16];
		at = 0.0;
		for ( int i = 0; i < 16; i++ )
		{
			if ( i >= 2 ) at += (40 - at) * 0.4;
			tail[i] = at;
		}

		flick.Measure( Path( tail ), 15, 60, 0.12 );
		Check( failures, "a closing tail outlasts the snap settle", !flick.Found );
		flick.Measure( Path( tail ), 15, 60, 0.3 );
		Check( failures, "the closing settle reaches past the tail", flick.Found && flick.FastestFirst && Near( flick.Ratio, 0.6, 0.01 ) );
	}

	static void Reactions( List<string> failures )
	{
		var tally = new CAnticheatAimTally();
		foreach ( var ms in new double[] { 33, 17, 33, 50, 17, 33, 33, 17 } ) tally.Add( 100, ms );
		Check( failures, "the median of the reactions", tally.Median( 0 ) == 33 );
		Check( failures, "their spread", tally.Deviation( 0 ) > 10 && tally.Deviation( 0 ) < 12 );
		Check( failures, "older ones don't count", tally.Count( 101 ) == 0 );
	}

	static void Cursor( List<string> failures )
	{
		var history = new CAnticheatHistory();
		var cursor = new CAnticheatAimCursor();
		Check( failures, "a player is first only noted", cursor.Ready( history, "a", 0, 10 ) < 0 );
		history.Fire( 1, false, "m4a1", 0, 0, 0, 1, 0, 0, "", 0, 0, 0, 0, false );
		history.Fire( 1, true, "m4a1", 0, 0, 0, 1, 0, 0, "b", 100, 0, 0, 10, false );
		history.Fire( 2, false, "m4a1", 0, 0, 0, 1, 0, 0, "", 0, 0, 0, 0, false );
		var oldest = cursor.Ready( history, "a", 0, 1.5 );
		Check( failures, "fires of one frame come together, the later one waits", oldest == 2 && cursor.Newest == 1 );
		Check( failures, "a fire is handed out once", cursor.Ready( history, "a", 0, 1.5 ) < 0 );
		Check( failures, "the later fire comes once old enough", cursor.Ready( history, "a", 0, 3 ) == 0 && cursor.Newest == 0 );
	}

	static void TickHealth( List<string> failures )
	{
		var health = new CAnticheatAimHealth();
		Check( failures, "frames without fixed ticks can't start aim checks", !health.Ready( 10 ) );
		for ( int i = 0; i <= 40; i++ ) health.Tick( i / 19.9 );
		Check( failures, "just below 20 TPS is unsafe", !health.Ready( 40 / 19.9 ) );
		for ( int i = 0; i <= 40; i++ ) health.Tick( 3 + i / 20.0 );
		Check( failures, "exactly 20 TPS permits aim checks", health.Ready( 5 ) );
		Check( failures, "a shot during a stall can't use stale good health", !health.Ready( 5.08 ) );
		for ( int i = 0; i < 50; i++ ) health.Tick( 5.2 );
		Check( failures, "catch-up ticks in one frame don't restore aim checks", !health.Ready( 5.2 ) );
		for ( int i = 1; i <= 60; i++ ) health.Tick( 5.2 + i / 60.0 );
		Check( failures, "one second isn't enough to replace the target history", !health.Ready( 6.2 ) );
		for ( int i = 61; i <= 120; i++ ) health.Tick( 5.2 + i / 60.0 );
		Check( failures, "sustained healthy ticks restore aim checks", health.Ready( 7.2 ) );
		health.Reset();
		Check( failures, "a restarted sampler needs fresh ticks", !health.Ready( 7.2 ) );
		// A fixed step can land a host frame early or late, even at a steady 20 TPS.
		for ( int i = 0; i <= 40; i++ ) health.Tick( 8 + i / 20.0 + (i % 2) * 0.01 );
		Check( failures, "a regular 40/60 ms alternation still delivers 20 TPS", health.Ready( 10 ) );
		for ( int i = 1; i <= 4; i++ ) health.Tick( 10 + i / 19.9 );
		Check( failures, "a drop from healthy to just below 20 pauses checks without a long hitch", !health.Ready( 10 + 4 / 19.9 ) );
	}

	static void Recovery( List<string> failures )
	{
		var health = new CAnticheatAimHealth();
		var history = new CAnticheatHistory();
		var cursor = new CAnticheatAimCursor();
		for ( int i = 0; i <= 60; i++ ) health.Tick( i / 30.0 );
		cursor.Ready( history, "a", health.ResumeAt, 2 );
		// This player isn't visited during the hitch or the warm-up.
		history.Fire( 2.3, true, "m4a1", 0, 0, 0, 1, 0, 0, "b", 100, 0, 0, 10, false );
		for ( int i = 0; i <= 90; i++ ) health.Tick( 2.5 + i / 30.0 );
		history.Fire( 3.5, true, "m4a1", 0, 0, 0, 1, 0, 0, "b", 100, 0, 0, 10, false );
		history.Fire( health.ResumeAt, true, "m4a1", 0, 0, 0, 1, 0, 0, "b", 100, 0, 0, 10, false );
		history.Fire( 5, true, "m4a1", 0, 0, 0, 1, 0, 0, "b", 100, 0, 0, 10, false );
		Check( failures, "no stalled or warming hits while the new view is pending", cursor.Ready( history, "a", health.ResumeAt, 4.9 ) < 0 );
		Check( failures, "only the new hit reaches a recovered check", cursor.Ready( history, "a", health.ResumeAt, 5.4 ) == 0 && cursor.Newest == 0 );
		Check( failures, "a recovered hit isn't judged twice", cursor.Ready( history, "a", health.ResumeAt, 5.5 ) < 0 );
	}

	// A path of yaws (pitch 0), one each network update
	static CAnticheatAimPath Path( double[] yaws )
	{
		var path = new CAnticheatAimPath();
		path.Clear( Step );
		for ( int i = 0; i < yaws.Length; i++ ) path.Add( i * Step, 0, yaws[i] );
		return path;
	}

	static bool Near( double a, double b, double within ) => Math.Abs( a - b ) <= within;

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatAim: " + what );
	}
}

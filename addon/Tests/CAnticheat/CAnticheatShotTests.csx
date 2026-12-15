/// <summary>
/// Shot decisions: claims that queue up and arrive together fit the fire rate but a faster gun doesn't, a hit on where
/// the victim stood half a second ago is told from one on where they are, and a spray's scatter is told from none.
/// </summary>
public static class CAnticheatShotTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		// 0.1 s between shots, 2 s window, 3 extra pulls for bunching
		var allowed = CAnticheatShotTrack.AllowedPellets( 2, 0.1, 1, 3 );
		var shotgun = CAnticheatShotTrack.AllowedPellets( 2, 0.8, 8, 3 );
		Check( failures, "the fire rate allows every pull in the window plus the bunched ones", allowed == 24 && shotgun == 48 );

		var victim = new CAnticheatHistory();
		// running along x at 470 u/s, 100 ticks a second
		for ( int i = 0; i < 200; i++ ) victim.Tick( i * 0.01, i * 4.7f, 0, 0, 0, 0, true );
		var now = 1.99;
		var here = victim.Gap( now - 0.25, now, 199 * 4.7f, 10, 50, 42, 100 );
		var behind = victim.Gap( now - 0.25, now, 120 * 4.7f, 10, 50, 42, 100 );
		var ago = victim.TouchedAgo( now, 120 * 4.7f, 10, 50, 42, 100 );
		Check( failures, "a hit where they are matches, one where they were 0.8 s ago doesn't, and says when", here == 0 && behind > 100 && ago > 0.6 && ago < 0.9 );
		Check( failures, "a window with no ticks says so", victim.Gap( 10, 11, 0, 0, 0, 42, 100 ) >= CAnticheatHistory.NoGap );

		var random = new Random( 7 );
		var spray = new CAnticheatShotTrack();
		var laser = new CAnticheatShotTrack();
		for ( int i = 0; i < 20; i++ )
		{
			// aim drifting up with recoil, plus up to 1.5 degrees of scatter for the honest gun
			var yaw = 90f + i * 0.2f;
			var pitch = -i * 0.5f;
			spray.Hit( i * 0.1, yaw + (float)(random.NextDouble() * 3 - 1.5), pitch + (float)(random.NextDouble() * 3 - 1.5) );
			laser.Hit( i * 0.1, yaw, pitch );
		}

		var scattered = spray.SprayJitter( 0.3 );
		var straight = laser.SprayJitter( 0.3 );
		Check( failures, "a spray with scatter wanders, one without doesn't", spray.SprayHits == 20 && scattered > 0.5 && straight >= 0 && straight < 0.01 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatShots: " + what );
	}
}

/// <summary>
/// Air jumps: a jump off the ground and the engine's late jump off an edge aren't air jumps; a second jump at the top
/// of the first is, and the player is put back where they last stood.
/// </summary>
public static class CAnticheatAirJumpTests
{
	const double Gravity = 800;
	const double Jump = 268.33;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var find = new CAnticheatAirJump();

		// Stands, jumps, lands; walks off a 100 unit ledge at 2 s and jumps 0.1 s later (coyote time), falls to the floor
		var honest = new CAnticheatHistory();
		var z = 0.0;
		var v = 0.0;
		var ledge = 100.0;
		for ( int i = 0; i <= 400; i++ )
		{
			var t = i * 0.01;
			if ( i == 50 ) v = Jump;
			if ( i == 150 ) z = ledge;
			if ( i == 210 ) v = Jump;
			var floor = i >= 150 && i < 200 ? ledge : 0.0;
			if ( i > 50 && !(i >= 150 && i < 200) )
			{
				v -= Gravity * 0.01;
				z += v * 0.01;
			}

			if ( z <= floor )
			{
				z = floor;
				v = i == 50 || i == 210 ? v : 0;
			}

			honest.Tick( t, 0, 0, (float)z, 0, 0, z <= floor + 0.5 );
		}

		Check( failures, "a jump off the ground and a late jump off an edge aren't air jumps", !find.Find( honest, -1, 4 - 0.12, 0.1, 0.25, 0.12, Gravity, 0.65 * Jump ) );

		// Jumps at 0.5 s, jumps again at the top (0.84 s)
		var cheat = new CAnticheatHistory();
		z = 0;
		v = 0;
		for ( int i = 0; i <= 200; i++ )
		{
			var t = i * 0.01;
			if ( i == 50 || i == 84 ) v += Jump;
			if ( i > 50 )
			{
				v -= Gravity * 0.01;
				z += v * 0.01;
			}

			if ( z < 0 )
			{
				z = 0;
				v = 0;
			}

			cheat.Tick( t, 5, 6, (float)z, 0, 0, z <= 0.5 );
		}

		var found = find.Find( cheat, -1, 2 - 0.12, 0.1, 0.25, 0.12, Gravity, 0.65 * Jump );
		Check( failures, "a second jump at the top of the first is an air jump", found && find.Kick > 0.8 * Jump && find.Kick < 1.2 * Jump && find.At >= 0.84 && find.At <= 0.96 );
		Check( failures, "an air jump is put back where the player last stood", found && find.BackZ < 1 && find.BackX == 5 && find.BackY == 6 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatAirJump: " + what );
	}
}

/// <summary>Strikes survive a restart and keep wearing off while the server was down.</summary>
public static class CAnticheatStrikesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var strikes = new CAnticheatStrikes();
		strikes.Add( "76561198000000001", 3, 1000000, 10 );
		strikes.Add( "76561198000000002", 1, 1000000, 10 );
		// Ten minutes later: one strike worn off each, the second player has none left and isn't saved
		var text = strikes.Write( 1000600, 10 );
		var copy = CAnticheatStrikes.Read( text );
		Check( failures, "saved strikes read back as they stood, without players at none", copy.Count == 1 && Near( copy.Current( "76561198000000001", 1000600, 10 ), 2 ) );
		Check( failures, "strikes go on wearing off after a restart", Near( copy.Current( "76561198000000001", 1000600 + 3600, 10 ), 0 ) );
		Check( failures, "a new flag adds to what is left", Near( copy.Add( "76561198000000001", 1, 1000600 + 300, 10 ), 2.5 ) );

		var refused = false;
		try
		{
			CAnticheatStrikes.Read( text.Replace( "76561198000000001", "x\"]" ) );
		}
		catch ( Exception )
		{
			refused = true;
		}

		Check( failures, "a file with a bad Steam ID is refused", refused );
		return failures;
	}

	static bool Near( double a, double b ) => Math.Abs( a - b ) < 0.001;

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatStrikes: " + what );
	}
}

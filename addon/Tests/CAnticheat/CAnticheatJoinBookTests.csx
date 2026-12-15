/// <summary>Join floods: rejoins per account, accounts per public address; shared private and CGNAT addresses never count.</summary>
public static class CAnticheatJoinBookTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var book = new CAnticheatJoinBook();
		book.Join( "a", "203.0.113.7:27015", 0, 60 );
		book.Leave( "a", 10 );
		book.Join( "a", "203.0.113.7:27015", 40, 60 );
		// A second Join without another Leave does not double-count the previous Leave as another rejoin
		book.Join( "a", "203.0.113.7:27015", 45, 60 );
		book.Leave( "a", 50 );
		book.Join( "a", "203.0.113.7:27015", 200, 60 );
		Check( failures, "a join within the rejoin time after leaving is a rejoin once, a later one isn't", book.Rejoins( "a", 200 ) == 1 && book.Joins( "a", 200 ) == 4 );
		Check( failures, "joins older than the window are forgotten", book.Joins( "a", 200 + CAnticheatJoinBook.Window + 1 ) == 0 );

		book.Join( "b", "203.0.113.7:5000", 210, 60 );
		book.Join( "c", "[::ffff:203.0.113.7]:5000", 220, 60 );
		book.Join( "b", "203.0.113.7:5001", 230, 60 );
		Check( failures, "accounts from one public address count once each, whatever the port or notation", book.Accounts( "203.0.113.7", 230 ) == 3 );
		foreach ( var shared in new List<string> { "10.0.0.5:1", "192.168.1.2:1", "100.64.3.4:1", "127.0.0.1:1", "[fe80::1]:1" } )
		{
			book.Join( "x" + shared, shared, 240, 60 );
			book.Join( "y" + shared, shared, 240, 60 );
			Check( failures, $"a shared address ({shared}) never counts accounts", book.Accounts( shared, 240 ) == 0 && !CAnticheatJoinBook.Counts( shared ) );
		}

		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatJoinBook: " + what );
	}
}

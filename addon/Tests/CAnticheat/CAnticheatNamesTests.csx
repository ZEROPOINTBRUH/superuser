/// <summary>Names: zalgo and invisible characters, length, posing as staff by rank word or by a staff member's name.</summary>
public static class CAnticheatNamesTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var words = new List<string> { "admin", "moderator", "mod", "owner", "staff" };
		var staff = new List<string> { "Hoar", "Lisa Simpson" };
		Check( failures, "a plain name is fine", Problem( "Milhouse", words, staff ) == "" );
		Check( failures, "a word containing a short rank word is fine", Problem( "Modern Moe", words, staff ) == "" );
		Check( failures, "stacked combining marks are flagged", Problem( "Z\u0336\u0337\u0338\u0339\u033A\u033B\u033C\u033D\u033E\u033Fa", words, staff ).Contains( "combining marks" ) );
		Check( failures, "a blank name of fillers is flagged", Problem( "\u3164\u3164\u3164", words, staff ).Contains( "too short" ) );
		Check( failures, "a bracketed rank word is flagged", Problem( "[ADM1N] Bob", words, staff ).Contains( "poses as staff" ) );
		Check( failures, "a short rank word on its own is flagged", Problem( "mod bob", words, staff ).Contains( "\"mod\"" ) );
		Check( failures, "a rank word as a word of a run-together name is flagged", Problem( "ServerModerator", words, staff ).Contains( "moderator" )
			&& Problem( "xXAdm1nXx", words, staff ).Contains( "admin" ) );
		Check( failures, "a rank word inside an ordinary word is fine", Problem( "Badminton", words, staff ) == "" && Problem( "Flagstaff", words, staff ) == ""
			&& Problem( "Downer", words, staff ) == "" && Problem( "Browner", words, staff ) == "" );
		Check( failures, "a staff member's name in look-alikes is flagged", Problem( "H0ar", words, staff ).Contains( "Hoar" ) && Problem( "Iisa Simpson", words, staff ).Contains( "Lisa Simpson" ) );
		Check( failures, "a name one real letter from staff is fine", Problem( "Mason", words, new List<string> { "Jason" } ) == "" && Problem( "Lisa Simpsom", words, staff ) == "" );
		Check( failures, "too long is flagged", CAnticheatNames.Problem( "abcdefghijk", 2, 10, 4, words, staff ).Contains( "too long" ) );
		return failures;
	}

	static string Problem( string name, List<string> words, List<string> staff ) => CAnticheatNames.Problem( name, 2, 32, 4, words, staff );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatNames: " + what );
	}
}

/// <summary>Command lines split the way an admin types them: quotes keep spaces, escapes only inside quotes.</summary>
public static class SuperuserTokenizerTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var split = SuperuserTokenizer.Tokenize( "ban  \"Mr \\\"Big\\\" Man\" 2h 'it\\'s\tspam' \"\" a\\b" );
		Check( failures, "quotes and escapes", split.IsSuccess && string.Join( "|", split.Tokens ) == "ban|Mr \"Big\" Man|2h|it's spam||a\\b" );
		Check( failures, "unterminated quote", Error( "kick \"Bob" ) == "Unterminated quoted token." );
		Check( failures, "quote inside a token", Error( "kick Bo\"b" ) == "Quotes must surround a complete token." );
		Check( failures, "unknown escape", Error( "kick \"a\\nb\"" ) == "Inside quotes, escape only the matching quote or a backslash." );
		var reasons = new List<string> { "ban", "76561199000000004", "1d", "CAnticheat (Shots): the gun's fire rate \"x2\" C:\\path 'quoted'", "" };
		var joined = SuperuserTokenizer.Tokenize( "ban " + SuperuserTokenizer.Join( reasons, 1 ) );
		Check( failures, "joined tokens with quotes, apostrophes and backslashes read back the same", joined.IsSuccess && string.Join( "|", joined.Tokens ) == string.Join( "|", reasons ) );
		return failures;
	}

	static string Error( string line )
	{
		var result = SuperuserTokenizer.Tokenize( line );
		return result.Tokens.Count == 0 ? result.Error : "tokens: " + string.Join( "|", result.Tokens );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Tokenizer: " + what );
	}
}

/// <summary>Command lines built from the host's data: one line each, so a value can never smuggle in a second command.</summary>
public static class SuperuserMenuLines
{
	const int MostLength = 512;

	/// <summary><paramref name="text"/> with every control character (line breaks, tabs) made a space, cut to 512 characters.</summary>
	public static string Clean( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		var length = Math.Min( text.Length, MostLength );
		var clean = new StringBuilder();
		for ( int i = 0; i < length; i++ ) clean.Append( char.IsControl( text[i] ) ? ' ' : text[i] );
		return clean.ToString();
	}

	/// <summary>One command token: cleaned, and double-quoted when empty or holding whitespace, quotes or backslashes.</summary>
	public static string Quote( string text )
	{
		var clean = Clean( text );
		var plain = clean != "";
		for ( int i = 0; plain && i < clean.Length; i++ )
		{
			var c = clean[i];
			if ( char.IsWhiteSpace( c ) || c == '"' || c == '\'' || c == '\\' ) plain = false;
		}
		return plain ? clean : "\"" + clean.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\"";
	}
}

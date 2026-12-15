/// <summary>
/// Plain-text helpers for the code editor, engine-free: lines and columns, indentation, the word at a place, find
/// (match case, whole word), the bracket matching the one at the caret, and turning lines into comments and back.
/// </summary>
public static class SuperuserCodeText
{
	/// <summary>Find stops after this many matches.</summary>
	public const int MostMatches = 999;

	public static int LineStart( string text, int at )
	{
		at = Math.Clamp( at, 0, text.Length );
		return at == 0 ? 0 : text.LastIndexOf( '\n', at - 1 ) + 1;
	}

	public static int LineEnd( string text, int at )
	{
		var end = text.IndexOf( '\n', Math.Clamp( at, 0, text.Length ) );
		return end < 0 ? text.Length : end;
	}

	/// <summary>The 1-based line of <paramref name="at"/>.</summary>
	public static int LineOf( string text, int at )
	{
		var line = 1;
		var end = Math.Min( at, text.Length );
		for ( int i = 0; i < end; i++ ) if ( text[i] == '\n' ) line++;
		return line;
	}

	/// <summary>The 1-based column of <paramref name="at"/>.</summary>
	public static int ColumnOf( string text, int at ) => Math.Clamp( at, 0, text.Length ) - LineStart( text, at ) + 1;

	public static int LineCount( string text )
	{
		var count = 1;
		for ( int i = 0; i < text.Length; i++ ) if ( text[i] == '\n' ) count++;
		return count;
	}

	/// <summary>Where 1-based <paramref name="line"/> starts (the end for past the last).</summary>
	public static int OffsetOfLine( string text, int line )
	{
		var at = 0;
		for ( int n = 1; n < line; n++ )
		{
			var next = text.IndexOf( '\n', at );
			if ( next < 0 ) return text.Length;
			at = next + 1;
		}

		return at;
	}

	/// <summary>The spaces and tabs the line of <paramref name="at"/> starts with.</summary>
	public static string Indentation( string text, int at )
	{
		var start = LineStart( text, at );
		var end = start;
		while ( end < text.Length && (text[end] == ' ' || text[end] == '\t') ) end++;
		return text.Substring( start, end - start );
	}

	/// <summary>The last character before <paramref name="at"/> that isn't a space or tab, or '\0'.</summary>
	public static char Before( string text, int at )
	{
		for ( int i = Math.Min( at, text.Length ) - 1; i >= 0; i-- )
		{
			if ( text[i] != ' ' && text[i] != '\t' ) return text[i];
		}

		return '\0';
	}

	public static bool IsWordCharacter( char c ) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';

	/// <summary>Where the word around <paramref name="at"/> starts.</summary>
	public static int WordStart( string text, int at )
	{
		var start = Math.Clamp( at, 0, text.Length );
		while ( start > 0 && IsWordCharacter( text[start - 1] ) ) start--;
		return start;
	}

	/// <summary>Where the word around <paramref name="at"/> ends.</summary>
	public static int WordEnd( string text, int at )
	{
		var end = Math.Clamp( at, 0, text.Length );
		while ( end < text.Length && IsWordCharacter( text[end] ) ) end++;
		return end;
	}

	/// <summary>Where each match of <paramref name="query"/> starts (at most <see cref="MostMatches"/>).</summary>
	public static List<int> Find( string text, string query, bool matchCase, bool wholeWord )
	{
		var found = new List<int>();
		if ( string.IsNullOrEmpty( query ) || string.IsNullOrEmpty( text ) ) return found;
		var haystack = matchCase ? text : text.ToLowerInvariant();
		var needle = matchCase ? query : query.ToLowerInvariant();
		var at = haystack.IndexOf( needle, 0 );
		while ( at >= 0 && found.Count < MostMatches )
		{
			var end = at + needle.Length;
			var whole = (at == 0 || !IsWordCharacter( text[at - 1] )) && (end >= text.Length || !IsWordCharacter( text[end] ));
			if ( !wholeWord || whole ) found.Add( at );
			if ( end >= haystack.Length ) break;
			at = haystack.IndexOf( needle, at + Math.Max( 1, needle.Length ) );
		}

		return found;
	}

	/// <summary>Where the bracket matching the one at or just before <paramref name="caret"/> is, or -1 (texts and comments not skipped; a native search from bracket to bracket).</summary>
	public static int MatchingBracket( string text, int caret )
	{
		var at = caret < text.Length && "(){}[]".IndexOf( text[caret] ) >= 0 ? caret : caret > 0 && caret <= text.Length && "(){}[]".IndexOf( text[caret - 1] ) >= 0 ? caret - 1 : -1;
		if ( at < 0 ) return -1;
		var c = text[at];
		var open = "({[".IndexOf( c );
		var close = ")}]".IndexOf( c );
		var forward = open >= 0;
		var mine = c;
		var other = forward ? ")}]"[open] : "({["[close];
		var stops = new char[] { mine, other };
		var depth = 0;
		var i = at;
		for ( int step = 0; i >= 0 && step < SuperuserUiLimits.MostCodeLength; step++ )
		{
			if ( text[i] == mine ) depth++;
			else
			{
				depth--;
				if ( depth == 0 ) return i;
			}

			if ( forward ) i = i + 1 < text.Length ? text.IndexOfAny( stops, i + 1 ) : -1;
			else i = i > 0 ? text.LastIndexOfAny( stops, i - 1 ) : -1;
		}

		return -1;
	}

	/// <summary>
	/// The lines from <paramref name="start"/> to <paramref name="end"/> turned into // comments, or back when every
	/// one of them (blank lines aside) is one already.
	/// </summary>
	public static string ToggleComment( string text, int start, int end )
	{
		var first = LineStart( text, start );
		var last = LineEnd( text, Math.Max( start, end > start && end > 0 && text[end - 1] == '\n' ? end - 1 : end ) );
		var lines = text.Substring( first, last - first ).Split( '\n' );
		var commented = true;
		foreach ( var line in lines )
		{
			var trimmed = line.TrimStart( ' ', '\t' );
			if ( trimmed.Length > 0 && !trimmed.StartsWith( "//" ) ) commented = false;
		}

		var result = new System.Text.StringBuilder();
		for ( int i = 0; i < lines.Length; i++ )
		{
			if ( i > 0 ) result.Append( '\n' );
			var line = lines[i];
			var indent = line.Length - line.TrimStart( ' ', '\t' ).Length;
			if ( line.Trim().Length == 0 ) result.Append( line );
			else if ( commented )
			{
				var rest = line.Substring( indent + 2 );
				result.Append( line.Substring( 0, indent ) );
				result.Append( rest.StartsWith( " " ) ? rest.Substring( 1 ) : rest );
			}
			else
			{
				result.Append( line.Substring( 0, indent ) );
				result.Append( "// " );
				result.Append( line.Substring( indent ) );
			}
		}

		return text.Substring( 0, first ) + result.ToString() + text.Substring( last );
	}
}

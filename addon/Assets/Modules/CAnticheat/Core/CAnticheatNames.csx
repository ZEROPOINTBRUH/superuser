/// <summary>
/// What is wrong with a player's name, if anything: too short or too long (in visible characters), stacked combining
/// marks or invisible characters (zalgo, blank names), or posing as staff: a staff rank's word as a whole word of the
/// name ("[Admin] Bob", "M0DERATOR", "ServerAdmin"; never inside another word, as in "Badminton") or a name that reads
/// the same as an online staff member's ("Hoar" → "H0ar", "Lisa" → "Iisa"). Letters are compared folded: lower case,
/// look-alike digits and symbols turned into letters, everything else dropped.
/// </summary>
public static class CAnticheatNames
{
	const int MostName = 256;
	const int MostWords = 64;

	/// <summary>The problem in words ("" when the name is fine).</summary>
	public static string Problem( string name, int shortest, int longest, int mostMarks, List<string> words, List<string> staffNames )
	{
		var text = name ?? "";
		if ( text.Length > MostName ) text = text.Substring( 0, MostName );
		var visible = Visible( text );
		if ( visible < shortest ) return $"name too short ({visible} visible characters, at least {shortest})";
		if ( longest > 0 && visible > longest ) return $"name too long ({visible} visible characters, at most {longest})";
		var marks = Marks( text );
		if ( marks > mostMarks ) return $"{marks} combining marks or invisible characters in the name (at most {mostMarks})";
		var word = StaffWord( text, words );
		if ( word != "" ) return $"name poses as staff (\"{word}\")";
		var staff = StaffName( text, staffNames );
		return staff == "" ? "" : $"name reads like staff member {staff}";
	}

	/// <summary>Combining marks and invisible or format characters (zero-width, direction marks, fillers).</summary>
	public static int Marks( string text )
	{
		var count = 0;
		for ( int i = 0; i < text.Length; i++ )
			if ( IsMark( text[i] ) ) count++;
		return count;
	}

	public static int Visible( string text )
	{
		var count = 0;
		for ( int i = 0; i < text.Length; i++ )
			if ( !IsMark( text[i] ) && !char.IsWhiteSpace( text[i] ) && !char.IsLowSurrogate( text[i] ) ) count++;
		return count;
	}

	static bool IsMark( char c )
	{
		int code = c;
		return (code >= 0x0300 && code <= 0x036F) || (code >= 0x0483 && code <= 0x0489) || (code >= 0x1AB0 && code <= 0x1AFF)
			|| (code >= 0x1DC0 && code <= 0x1DFF) || (code >= 0x20D0 && code <= 0x20FF) || (code >= 0xFE20 && code <= 0xFE2F)
			|| (code >= 0x200B && code <= 0x200F) || (code >= 0x202A && code <= 0x202E) || (code >= 0x2060 && code <= 0x206F)
			|| code == 0x00AD || code == 0x034F || code == 0x115F || code == 0x1160 || code == 0x3164 || code == 0xFEFF || code == 0xFFA0;
	}

	/// <summary>The staff word that is one of the name's words (see <see cref="Tokens"/>), or ""; never part of a longer word.</summary>
	public static string StaffWord( string text, List<string> words )
	{
		if ( words is null ) return "";
		var tokens = Tokens( text );
		for ( int w = 0; w < words.Count && w < MostWords; w++ )
		{
			var word = Fold( words[w] );
			if ( word == "" ) continue;
			for ( int t = 0; t < tokens.Count; t++ )
				if ( tokens[t] == word ) return words[w];
		}

		return "";
	}

	/// <summary>
	/// The online staff member whose name this one reads the same as, or ""; folded, and with letters that look alike
	/// in most fonts made one (l and I, rn and m, vv and w). Any other difference ("Mason" for "Jason") is another name.
	/// </summary>
	public static string StaffName( string text, List<string> staffNames )
	{
		if ( staffNames is null ) return "";
		var folded = Blur( Fold( text ) );
		if ( folded == "" ) return "";
		for ( int i = 0; i < staffNames.Count && i < MostWords; i++ )
		{
			var staff = Blur( Fold( staffNames[i] ) );
			if ( staff != "" && folded == staff ) return staffNames[i];
		}

		return "";
	}

	// Letters that pass for others at a glance (after folding: I is already i)
	static string Blur( string folded ) => folded.Replace( "rn", "m" ).Replace( "vv", "w" ).Replace( 'l', 'i' );

	/// <summary>Lower case letters and digits that don't stand for letters; look-alikes become the letter they imitate.</summary>
	public static string Fold( string text )
	{
		var folded = "";
		var source = text ?? "";
		for ( int i = 0; i < source.Length && i < MostName; i++ )
		{
			var c = Look( char.ToLowerInvariant( source[i] ) );
			if ( (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ) folded += c;
		}

		return folded;
	}

	/// <summary>
	/// The words of a name, folded: runs of letters and look-alikes, split at anything else (spaces, brackets, digits
	/// that stand for no letter), where a capital follows a small letter ("ServerAdmin": "server", "admin") and before
	/// the last capital of a run followed by a small letter ("xXAdminXx": "x", "x", "admin", "xx").
	/// </summary>
	public static List<string> Tokens( string text )
	{
		var tokens = new List<string>();
		var current = "";
		var lower = false;
		var upper = false;
		for ( int i = 0; i < text.Length && i < MostName; i++ )
		{
			if ( IsMark( text[i] ) ) continue;
			var c = Look( char.ToLowerInvariant( text[i] ) );
			if ( c >= 'a' && c <= 'z' )
			{
				var capital = char.IsUpper( text[i] );
				var next = i + 1 < text.Length && char.IsLower( text[i + 1] );
				if ( capital && current != "" && (lower || (upper && next)) )
				{
					tokens.Add( current );
					current = "";
				}

				current += c;
				lower = char.IsLower( text[i] );
				upper = capital;
				continue;
			}

			if ( current != "" ) tokens.Add( current );
			current = "";
			lower = false;
			upper = false;
		}

		if ( current != "" ) tokens.Add( current );
		return tokens;
	}

	static char Look( char c )
	{
		if ( c == '0' ) return 'o';
		if ( c == '1' || c == '!' || c == '|' ) return 'i';
		if ( c == '3' ) return 'e';
		if ( c == '4' || c == '@' ) return 'a';
		if ( c == '5' || c == '$' ) return 's';
		if ( c == '7' ) return 't';
		if ( c == '8' ) return 'b';
		return c;
	}
}

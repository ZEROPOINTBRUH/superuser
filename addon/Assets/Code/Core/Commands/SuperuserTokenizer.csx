/// <summary>
/// Splits a command line into tokens. Whitespace separates tokens; a token wrapped in ' or " keeps its spaces, and
/// inside quotes only the matching quote or a backslash may be escaped with a backslash.
/// </summary>
public static class SuperuserTokenizer
{
	public const int MaximumTextLength = 4096;
	public const int MaximumTokenLength = 512;
	public const int MaximumTokens = 64;

	/// <summary>Tokenizes a line; malformed input returns an error and no tokens, never a partial result.</summary>
	public static SuperuserTokenization Tokenize( string text )
	{
		if ( text is null || text.Length > MaximumTextLength || HasControl( text ) )
			return Failed( "Command text is missing, oversized or contains control characters." );

		var tokens = new List<string>();
		var index = 0;
		while ( index < text.Length )
		{
			if ( char.IsWhiteSpace( text[index] ) )
			{
				index++;
				continue;
			}

			if ( tokens.Count >= MaximumTokens ) return Failed( "Too many command tokens." );

			var quoted = text[index] == '\'' || text[index] == '"';
			var quote = quoted ? text[index] : ' ';
			if ( quoted ) index++;
			var token = new StringBuilder();
			var tokenLength = 0;
			var closed = !quoted;
			while ( index < text.Length )
			{
				var character = text[index];
				index++;
				if ( quoted && character == quote )
				{
					closed = true;
					if ( index < text.Length && !char.IsWhiteSpace( text[index] ) )
						return Failed( "A closing quote must be followed by whitespace or the end of input." );
					break;
				}

				if ( !quoted && char.IsWhiteSpace( character ) ) break;
				if ( !quoted && (character == '\'' || character == '"') ) return Failed( "Quotes must surround a complete token." );

				if ( quoted && character == '\\' )
				{
					if ( index >= text.Length || (text[index] != '\\' && text[index] != quote) )
						return Failed( "Inside quotes, escape only the matching quote or a backslash." );
					character = text[index];
					index++;
				}

				// A tab inside quotes becomes a space, so no token carries a control character
				token.Append( character == '\t' ? ' ' : character );
				tokenLength++;
				if ( tokenLength > MaximumTokenLength ) return Failed( "A command token is too long." );
			}

			if ( !closed ) return Failed( "Unterminated quoted token." );
			tokens.Add( token.ToString() );
		}

		return new SuperuserTokenization( tokens, null );
	}

	/// <summary>
	/// Checks tokens that didn't come from <see cref="Tokenize"/> (menu forms send them as a list): count, length,
	/// no control characters, and the same total as one line. Null when fine, else the reason.
	/// </summary>
	public static string Validate( List<string> tokens )
	{
		if ( tokens is null || tokens.Count > MaximumTokens ) return "Command tokens are missing or too many.";
		var length = 0;
		foreach ( var token in tokens )
		{
			if ( token is null || token.Length > MaximumTokenLength ) return "A command token is missing or too long.";
			foreach ( var character in token )
				if ( char.IsControl( character ) ) return "A command token contains control characters.";
			length += token.Length + 1;
			if ( length > MaximumTextLength ) return "Command tokens are longer than one command line may be.";
		}

		return null;
	}

	/// <summary>
	/// Tokens from <paramref name="from"/> on as text <see cref="Tokenize"/> reads back as the same tokens: a token with
	/// spaces, quotes or backslashes (or none at all) goes in double quotes with its quotes and backslashes escaped.
	/// </summary>
	public static string Join( List<string> tokens, int from )
	{
		var text = new StringBuilder();
		for ( var i = Math.Max( 0, from ); tokens is not null && i < tokens.Count && i < MaximumTokens; i++ )
		{
			if ( text.Length > 0 ) text.Append( ' ' );
			var token = tokens[i] ?? "";
			if ( token != "" && !NeedsQuotes( token ) )
			{
				text.Append( token );
				continue;
			}

			text.Append( '"' ).Append( token.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) ).Append( '"' );
		}

		return text.ToString();
	}

	static bool NeedsQuotes( string token )
	{
		foreach ( var character in token )
			if ( char.IsWhiteSpace( character ) || character == '"' || character == '\'' || character == '\\' ) return true;
		return false;
	}

	static bool HasControl( string text )
	{
		foreach ( var character in text )
			if ( char.IsControl( character ) && character != '\t' ) return true;
		return false;
	}

	static SuperuserTokenization Failed( string error ) => new SuperuserTokenization( new List<string>(), error );
}

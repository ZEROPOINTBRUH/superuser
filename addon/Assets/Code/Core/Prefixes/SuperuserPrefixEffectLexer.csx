/// <summary>
/// Splits an effect script into tokens. It never throws: unexpected characters become Invalid tokens with a
/// diagnostic, so the editor can still colour everything around them. Reads at most
/// <see cref="SuperuserPrefixEffectProgram.MaximumSourceLength"/> characters.
/// </summary>
public static class SuperuserPrefixEffectLexer
{
	public static SuperuserPrefixEffectTokens Tokenize( string source, List<SuperuserPrefixEffectDiagnostic> diagnostics )
	{
		var tokens = new SuperuserPrefixEffectTokens();
		var length = Math.Min( source.Length, SuperuserPrefixEffectProgram.MaximumSourceLength );
		var index = 0;
		while ( index < length )
		{
			var c = source[index];
			if ( char.IsWhiteSpace( c ) )
			{
				index++;
				continue;
			}

			var start = index;
			if ( c == '/' && Peek( source, length, index + 1 ) == '/' )
			{
				while ( index < length && source[index] != '\n' ) index++;
				tokens.Add( SuperuserPrefixEffectTokenKind.Comment, source.Substring( start, index - start ), start );
			}
			else if ( c == '/' && Peek( source, length, index + 1 ) == '*' )
			{
				var close = SuperuserPrefixTemplate.FindBefore( source, "*/", index + 2, length );
				index = close < 0 ? length : close + 2;
				if ( close < 0 ) diagnostics.Add( new SuperuserPrefixEffectDiagnostic( "this comment is never closed; end it with */", start, 2 ) );
				tokens.Add( SuperuserPrefixEffectTokenKind.Comment, source.Substring( start, index - start ), start );
			}
			else if ( char.IsAsciiDigit( c ) || (c == '.' && char.IsAsciiDigit( Peek( source, length, index + 1 ) )) )
			{
				while ( index < length && (char.IsAsciiDigit( source[index] ) || source[index] == '.') ) index++;
				tokens.Add( SuperuserPrefixEffectTokenKind.Number, source.Substring( start, index - start ), start );
			}
			else if ( c == '"' ) index = ReadText( source, length, index, diagnostics, tokens );
			else if ( c == '#' ) index = ReadColor( source, length, index, diagnostics, tokens );
			else if ( c == '%' && PlaceholderEnd( source, length, index ) > 0 )
			{
				index = PlaceholderEnd( source, length, index );
				tokens.Add( SuperuserPrefixEffectTokenKind.Placeholder, source.Substring( start, index - start ), start );
			}
			else if ( char.IsLetter( c ) || c == '_' )
			{
				while ( index < length && (char.IsLetterOrDigit( source[index] ) || source[index] == '_') ) index++;
				var word = source.Substring( start, index - start );
				tokens.Add( IsKeyword( word ) ? SuperuserPrefixEffectTokenKind.Keyword : SuperuserPrefixEffectTokenKind.Identifier, word, start );
			}
			else index = ReadOperator( source, length, index, diagnostics, tokens );
		}

		tokens.Add( SuperuserPrefixEffectTokenKind.End, "", length );
		return tokens;
	}

	public static bool IsKeyword( string word ) =>
		word == "if" || word == "else" || word == "true" || word == "false" || word == "and" || word == "or" || word == "not";

	static int ReadText( string source, int length, int start, List<SuperuserPrefixEffectDiagnostic> diagnostics, SuperuserPrefixEffectTokens tokens )
	{
		var index = start + 1;
		while ( index < length && source[index] != '"' && source[index] != '\n' )
			index += source[index] == '\\' && index + 1 < length ? 2 : 1;
		var closed = index < length && source[index] == '"';
		if ( closed ) index++;
		else diagnostics.Add( new SuperuserPrefixEffectDiagnostic( "this text is never closed; end it with \"", start, index - start ) );
		tokens.Add( SuperuserPrefixEffectTokenKind.Text, source.Substring( start, index - start ), start );
		return index;
	}

	static int ReadColor( string source, int length, int start, List<SuperuserPrefixEffectDiagnostic> diagnostics, SuperuserPrefixEffectTokens tokens )
	{
		var index = start + 1;
		while ( index < length && char.IsAsciiHexDigit( source[index] ) ) index++;
		var text = source.Substring( start, index - start );
		var valid = SuperuserPrefixColor.ParseHex( text ) >= 0;
		if ( !valid ) diagnostics.Add( new SuperuserPrefixEffectDiagnostic( $"\"{text}\" is not a color; use #rgb, #rrggbb or #rrggbbaa", start, index - start ) );
		tokens.Add( valid ? SuperuserPrefixEffectTokenKind.Color : SuperuserPrefixEffectTokenKind.Invalid, text, start );
		return index;
	}

	// Longest operators first, so "==" is not read as two "="
	static int ReadOperator( string source, int length, int start, List<SuperuserPrefixEffectDiagnostic> diagnostics, SuperuserPrefixEffectTokens tokens )
	{
		var c = source[start];
		var next = Peek( source, length, start + 1 );
		var pair = (next == '=' && (c == '=' || c == '!' || c == '<' || c == '>')) || (c == '&' && next == '&') || (c == '|' && next == '|');
		if ( pair )
		{
			tokens.Add( SuperuserPrefixEffectTokenKind.Operator, source.Substring( start, 2 ), start );
			return start + 2;
		}

		if ( "+-*/%<>=!?:()[]{},;".IndexOf( c ) >= 0 )
		{
			tokens.Add( SuperuserPrefixEffectTokenKind.Operator, source.Substring( start, 1 ), start );
			return start + 1;
		}

		diagnostics.Add( new SuperuserPrefixEffectDiagnostic( $"\"{c}\" cannot be used here", start, 1 ) );
		tokens.Add( SuperuserPrefixEffectTokenKind.Invalid, source.Substring( start, 1 ), start );
		return start + 1;
	}

	// A placeholder is %word% with no spaces, so "a % b" stays the remainder operator. 0 when there is none.
	static int PlaceholderEnd( string source, int length, int start )
	{
		var end = start + 1;
		while ( end < length && char.IsAsciiLetter( source[end] ) ) end++;
		if ( end == start + 1 || end >= length || source[end] != '%' ) return 0;
		return end + 1;
	}

	static char Peek( string source, int length, int index ) => index < length ? source[index] : ' ';

	/// <summary>The value of a text token with its quotes removed and \" \\ \n escapes applied.</summary>
	public static string Unquote( string token )
	{
		var closed = token.Length >= 2 && token[token.Length - 1] == '"';
		var body = closed ? token.Substring( 1, token.Length - 2 ) : token.Substring( 1 );
		return body.Replace( "\\n", "\n" ).Replace( "\\\"", "\"" ).Replace( "\\\\", "\\" );
	}
}

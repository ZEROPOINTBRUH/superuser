/// <summary>
/// The effect language for the kit's code editor: a colour class per character from the effect lexer (the editor's
/// Dark+ order: 1 keyword, 3 number, 4 text, 5 comment, 6 function, 7 placeholder, 8 name, 10 colour) and the first
/// mistake the compiler finds, with its line and column.
/// </summary>
public static class SuperuserPrefixesCode
{
	public static int[] Highlight( string source )
	{
		source ??= "";
		var classes = new int[source.Length];
		var tokens = SuperuserPrefixEffectLexer.Tokenize( source, new List<SuperuserPrefixEffectDiagnostic>() );
		for ( var i = 0; i < tokens.Count; i++ )
		{
			var kind = Class( tokens, i );
			var end = Math.Min( source.Length, tokens.Start( i ) + tokens.Length( i ) );
			for ( var at = Math.Max( 0, tokens.Start( i ) ); at < end; at++ ) classes[at] = kind;
		}

		return classes;
	}

	static int Class( SuperuserPrefixEffectTokens tokens, int index )
	{
		var kind = tokens.Kind( index );
		if ( kind == SuperuserPrefixEffectTokenKind.Keyword ) return 1;
		if ( kind == SuperuserPrefixEffectTokenKind.Number ) return 3;
		if ( kind == SuperuserPrefixEffectTokenKind.Text ) return 4;
		if ( kind == SuperuserPrefixEffectTokenKind.Comment ) return 5;
		if ( kind == SuperuserPrefixEffectTokenKind.Placeholder ) return 7;
		if ( kind == SuperuserPrefixEffectTokenKind.Color ) return 10;
		if ( kind != SuperuserPrefixEffectTokenKind.Identifier ) return 0;
		var call = index + 1 < tokens.Count && tokens.Text( index + 1 ) == "(";
		return call ? 6 : 8;
	}

	public static SuperuserCodeProblem Check( string source )
	{
		var compilation = SuperuserPrefixEffectCompiler.Compile( source ?? "" );
		if ( compilation.Succeeded ) return null;
		var diagnostic = compilation.Diagnostics[0];
		var text = compilation.Source;
		var line = 1;
		var column = 1;
		var end = Math.Min( diagnostic.Start, text.Length );
		for ( var i = 0; i < end; i++ )
		{
			if ( text[i] == '\n' )
			{
				line++;
				column = 1;
			}
			else column++;
		}

		var problem = new SuperuserCodeProblem();
		problem.Line = line;
		problem.Column = column;
		problem.Message = diagnostic.Message;
		return problem;
	}
}

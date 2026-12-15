/// <summary>
/// Compiles effect scripts: tokens, then instructions, then checks. Never throws, whatever the input. An effect that
/// couldn't draw a 32-letter name within one render's work is refused here, so the editor says so on save.
/// </summary>
public static class SuperuserPrefixEffectCompiler
{
	public static SuperuserPrefixEffectCompilation Compile( string source )
	{
		source = (source ?? "").Replace( "\r\n", "\n" );
		var diagnostics = new List<SuperuserPrefixEffectDiagnostic>();
		var tokens = SuperuserPrefixEffectLexer.Tokenize( source, diagnostics );
		var maximum = SuperuserPrefixEffectProgram.MaximumSourceLength;
		if ( source.Length > maximum )
		{
			diagnostics.Add( new SuperuserPrefixEffectDiagnostic( $"an effect can be at most {maximum} characters long", maximum, source.Length - maximum ) );
			return new SuperuserPrefixEffectCompilation( source, tokens, diagnostics, null );
		}

		var code = SuperuserPrefixEffectParser.Parse( source, tokens, diagnostics );
		var checker = SuperuserPrefixEffectChecker.Check( code, diagnostics );
		if ( diagnostics.Count == 0 && code.Count > SuperuserPrefixEffectProgram.MaximumInstructions )
			diagnostics.Add( new SuperuserPrefixEffectDiagnostic( "this effect does too much work for one letter; simplify it", 0, Math.Max( 1, source.Length ) ) );
		Sort( diagnostics );
		var program = diagnostics.Count == 0 ? new SuperuserPrefixEffectProgram( source, code, checker ) : null;
		if ( program is not null && program.LetterCost * SuperuserPrefixEffectProgram.PlannedLetters > SuperuserPrefixEffectProgram.MaximumWork )
		{
			diagnostics.Add( new SuperuserPrefixEffectDiagnostic( SuperuserPrefixEffectProgram.TooCostly, 0, Math.Max( 1, source.Length ) ) );
			program = null;
		}

		return new SuperuserPrefixEffectCompilation( source, tokens, diagnostics, program );
	}

	// Stable insertion sort by position (at most a few dozen problems)
	static void Sort( List<SuperuserPrefixEffectDiagnostic> diagnostics )
	{
		for ( var index = 1; index < diagnostics.Count; index++ )
		{
			var diagnostic = diagnostics[index];
			var at = index - 1;
			while ( at >= 0 && diagnostics[at].Start > diagnostic.Start )
			{
				diagnostics[at + 1] = diagnostics[at];
				at--;
			}

			diagnostics[at + 1] = diagnostic;
		}
	}
}

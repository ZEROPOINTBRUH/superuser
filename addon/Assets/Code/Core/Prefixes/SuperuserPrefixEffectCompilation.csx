/// <summary>What compiling a script gave: tokens for colouring, problems to show (in source order), and a program when there are none.</summary>
public sealed class SuperuserPrefixEffectCompilation
{
	public string Source { get; private set; }
	public SuperuserPrefixEffectTokens Tokens { get; private set; }
	public List<SuperuserPrefixEffectDiagnostic> Diagnostics { get; private set; }

	/// <summary>Null when there were problems.</summary>
	public SuperuserPrefixEffectProgram Program { get; private set; }

	public bool Succeeded => Program is not null;

	public SuperuserPrefixEffectCompilation( string source, SuperuserPrefixEffectTokens tokens, List<SuperuserPrefixEffectDiagnostic> diagnostics,
		SuperuserPrefixEffectProgram program )
	{
		Source = source;
		Tokens = tokens;
		Diagnostics = diagnostics;
		Program = program;
	}
}

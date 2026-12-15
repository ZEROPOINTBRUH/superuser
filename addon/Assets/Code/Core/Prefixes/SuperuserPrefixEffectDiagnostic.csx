/// <summary>A problem in an effect script: a plain-English message and the exact characters to underline.</summary>
public sealed class SuperuserPrefixEffectDiagnostic
{
	public string Message { get; private set; }
	public int Start { get; private set; }
	public int Length { get; private set; }

	public SuperuserPrefixEffectDiagnostic( string message, int start, int length )
	{
		Message = message;
		Start = start;
		Length = length;
	}

	/// <summary>The 1-based line the problem starts on.</summary>
	public int Line( string source )
	{
		var line = 1;
		var end = Math.Min( Start, source.Length );
		for ( var index = 0; index < end; index++ )
			if ( source[index] == '\n' ) line++;
		return line;
	}

	public string Describe( string source ) => $"line {Line( source )}: {Message}";
}

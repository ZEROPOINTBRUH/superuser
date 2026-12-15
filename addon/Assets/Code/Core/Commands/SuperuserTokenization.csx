/// <summary>What <see cref="SuperuserTokenizer"/> made of a line: every token, or an error and none.</summary>
public sealed class SuperuserTokenization
{
	/// <summary>Decoded tokens, including empty quoted ones; empty on error.</summary>
	public List<string> Tokens { get; private set; }

	/// <summary>Why the line was refused, in plain words; null on success.</summary>
	public string Error { get; private set; }

	public bool IsSuccess => Error is null;

	public SuperuserTokenization( List<string> tokens, string error )
	{
		Tokens = tokens;
		Error = error;
	}
}

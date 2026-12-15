/// <summary>A command's arguments, parsed: all values, or an error in plain words and none. Parsing grants no authority.</summary>
public sealed class SuperuserParseResult
{
	/// <summary>The values; null on error.</summary>
	public SuperuserArguments Arguments { get; private set; }

	/// <summary>What was wrong, for the caller; null on success.</summary>
	public string Error { get; private set; }

	/// <summary>Up to 16 players an ambiguous name matched, by Steam ID, for the caller to pick from.</summary>
	public List<SuperuserPlayerCandidate> PlayerChoices { get; private set; }

	public bool IsSuccess => Error is null;

	public SuperuserParseResult( SuperuserArguments arguments, string error, List<SuperuserPlayerCandidate> playerChoices )
	{
		Arguments = arguments;
		Error = error;
		PlayerChoices = playerChoices;
	}
}

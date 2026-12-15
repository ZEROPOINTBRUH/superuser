/// <summary>
/// What to offer at the caret: replace text[ReplaceStart, ReplaceEnd) with one of <see cref="Suggestions"/> (already
/// quoted when needed), and show <see cref="Hint"/> (the usage) and <see cref="ArgumentHint"/> (the argument being typed).
/// </summary>
public sealed class SuperuserCompletionResult
{
	public int ReplaceStart { get; private set; }
	public int ReplaceEnd { get; private set; }
	public List<string> Suggestions { get; private set; }

	/// <summary>Usage of the command being typed (`ban <target> <length> [reason...]`); empty before a command is known.</summary>
	public string Hint { get; private set; }

	/// <summary>Help for the argument at the caret (`length: How long. (a duration like 30m, 2h, 7d, or perm)`); may be empty.</summary>
	public string ArgumentHint { get; private set; }

	/// <summary>Index of the argument at the caret in the command's arguments; -1 on the command name or past the end.</summary>
	public int ArgumentIndex { get; private set; }

	public SuperuserCompletionResult( int replaceStart, int replaceEnd, List<string> suggestions, string hint, string argumentHint, int argumentIndex )
	{
		ReplaceStart = replaceStart;
		ReplaceEnd = replaceEnd;
		Suggestions = suggestions;
		Hint = hint;
		ArgumentHint = argumentHint;
		ArgumentIndex = argumentIndex;
	}
}

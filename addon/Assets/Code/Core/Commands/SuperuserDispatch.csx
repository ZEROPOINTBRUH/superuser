/// <summary>
/// A command line checked against the caller's rank: ready to run (the command, who registered it, its arguments and
/// the players it acts on), or refused with an outcome and the reason in plain words.
/// </summary>
public sealed class SuperuserDispatch
{
	public SuperuserCommandDescriptor Command { get; private set; }

	/// <summary>Who registered the command: "superuser" or a module id.</summary>
	public string Owner { get; private set; }

	public SuperuserArguments Arguments { get; private set; }

	/// <summary>The Steam IDs the player arguments named, in argument order.</summary>
	public List<string> Targets { get; private set; }

	/// <summary>"" when ready; else an audit outcome: invalid, denied or notfound.</summary>
	public string Outcome { get; private set; }

	/// <summary>Why it was refused; "" when ready.</summary>
	public string Message { get; private set; }

	/// <summary>Players an ambiguous name could mean, for the caller to pick from.</summary>
	public List<SuperuserPlayerCandidate> Choices { get; private set; }

	public bool IsReady => Outcome == "";

	SuperuserDispatch( SuperuserCommandDescriptor command, string owner, SuperuserArguments arguments, List<string> targets, string outcome,
		string message, List<SuperuserPlayerCandidate> choices )
	{
		Command = command;
		Owner = owner;
		Arguments = arguments;
		Targets = targets;
		Outcome = outcome;
		Message = message;
		Choices = choices;
	}

	public static SuperuserDispatch Ready( SuperuserCommandDescriptor command, string owner, SuperuserArguments arguments, List<string> targets )
		=> new SuperuserDispatch( command, owner, arguments, targets, "", "", new List<SuperuserPlayerCandidate>() );

	/// <summary>Refused; <c>command</c> may be null when none was found.</summary>
	public static SuperuserDispatch Refused( SuperuserCommandDescriptor command, string outcome, string message, List<SuperuserPlayerCandidate> choices )
		=> new SuperuserDispatch( command, "", null, new List<string>(), outcome, message, choices ?? new List<SuperuserPlayerCandidate>() );
}

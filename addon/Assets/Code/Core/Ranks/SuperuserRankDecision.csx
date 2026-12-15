/// <summary>The answer to "may A do P (to B)": the outcome, a reason in plain words, and both immunity levels.</summary>
public sealed class SuperuserRankDecision
{
	public SuperuserRankOutcome Outcome { get; private set; }
	public string Reason { get; private set; }

	/// <summary>The actor's immunity (owners 100, the server console above everyone).</summary>
	public int ActorImmunity { get; private set; }

	/// <summary>The target's immunity; 0 when there is no target.</summary>
	public int TargetImmunity { get; private set; }

	public bool IsAllowed => Outcome == SuperuserRankOutcome.Allowed;

	public SuperuserRankDecision( SuperuserRankOutcome outcome, string reason, int actorImmunity, int targetImmunity )
	{
		Outcome = outcome;
		Reason = reason;
		ActorImmunity = actorImmunity;
		TargetImmunity = targetImmunity;
	}
}

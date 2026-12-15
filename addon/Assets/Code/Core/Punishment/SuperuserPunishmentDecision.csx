/// <summary>What to do and why, in plain words; or, when not allowed, why not.</summary>
public sealed class SuperuserPunishmentDecision
{
	public bool IsAllowed { get; private set; }
	public string Reason { get; private set; }

	/// <summary>The punishment to apply; null when not allowed.</summary>
	public SuperuserPunishmentStep Step { get; private set; }

	/// <summary>Which offence this is under its template (1 = first); 0 when no template applies.</summary>
	public int Offence { get; private set; }

	public SuperuserPunishmentDecision( bool isAllowed, string reason, SuperuserPunishmentStep step, int offence )
	{
		IsAllowed = isAllowed;
		Reason = reason;
		Step = step;
		Offence = offence;
	}
}

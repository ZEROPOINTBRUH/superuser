/// <summary>
/// The score for one joining player against the banned account they resemble most, with the evidence rows that make
/// it up. <see cref="Summary"/> is one line for staff.
/// </summary>
public sealed class SuperuserEvasionResult
{
	public int Score { get; private set; }
	public SuperuserEvasionTier Tier { get; private set; }

	/// <summary>What to do on its own (only meaningful at the action tier).</summary>
	public SuperuserEvasionAction Action { get; private set; }

	/// <summary>The banned account the evidence points to; empty when none.</summary>
	public string BannedSteamId { get; private set; }

	public List<SuperuserEvasionEvidence> Evidence { get; private set; }
	public string Summary { get; private set; }

	public SuperuserEvasionResult( int score, SuperuserEvasionTier tier, SuperuserEvasionAction action, string bannedSteamId,
		List<SuperuserEvasionEvidence> evidence, string summary )
	{
		Score = score;
		Tier = tier;
		Action = action;
		BannedSteamId = bannedSteamId;
		Evidence = evidence;
		Summary = summary;
	}
}

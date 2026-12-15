/// <summary>One row of a ban-evasion score's evidence: the signal, what it added and the detail behind it. Plain data, filled by the menu's data feed.</summary>
public sealed class SuperuserMenuEvidence
{
	/// <summary>The signal ("Family-share owner banned").</summary>
	public string Signal { get; set; } = "";

	/// <summary>The points it added to the score.</summary>
	public int Points { get; set; }

	/// <summary>What was seen ("Owner 7656… banned 3 days ago: cheating").</summary>
	public string Detail { get; set; } = "";
}

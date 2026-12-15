/// <summary>One edit recorded on a moderation record (its reason or end changed after it was issued).</summary>
public sealed class SuperuserMenuEdit
{
	/// <summary>"reason" or "expires".</summary>
	public string Field { get; set; } = "";

	public string From { get; set; } = "";
	public string To { get; set; } = "";

	/// <summary>Who made the edit ("Server" for the console).</summary>
	public string ActorName { get; set; } = "";

	/// <summary>When the edit was made (UTC ticks).</summary>
	public long AtTicks { get; set; }
}

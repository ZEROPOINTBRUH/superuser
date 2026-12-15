/// <summary>
/// A player the server keeps rank data for (online or not): their rank, when a temporary rank ends, and the permission
/// keys allowed or denied to them directly (in the "user" details; the "members" list gives only how many).
/// Plain data, answered in <see cref="SuperuserMenuPage"/>s.
/// </summary>
public sealed class SuperuserMenuRankMember
{
	public string SteamId { get; set; } = "";

	/// <summary>Their last known name ("" when never seen).</summary>
	public string Name { get; set; } = "";

	/// <summary>Their rank's key ("player" for none).</summary>
	public string Rank { get; set; } = "player";

	/// <summary>When the rank ends (UTC ticks); 0 for a permanent one.</summary>
	public long ExpiresTicks { get; set; }

	/// <summary>How many keys are allowed or denied to them directly.</summary>
	public int Direct { get; set; }

	/// <summary>The keys allowed, and denied, to them directly (these win over every rank).</summary>
	public List<string> Allowed { get; set; } = new List<string>();
	public List<string> Denied { get; set; } = new List<string>();
}

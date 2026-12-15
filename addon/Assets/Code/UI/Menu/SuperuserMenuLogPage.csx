/// <summary>
/// One page of a log, newest first, as the host answered a <see cref="SuperuserMenuLogQuery"/>. Plain data, kept by
/// the menu's data provider: the same query gets the same page object back, updated in place when the answer comes.
/// </summary>
public sealed class SuperuserMenuLogPage
{
	/// <summary>Entries a page.</summary>
	public const int PageSize = 20;

	/// <summary>What it answers.</summary>
	public SuperuserMenuLogQuery Query { get; set; } = new SuperuserMenuLogQuery();

	/// <summary>"pending" until the host answers, then "ok" or "failed" (<see cref="Problem"/> says why).</summary>
	public string State { get; set; } = "pending";

	public string Problem { get; set; } = "";

	/// <summary>At most <see cref="PageSize"/> entries, newest first.</summary>
	public List<SuperuserMenuLogEntry> Entries { get; set; } = new List<SuperuserMenuLogEntry>();

	/// <summary>How many pages the filters match (at least 1).</summary>
	public int Pages { get; set; } = 1;

	/// <summary>A new number each time an answer is written into it (<see cref="SuperuserMenuData.LogAnswered"/>): screens redraw only then.</summary>
	public int Stamp { get; set; }

	/// <summary>When it was asked for (RealTime.Now).</summary>
	public float AskedAt { get; set; }
}

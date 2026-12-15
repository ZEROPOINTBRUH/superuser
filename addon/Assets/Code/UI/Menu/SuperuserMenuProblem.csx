/// <summary>
/// Something that needs an admin now (Home lists these first): a waiting report, a damaged data file read from its
/// backup, a module that failed to start. Plain data, kept in <see cref="SuperuserMenuData"/> by its feed.
/// </summary>
public sealed class SuperuserMenuProblem
{
	/// <summary>Stable while the problem lasts (a re-sent list keeps it).</summary>
	public string Id { get; set; } = "";

	/// <summary>"red" (something is broken or lost) or "amber" (something waits for an admin).</summary>
	public string Severity { get; set; } = "amber";

	/// <summary>One line saying what is wrong ("2 reports waiting").</summary>
	public string Title { get; set; } = "";

	/// <summary>What it means or what to do, one sentence; may be "".</summary>
	public string Detail { get; set; } = "";

	/// <summary>The section that deals with it and the thing to show there (<see cref="SuperuserMenuSection.Open"/>); "" for none.</summary>
	public string Section { get; set; } = "";
	public string Key { get; set; } = "";
}

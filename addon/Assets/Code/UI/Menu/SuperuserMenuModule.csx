/// <summary>
/// One module installed on the server, as the menu shows it. A module's own section (<see cref="SuperuserMenuSection.Module"/>)
/// is in the rail only while its module runs. The data's Modules() snapshot (for the rail) and the "modules" list carry
/// the summary; the "module" details add what it added, its errors and website. Plain data.
/// </summary>
public sealed class SuperuserMenuModule
{
	public string Id { get; set; } = "";
	public string Title { get; set; } = "";
	public string Version { get; set; } = "";
	public string Author { get; set; } = "";

	/// <summary>Whether it is running now.</summary>
	public bool Running { get; set; }

	/// <summary>Why it isn't running ("needs canticheat 2.0"); "" when it runs or was turned off.</summary>
	public string Problem { get; set; } = "";

	/// <summary>One sentence: what it does.</summary>
	public string Description { get; set; } = "";

	/// <summary>"bundled" (comes with Superuser) or "workshop" (another addon carries it).</summary>
	public string Source { get; set; } = "bundled";

	/// <summary>Whether it is switched on (it may still have failed to start: see <see cref="Problem"/>).</summary>
	public bool Enabled { get; set; }

	/// <summary>The ids of the modules it needs.</summary>
	public List<string> Requires { get; set; } = new List<string>();

	/// <summary>What it added while running, counted in words ("3 commands, 1 permission, 1 section"; "" while it isn't running).</summary>
	public string Added { get; set; } = "";

	/// <summary>What it added while running, in its details ("module"): command names, permission keys, and the ids of its menu sections.</summary>
	public List<string> Commands { get; set; } = new List<string>();
	public List<string> Permissions { get; set; } = new List<string>();
	public List<string> Sections { get; set; } = new List<string>();

	/// <summary>Errors from its last start or run, newest first (at most 16).</summary>
	public List<string> Errors { get; set; } = new List<string>();

	/// <summary>Where its author documents it ("" for none).</summary>
	public string Website { get; set; } = "";
}

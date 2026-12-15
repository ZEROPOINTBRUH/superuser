/// <summary>
/// What the menu knows about one command beyond its descriptor: the module it belongs to (the Commands section groups
/// by it) and when running it can't be undone, so the menu asks first. Plain data, set by a feed
/// (<see cref="SuperuserMenuData.SetCommandInfo"/>).
/// </summary>
public sealed class SuperuserMenuCommandInfo
{
	/// <summary>The command's name (its key, as in its descriptor).</summary>
	public string Name { get; set; } = "";

	/// <summary>The id of the module that registered it; "" for Superuser's own.</summary>
	public string Module { get; set; } = "";

	/// <summary>
	/// When the menu asks before running it, because it can't be undone: "always" (kick), "perm" (only when a duration
	/// argument is permanent or left out: ban), or "" never (an Undo follows instead).
	/// </summary>
	public string Confirm { get; set; } = "";
}

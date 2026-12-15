/// <summary>
/// The menu's hold on one section: the section, the panel it was built into (made the first time it shows, then
/// kept), its rail entry, and the window it was popped out into (null while it lives in the main window).
/// </summary>
public sealed class SuperuserMenuSlot
{
	public SuperuserMenuSlot( SuperuserMenuSection section, string id, int order )
	{
		Section = section;
		Id = id;
		Order = order;
	}

	public SuperuserMenuSection Section { get; private set; }

	/// <summary>The section's id, read once.</summary>
	public string Id { get; private set; }

	/// <summary>Its place in the rail, read once.</summary>
	public int Order { get; private set; }

	/// <summary>Whether it threw and was stopped (its panel says so; nothing of it is called again).</summary>
	public bool Broken { get; set; }

	/// <summary>The section's panel; null until it first shows.</summary>
	public Sandbox.UI.Panel Body { get; set; }

	/// <summary>Its rail entry.</summary>
	public Sandbox.UI.Panel RailEntry { get; set; }

	/// <summary>Whether its window, popped out for the first time, still waits to be put beside the main window.</summary>
	public bool PlaceWanted { get; set; }

	/// <summary>Its own window while popped out; null while it lives in the main window.</summary>
	public SuperuserWindow Window { get; set; }

	/// <summary>Whether it is on screen now (told Shown, not yet Hidden).</summary>
	public bool Showing { get; set; }

	/// <summary>Whether the admin may see it now (permission, its module running): its rail entry shows.</summary>
	public bool Allowed { get; set; }

	public bool PoppedOut => Window is not null && Window.IsValid();
}

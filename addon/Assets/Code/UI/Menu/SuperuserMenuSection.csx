/// <summary>
/// One section of the admin menu (Home, Players, Bans, …, or a module's own): a class with a public parameterless
/// constructor deriving from this, found among the loaded scripts when the menu is built (no list to edit). The rail
/// shows every section whose <see cref="Permission"/> the admin has, in <see cref="Order"/>.
/// The menu makes one instance per section, the first time it is shown, and calls <see cref="Build"/> once with the
/// panel to fill; that panel stays the section's for good: popping the section out into its own window moves the
/// same panel there (nothing is rebuilt, state is kept), closing the window moves it back.
/// Members name only engine types, so a module in any addon can derive from it. Reach the menu's data and requests
/// from any panel inside the section with <see cref="SuperuserMenuSections"/> (Data, Run, Go).
/// </summary>
public class SuperuserMenuSection
{
	/// <summary>A unique lowercase key: the built-in sections use home, players, bans, commands, settings, ranks, logs, storage, modules; a module's section uses its module id.</summary>
	public virtual string Id() => "";

	/// <summary>Its name in the rail, the palette and its window's title bar ("Players").</summary>
	public virtual string Title() => Id();

	/// <summary>Its rail icon: an icon name (<see cref="SuperuserIcons"/>, "person").</summary>
	public virtual string Icon() => "";

	/// <summary>
	/// Where it sits in the rail, smallest first. Built-in: home 0, players 10, bans 20, commands 30, settings 40,
	/// ranks 45, logs 50, storage 55, modules 60.
	/// </summary>
	public virtual int Order() => 100;

	/// <summary>Rail heading. Built-in bands: Play, Moderation, Server, Modules.</summary>
	public virtual string RailGroup()
	{
		var order = Order();
		if ( order < 20 ) return "Play";
		if ( order < 40 ) return "Moderation";
		if ( order < 60 ) return "Server";
		return "Modules";
	}

	/// <summary>
	/// The permission key it needs (e.g. <c>admin.bans.view</c>), or several separated by '|' of which any one will do
	/// (at most 8); "" shows it to every admin.
	/// </summary>
	public virtual string Permission() => "";

	/// <summary>The id of the module it belongs to: shown only while that module runs on the host; "" for Superuser's own.</summary>
	public virtual string Module() => "";

	/// <summary>Its window's size when it first pops out (UI units); it is remembered after that.</summary>
	public virtual float PopWidth() => 720f;

	public virtual float PopHeight() => 520f;

	/// <summary>Fills <paramref name="body"/> (a column that fills the section's area) once; called the first time the section is shown.</summary>
	public virtual void Build( Sandbox.UI.Panel body )
	{
	}

	/// <summary>It came on screen (picked in the rail, its window shown, the menu opened on it): refresh what it shows.</summary>
	public virtual void Shown()
	{
	}

	/// <summary>It left the screen (another section picked, the menu closed and it isn't pinned).</summary>
	public virtual void Hidden()
	{
	}

	/// <summary>
	/// Once a frame while it is on screen, also while pinned with the menu closed (keep that light: compare the data's
	/// Version and rebuild only on a change; live numbers 2-4 times a second).
	/// </summary>
	public virtual void Update()
	{
	}

	/// <summary>Escape: back out one level inside the section (close a detail, clear a search); false when there is nothing to back out of (the menu then closes).</summary>
	public virtual bool Back() => false;

	/// <summary>Show the thing <paramref name="key"/> names (a player's SteamID, a setting's key), as the palette or another section asks; "" just shows the section.</summary>
	public virtual void Open( string key )
	{
	}
}

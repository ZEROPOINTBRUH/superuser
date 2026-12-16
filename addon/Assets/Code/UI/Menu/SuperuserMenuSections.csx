/// <summary>
/// What a section's panels reach of the menu around them, from any panel inside the menu (the main window or a
/// popped-out section's window): its data, requests to the host, and the other sections. Each call walks up
/// the panel's parents (bounded, no allocation); look things up per build or click, not per frame.
/// </summary>
public static class SuperuserMenuSections
{
	/// <summary>The menu holding <paramref name="anyPanel"/>; null when it isn't inside one.</summary>
	public static SuperuserMenuRoot Root( Sandbox.UI.Panel anyPanel )
	{
		var at = anyPanel;
		for ( int level = 0; at is not null && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( at is SuperuserMenuRoot root ) return root;
			at = at.Parent;
		}
		return null;
	}

	/// <summary>The menu's data; empty data outside a menu (never null).</summary>
	public static SuperuserMenuData Data( Sandbox.UI.Panel anyPanel )
	{
		var root = Root( anyPanel );
		return root is null ? new SuperuserMenuData() : root.Data;
	}

	/// <summary>Asks the host to run <paramref name="commandLine"/> quietly (no toast); the request's id (0 when nothing was sent). Watch it with Data(…).Result( id ).</summary>
	public static int Run( Sandbox.UI.Panel anyPanel, string commandLine )
	{
		var root = Root( anyPanel );
		return root is null ? 0 : root.Data.Run( commandLine );
	}

	/// <summary>
	/// Runs a change on the host with the menu's feedback: a pending toast, then <paramref name="doneText"/> ("Gagged
	/// Moe for 30 min"; "" for the host's answer) with Undo running <paramref name="undoLines"/> (command lines,
	/// '\n' between them; "" for no Undo), or the host's reason when it failed. Returns the request's id (0: nothing sent).
	/// </summary>
	public static int Change( Sandbox.UI.Panel anyPanel, string commandLine, string doneText, string undoLines )
	{
		var root = Root( anyPanel );
		return root is null ? 0 : root.Change( commandLine, doneText, undoLines );
	}

	/// <summary>Shows section <paramref name="section"/> (where it is: the main window, or its own window brought to the front) and in it <paramref name="key"/> ("" just the section).</summary>
	public static void Go( Sandbox.UI.Panel anyPanel, string section, string key )
	{
		var root = Root( anyPanel );
		if ( root is not null ) root.Go( section, key );
	}

	/// <summary>Show a player's profile above the current section, with the same access as Players.</summary>
	public static void PlayerWindow( Sandbox.UI.Panel panel, string steamId )
	{
		var root = Root( panel );
		if ( root is null ) return;
		foreach ( var slot in root.Slots )
		{
			if ( slot.Allowed && slot.Section is SuperuserPlayersSection players )
			{
				players.OpenWindow( panel, steamId );
				return;
			}
		}
	}

	/// <summary>Puts a window a section opened of its own (a player's profile) on the menu, opening and closing with it (<see cref="SuperuserMenuRoot.Adopt"/>).</summary>
	public static void Adopt( Sandbox.UI.Panel anyPanel, SuperuserWindow window )
	{
		var root = Root( anyPanel );
		if ( root is not null ) root.Adopt( window );
	}

	/// <summary>Whether the menu is open (false while only pinned windows show).</summary>
	public static bool MenuOpen( Sandbox.UI.Panel anyPanel )
	{
		var root = Root( anyPanel );
		return root is not null && root.IsOpen;
	}
}

/// <summary>
/// A player's right-click menu (a table row, a linked account): their avatar and name, Open profile, Copy Steam ID and
/// Copy name, then only the actions this admin may use on them (the host's own list), each command only in its row's
/// tooltip. Kick, gag, warn, ban and note need a reason, so they open the profile with that action armed; ungag and
/// unban run at once with Undo; Screenshot and Screenshots open the viewer. When the host refuses every action on them,
/// one dimmed row says why.
/// </summary>
public static class SuperuserPlayerMenu
{
	const int MostActions = 16;

	/// <summary>
	/// Fills <paramref name="menu"/> for the player; <paramref name="arm"/> is told an action that needs a reason,
	/// <paramref name="open"/> the Steam ID to show.
	/// </summary>
	public static void Fill( SuperuserContextMenu menu, Sandbox.UI.Panel anyPanel, SuperuserMenuPlayer player, System.Action<string> arm,
		System.Action<string> open )
	{
		var steamId = player.SteamId;
		var name = player.Name;
		var actions = player.Actions;
		var refused = player.Refused;
		menu.AddPlayerHeading( steamId, name );
		System.Action profile = () => { open( steamId ); };
		menu.Add( "person", SuperuserLocale.Text( "Open profile" ), "", true, "", profile );
		System.Action copyId = () => { Copy( anyPanel, SuperuserLocale.Text( "Steam ID" ), steamId ); };
		menu.Add( "copy", SuperuserLocale.Text( "Copy Steam ID" ), "", true, "", copyId );
		System.Action copyName = () => { Copy( anyPanel, SuperuserLocale.Text( "Name" ), name ); };
		menu.Add( "copy", SuperuserLocale.Text( "Copy name" ), "", name != "", SuperuserLocale.Text( "No name known" ), copyName );
		var list = actions ?? new List<string>();
		if ( list.Count == 0 && (refused ?? "") == "" ) return;
		menu.AddSeparator();
		if ( list.Count == 0 )
		{
			menu.Add( "lock", SuperuserLocale.Text( "No actions" ), "", false, SuperuserLocale.Text( "You can't act on this player" ) + ": " + refused, null );
			return;
		}
		for ( int i = 0; i < list.Count && i < MostActions; i++ ) Action( menu, anyPanel, player, list[i], arm );
	}

	static void Action( SuperuserContextMenu menu, Sandbox.UI.Panel anyPanel, SuperuserMenuPlayer player, string action, System.Action<string> arm )
	{
		var steamId = player.SteamId;
		var label = SuperuserPlayersText.ActionName( action );
		var icon = SuperuserPlayersText.ActionIcon( action );
		// Screenshots open the viewer at once: a new one from their machine, or the kept ones
		if ( action == "screenshot" || action == "screenshots" )
		{
			System.Action shot = () => { Shot( anyPanel, action, steamId, "" ); };
			menu.Add( icon, label, "/" + action + " " + steamId, true, "", shot );
			return;
		}
		if ( SuperuserPlayersText.IsTeleport( action ) )
		{
			var who = player.Name != "" ? player.Name : steamId;
			System.Action move = () => { Teleport( anyPanel, action, steamId, who ); };
			menu.Add( icon, label, "/" + action + " " + steamId, true, "", move );
			return;
		}
		if ( action == "ungag" || action == "unban" )
		{
			var line = action + " " + steamId;
			System.Action now = () => { Lift( anyPanel, action, player ); };
			menu.Add( icon, label, "/" + line, true, "", now );
			return;
		}
		System.Action armed = () => { arm( action ); };
		menu.Add( icon, label + "…", "/" + SuperuserPlayersText.Command( action, steamId, "<length>", "<reason>" ), true, "", armed );
	}

	/// <summary>Bring, Go to or Return now, with Undo (Return puts back whoever moved).</summary>
	public static void Teleport( Sandbox.UI.Panel anyPanel, string action, string steamId, string who )
	{
		var done = (action == "bring" ? "Brought " : action == "goto" ? "Went to " : "Returned ") + who;
		SuperuserMenuSections.Change( anyPanel, action + " " + steamId, done, SuperuserPlayersText.TeleportUndo( action, steamId ) );
	}

	// Ungag and unban from the menu: run now; Undo puts it back for what was left of it, with its reason
	static void Lift( Sandbox.UI.Panel anyPanel, string action, SuperuserMenuPlayer player )
	{
		var ban = action == "unban";
		var who = player.Name != "" ? player.Name : player.SteamId;
		var done = (ban ? "Unbanned " : "Ungagged ") + who;
		var left = SuperuserPlayerActions.Remaining( ban ? player.BanEndsTicks : player.GagEndsTicks );
		var undo = SuperuserPlayersText.Command( ban ? "ban" : "gag", player.SteamId, left, ban ? player.BanReason : player.GagReason );
		SuperuserMenuSections.Change( anyPanel, action + " " + player.SteamId, done, undo );
	}

	/// <summary>Opens the screenshot viewer: <c>screenshot</c> asks their machine for one now (with an optional reason), <c>screenshots</c> shows their newest kept one.</summary>
	public static void Shot( Sandbox.UI.Panel anyPanel, string action, string steamId, string reason )
	{
		if ( action == "screenshot" ) SuperuserScreenshotViewer.Take( anyPanel, steamId, reason );
		else SuperuserScreenshotViewer.Open( anyPanel, steamId, "" );
	}

	/// <summary>
	/// Scripts can't reach the clipboard: the text shows selected in a field by the cursor, for Ctrl+C. A press outside or
	/// Escape closes it.
	/// </summary>
	public static void Copy( Sandbox.UI.Panel anyPanel, string what, string text )
	{
		var popover = SuperuserPopover.At( anyPanel, Mouse.Position );
		popover.StyleSheet.Load( "/Code/UI/Players/SuperuserPlayers.scss" );
		popover.AddClass( "players-copy" );
		popover.AddChild( new Sandbox.UI.Label( what ) ).AddClass( "players-copy-title" );
		var field = popover.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "superuser-field" );
		field.AddClass( "players-copy-field" );
		field.Text = text ?? "";
		popover.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Press Ctrl+C to copy" ) ) ).AddClass( "players-copy-hint" );
		field.Focus();
		var label = field.Children.OfType<Sandbox.UI.Label>().FirstOrDefault();
		if ( label is not null ) label.SetSelection( 0, field.Text.Length );
	}
}

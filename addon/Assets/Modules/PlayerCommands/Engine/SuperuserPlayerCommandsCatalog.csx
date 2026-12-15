/// <summary>The player commands' permissions and commands, registered when the module starts.</summary>
public static class SuperuserPlayerCommandsCatalog
{
	public const string Prefix = "playercommands.";

	public static void Register()
	{
		Permission( "slay", "Slay", "Kill a player.", "admin" );
		Permission( "slap", "Slap", "Knock a player about, with some damage.", "moderator" );
		Permission( "ignite", "Ignite", "Set a player on fire, and put them out.", "admin" );
		Permission( "freeze", "Freeze", "Freeze and unfreeze players.", "moderator" );
		Permission( "jail", "Jail", "Jail and free players.", "moderator" );
		Permission( "teleport", "Teleport", "Bring, go to, send, teleport and return players.", "moderator" );
		Permission( "spectate", "Spectate", "Watch a player through your camera.", "moderator" );
		Permission( "respawn", "Respawn", "Respawn a player.", "moderator" );
		Permission( "unstuck", "Unstuck", "Move a stuck player to a free spot.", "moderator" );
		Permission( "strip", "Strip weapons", "Take every weapon a player holds.", "moderator" );
		Permission( "god", "God mode", "Turn a player's god mode on and off.", "admin" );
		Permission( "health", "Health and armour", "Set a player's health and armour.", "admin" );
		Permission( "cleanup", "Cleanup", "Clean up the map or one player's things.", "moderator" );
		Permission( "undospawns", "Undo spawns", "Take back a player's latest spawns.", "moderator" );
		Permission( "map", "Map change", "Change the map or restart it.", "admin" );
		Permission( "lock", "Lock and whitelist", "Lock the server and manage its whitelist.", "admin" );
		Permission( "lock.bypass", "Join when locked", "Join while the server is locked or whitelisted.", "moderator" );
		Permission( "announce", "Announce", "Announce something to everyone.", "admin" );
		Permission( "schedule", "Schedule", "Schedule restarts, map changes and announcements.", "admin" );
		Superuser.Setting( SuperuserPlayerCommandsFires.DamageSetting, "number", "5", 0, 50, "", "Ignite", "", "Burn damage",
			"Damage a second a player set on fire with /ignite takes; 0 burns without hurting.", false );
		foreach ( var command in Body() ) Superuser.Command( command );
		foreach ( var command in Moves() ) Superuser.Command( command );
		foreach ( var command in Server() ) Superuser.Command( command );
	}

	static void Permission( string name, string title, string description, string defaultRank )
	{
		Superuser.Permission( Prefix + name, title, description, defaultRank );
	}

	static List<SuperuserCommandDescriptor> Body()
	{
		return new List<SuperuserCommandDescriptor>
		{
			Change( "slay", "slay", "Kill a player." ).Argument( Target() ),
			Change( "slap", "slap", "Knock a player about, with some damage if you like." ).Argument( Target() )
				.Argument( SuperuserArgumentDescriptor.Integer( "damage", "Damage to do; 0 by default." ).Between( 0, 100 ).Optional() ),
			Change( "ignite", "ignite", "Set a player on fire for a while." ).Argument( Target() )
				.Argument( SuperuserArgumentDescriptor.Integer( "seconds", "How long they burn; 10 by default." ).Between( 1, 60 ).Optional() ),
			Change( "extinguish", "ignite", "Put out a burning player." ).Argument( Target() ),
			Change( "god", "god", "Make a player take no damage." ).Argument( Self() ),
			Change( "ungod", "god", "Let a player take damage again." ).Argument( Self() ),
			Change( "hp", "health", "Set a player's health." ).Argument( Amount( "health", 1 ) ).Argument( Self() ),
			Change( "armour", "health", "Set a player's armour." ).Argument( Amount( "armour", 0 ) ).Argument( Self() ).Alias( "armor" ),
			Change( "strip", "strip", "Take every weapon a player holds." ).Argument( Target() ),
			Change( "respawn", "respawn", "Respawn a player at a spawn point, dead or alive." ).Argument( Self() ),
		};
	}

	static List<SuperuserCommandDescriptor> Moves()
	{
		return new List<SuperuserCommandDescriptor>
		{
			Change( "freeze", "freeze", "Hold a player where they stand: no moving, shooting or tools." ).Argument( Target() ),
			Change( "unfreeze", "freeze", "Let a frozen player move again (also one who left)." ).Argument( Anyone() ),
			Change( "jail", "jail", "Lock a player in a cell where they stand; they can't get out or use tools." ).Argument( Target() ),
			Change( "unjail", "jail", "Free a jailed player and put them back where they were (also one who left)." ).Argument( Anyone() ),
			Change( "bring", "teleport", "Bring a player to you." ).Argument( Target() ),
			Change( "goto", "teleport", "Go to a player." ).Argument( Online( "target", "Who to go to." ) ),
			Change( "send", "teleport", "Send one player to another." ).Argument( Target() ).Argument( Online( "to", "Who to send them to." ) ),
			Change( "teleport", "teleport", "Move a player (or you) to where you are looking." ).Argument( Self() ).Alias( "tp" ),
			Change( "return", "teleport", "Put a player back where they were before their last teleport." ).Argument( Self() ),
			Change( "unstuck", "unstuck", "Move a player stuck in something to the nearest free spot." ).Argument( Self() ),
			Change( "spectate", "spectate", "Watch a player through your camera until you stop." ).Argument( Target() ),
			Change( "unspectate", "spectate", "Stop spectating." ),
		};
	}

	static List<SuperuserCommandDescriptor> Server()
	{
		var anyone = SuperuserArgumentDescriptor.Player( "target", "Whose spawns: an online player's exact name, or a Steam ID.", SuperuserTargetPolicy.PunitiveAnyPlayer );
		return new List<SuperuserCommandDescriptor>
		{
			Change( "cleanup", "cleanup", "Remove everything players spawned, or one player's things." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose things: their exact name or a Steam ID; leave out for the whole map.", SuperuserTargetPolicy.PunitiveOnlinePlayer ).Optional() ),
			Change( "undospawns", "undospawns", "Take back a player's latest spawns, also after they left." ).Argument( anyone )
				.Argument( SuperuserArgumentDescriptor.Integer( "count", "How many spawns; 1 by default." ).Between( 1, SuperuserPlayerCommandsSpawns.MaximumGroups ).Optional() ),
			Change( "map", "map", "Change the map (everyone reloads)." ).Argument( SuperuserArgumentDescriptor.Text( "map", "The map's package, such as facepunch.construct." ) ),
			Change( "restart", "map", "Load the current map again (everyone reloads)." ),
			Change( "lock", "lock", "Let nobody new join; players already here stay." ).Argument( SuperuserArgumentDescriptor.Remainder( "reason", "What joining players are told." ).Optional() ),
			Change( "unlock", "lock", "Let everyone join again." ),
			Change( "whitelist", "lock", "Only let listed players join: on, off, add, remove or list." )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "on, off, add, remove or list.", new List<string> { "on", "off", "add", "remove", "list" } ) )
				.Argument( SuperuserArgumentDescriptor.Player( "player", "Who to add or remove: a Steam ID, or an online player's exact name.", SuperuserTargetPolicy.AnyPlayer ).Optional() ),
			Change( "announce", "announce", "Tell everyone something, in chat and across the middle of the screen." )
				.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The announcement." ) ),
			Change( "schedule", "schedule", "Schedule a restart, a map change or an announcement." )
				.Argument( SuperuserArgumentDescriptor.Choice( "what", "restart, map or announce.", new List<string> { "restart", "map", "announce" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "when", "In how long (10m, 2h) or at a time of day in UTC (21:40)." ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "detail", "The map, or the announcement's text." ).Optional() ),
			new SuperuserCommandDescriptor( "schedules", Prefix + "schedule", "List the scheduled restarts, map changes and announcements.", SuperuserExecutionPolicy.ReadOnly ),
			Change( "unschedule", "schedule", "Cancel a scheduled action." )
				.Argument( SuperuserArgumentDescriptor.Integer( "id", "Its number from /schedules." ).Between( 1, int.MaxValue ) ),
		};
	}

	static SuperuserCommandDescriptor Change( string name, string permission, string description )
		=> new SuperuserCommandDescriptor( name, Prefix + permission, description, SuperuserExecutionPolicy.ChangesState );

	static SuperuserArgumentDescriptor Target()
		=> SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.PunitiveOnlinePlayer );

	static SuperuserArgumentDescriptor Anyone()
		=> SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID (also for players who left).", SuperuserTargetPolicy.PunitiveAnyPlayer );

	static SuperuserArgumentDescriptor Self()
		=> SuperuserArgumentDescriptor.Player( "target", "The player: their exact name or a Steam ID; leave out for yourself.", SuperuserTargetPolicy.PunitiveOnlinePlayer ).Optional();

	static SuperuserArgumentDescriptor Online( string name, string description )
		=> SuperuserArgumentDescriptor.Player( name, description + " Their exact name, or a Steam ID.", SuperuserTargetPolicy.OnlinePlayer );

	static SuperuserArgumentDescriptor Amount( string what, int minimum )
		=> SuperuserArgumentDescriptor.Integer( "amount", $"The new {what}." ).Between( minimum, 100000 );
}

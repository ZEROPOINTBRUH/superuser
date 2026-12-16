/// <summary>
/// Prefixes: staff give ranks a prefix (the default) and players their own (it wins), with a tag, colours and an
/// optional animated effect. Prefixes show before players' names on Sandbox's scoreboard and nameplates, and on a body
/// tag on their chest up close. Players never set their own. /prefix set|clear &lt;player|--rank r&gt; …, /prefixes;
/// admins (prefixes.manage) also make, edit and delete prefixes on the Prefixes page.
/// </summary>
public sealed class SuperuserPrefixesModule : SuperuserModule
{
	/// <summary>Make, edit and delete prefixes, and give them to ranks.</summary>
	public const string ManagePermission = "prefixes.manage";

	/// <summary>Give existing prefixes to players of a lower rank, or take them away.</summary>
	public const string AssignPermission = "prefixes.assign";
	public const string PlayerList = "prefixes.player";

	public const string BodyTagSetting = "prefixes.bodytag";
	public const string DistanceSetting = "prefixes.distance";
	public const string ScoreboardSetting = "prefixes.scoreboard";
	public const string NameplatesSetting = "prefixes.nameplates";
	public const string BodyTagAvatarSetting = "prefixes.bodytag_avatar";
	public const string BodyTagRoleSetting = "prefixes.bodytag_role";
	public const string BodyTagBuddySetting = "prefixes.bodytag_buddy";
	public const string BodyTagPrefixSetting = "prefixes.bodytag_prefix";
	public const string HideNameplatesSetting = "prefixes.hide_nameplates";

	public override string Id() => "prefixes";
	public override string Title() => "Prefixes";
	public override string Description() => "Staff-set prefixes before names on the scoreboard, nameplates and a body tag, with animated effects.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( ManagePermission, "Manage prefixes", "Make, edit and delete prefixes, and give them to ranks below yours (owners: any).", "admin" );
		Superuser.Permission( AssignPermission, "Assign prefixes", "Give players of a lower rank an existing prefix that no rank at or above yours wears, or take theirs away; /prefixes lists them.", "moderator" );
		Settings();
		SuperuserPrefixesCommands.Register();
		Superuser.MenuList( PlayerList, AssignPermission );
		var net = SuperuserPrefixesNet.Ensure( Game.ActiveScene );
		if ( net.Host is null ) throw new Exception( "Prefixes start only on the host." );
	}

	static void Settings()
	{
		Superuser.Setting( BodyTagSetting, "bool", "true", 0, 0, "", "Display", "", "Body tag",
			"Shows the prefix and name on other players' chests up close, never through walls.", false );
		Superuser.Setting( DistanceSetting, "integer", SuperuserPrefixesSettings.DefaultDistance.ToString(), SuperuserPrefixesSettings.LeastDistance,
			SuperuserPrefixesSettings.MostDistance, "", "Display", "", "Body tag distance", "How near a player must be for their body tag to show, in world units (about 40 a metre).", false );
		Superuser.Setting( ScoreboardSetting, "bool", "true", 0, 0, "", "Display", "", "On the scoreboard", "Shows prefixes before names on the scoreboard.", false );
		Superuser.Setting( NameplatesSetting, "bool", "true", 0, 0, "", "Display", "", "On nameplates", "Shows prefixes before names on the nameplates over players.", false );
		Superuser.Setting( BodyTagAvatarSetting, "bool", "true", 0, 0, "", "Display", "", "Avatar on body tag", "Shows the player's Steam avatar to the left of their name on the body tag.", false );
		Superuser.Setting( BodyTagRoleSetting, "bool", "true", 0, 0, "", "Display", "", "Rank above the name", "Shows the rank (OWNER, PLAYER) in small letters above the name on the body tag.", false );
		Superuser.Setting( BodyTagBuddySetting, "bool", "true", 0, 0, "", "Display", "", "Buddy mark on body tag", "Shows a mark to the right of a player's name on the body tag when you made them your buddy (Prop Protection's /buddy).", false );
		Superuser.Setting( BodyTagPrefixSetting, "bool", "true", 0, 0, "", "Display", "", "Prefix on body tag name", "Shows the prefix before the name on the body tag; off, the name shows plain.", false );
		Superuser.Setting( HideNameplatesSetting, "bool", "true", 0, 0, "", "Display", "", "Hide default nameplates", "Hides Sandbox's default overhead nameplates above players' heads.", false );
	}

	public override void Stop()
	{
		var net = SuperuserPrefixesNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Halt();
		net.GameObject.Destroy();
	}

	/// <summary>The personal override and available choices for one profile, even if the player is offline.</summary>
	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		if ( list != PlayerList || !SuperuserSteamId.IsValid( key ) || page != 0 ) return null;
		var net = SuperuserPrefixesNet.Find( Game.ActiveScene );
		if ( net is null || net.Host is null ) return null;
		return SuperuserPrefixesPlayerCommands.Choices( net.Host, caller, key );
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserPrefixesNet.Ensure( Game.ActiveScene );
		var host = net.Host;
		if ( host is null )
		{
			Superuser.Refuse( "unsupported", "Prefixes are still starting; try again in a moment." );
			return;
		}

		if ( command == "prefixes" ) SuperuserPrefixesCommands.List( host );
		else SuperuserPrefixesCommands.Run( host, caller );
	}

	public override void OnSettingChanged( string key )
	{
		var net = SuperuserPrefixesNet.Find( Game.ActiveScene );
		if ( net is not null && net.Host is not null ) net.Host.ReadSettings();
	}

	public override void OnJoin( Connection player )
	{
		var net = SuperuserPrefixesNet.Find( Game.ActiveScene );
		if ( net is not null && net.Host is not null ) net.Host.Changed();
	}

	public override void OnLeave( Connection player )
	{
		var net = SuperuserPrefixesNet.Find( Game.ActiveScene );
		if ( net is not null && net.Host is not null ) net.Host.Left( player );
	}
}

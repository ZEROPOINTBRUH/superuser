/// <summary>
/// MOTD: the message of the day, a window players see when they join (every join, only when it changed, or only when
/// they ask with /motd). Admins (motd.edit) build it on the MOTD page: headings, text with **bold**, *italic* and
/// [#ff6040]colour[/], lists, pictures, dividers and space, edited in place on a preview that is exactly what players
/// see, with the window's size, colours, font, close button and a wait before it can close. /motdshow shows it to a
/// player or everyone now.
/// </summary>
public sealed class SuperuserMotdModule : SuperuserModule
{
	public const string ViewPermission = "motd.view";
	public const string EditPermission = "motd.edit";
	public const string ShowSetting = "motd.show";
	public const string DelaySetting = "motd.delay";
	public const string SourceSetting = "motd.source";
	public const string UrlSetting = "motd.url";
	public const string HtmlFile = "motd.html";

	public override string Id() => "motd";
	public override string Title() => "MOTD";
	public override string Description() => "A message of the day players see when they join: built blocks, a web page, or HTML. {player}, {players}, {hostname} and {map} are filled in.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( ViewPermission, "See the message of the day", "Open the message of the day with /motd.", "player" );
		Superuser.Permission( EditPermission, "Edit the message of the day", "Change the message of the day on the MOTD page and show it to players with /motdshow.", "admin" );
		Superuser.Command( new SuperuserCommandDescriptor( "motd", ViewPermission, "Show the message of the day.", SuperuserExecutionPolicy.ReadOnly ) );
		Superuser.Command( new SuperuserCommandDescriptor( "motdshow", EditPermission, "Show the message of the day to a player now, or to everyone when left out.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who sees it: their name or Steam ID.", SuperuserTargetPolicy.OnlinePlayer ).Optional() ) );
		Superuser.Setting( ShowSetting, "choice", "changed", 0.0, 0.0, "join,changed,command", "Showing", "", "Show it",
			"join: every time a player joins. changed: only when it changed since they last saw it. command: only when they type /motd.", false );
		Superuser.Setting( DelaySetting, "number", "2", 0.0, 30.0, "", "Showing", "", "Delay (seconds)",
			"How long after joining it shows, so the game can load first.", false );
		Superuser.Setting( SourceSetting, "choice", "blocks", 0.0, 0.0, "blocks,url,html", "Showing", "settings", "Source",
			"blocks: the visual editor. url: an https page. html: a page you write. {player}, {players}, {hostname} and {map} are filled in for the page address and the HTML.", false );
		Superuser.Setting( UrlSetting, "text", "", 0.0, 0.0, "", "Showing", "settings", "Page address",
			"Used when Source is url. Must start with https://. {player}, {players}, {hostname} and {map} are replaced for each player.", false );
		SuperuserMotdNet.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Halt();
		net.GameObject.Destroy();
	}

	public override void OnSettingChanged( string key )
	{
		if ( key != ShowSetting && key != DelaySetting && key != SourceSetting && key != UrlSetting ) return;
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is not null ) net.ReadSettings();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is null || (net.Document ?? "") == "" )
		{
			Superuser.Refuse( "unsupported", "The message of the day is still loading; try again in a moment." );
			return;
		}

		if ( command == "motd" )
		{
			if ( caller is null )
			{
				Superuser.Refuse( "invalid", "The console has no screen to show it on." );
				return;
			}

			net.SendShow( caller );
			Superuser.Reply( "Showing the message of the day." );
			return;
		}

		var target = Superuser.HasArg( "target" ) ? Superuser.ArgConnection( "target" ) : null;
		if ( Superuser.HasArg( "target" ) && target is null )
		{
			Superuser.Refuse( "notfound", "That player isn't online." );
			return;
		}

		net.SendShow( target );
		Superuser.Reply( target is null ? "Showing the message of the day to everyone." : $"Showing the message of the day to {target.DisplayName}." );
	}
}

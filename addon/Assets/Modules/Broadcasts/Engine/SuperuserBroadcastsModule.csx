/// <summary>Timed chat lines and a join welcome. Separate from scheduled announcements.</summary>
public sealed class SuperuserBroadcastsModule : SuperuserModule
{
	public const string Manage = "broadcasts.manage";
	public const string File = "broadcasts.adverts";

	public override string Id() => "broadcasts";
	public override string Title() => "Broadcasts";
	public override string Description() => "Rotating chat lines, a join welcome, and optional center-screen time.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( Manage, "Manage broadcasts", "Edit rotating messages and the join welcome.", "admin" );
		Superuser.Setting( "broadcasts.welcome", "text", "Welcome to {hostname}.", 0, 0, "", "Broadcasts", "settings", "Join welcome",
			"Shown in chat when a player joins. Tokens: {player} {name} {hostname} {map}. Empty sends nothing.", false );
		Superuser.Setting( "broadcasts.interval", "integer", "120", 15, 3600, "", "Broadcasts", "settings", "Seconds between lines",
			"How often the next saved line is sent.", false );
		Superuser.Setting( "broadcasts.center", "integer", "0", 0, 30, "", "Broadcasts", "settings", "Center-screen seconds",
			"0 keeps the line in chat only.", false );
		SuperuserBroadcastsNet.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		var net = SuperuserBroadcastsNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Halt();
		net.GameObject.Destroy();
	}

	public override void OnJoin( Connection player )
	{
		var welcome = Superuser.SettingValue( "broadcasts.welcome" );
		if ( string.IsNullOrWhiteSpace( welcome ) || player is null ) return;
		Superuser.Notify( player, SuperuserBroadcastsText.Fill( welcome, player.DisplayName, SuperuserPlayerCommandsServer.CurrentMap(), Networking.ServerName ) );
	}
}

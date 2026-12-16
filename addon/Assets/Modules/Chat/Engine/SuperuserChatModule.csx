/// <summary>
/// Private and staff lines on the game's own chat. This does not draw a chat box. Public chat is recorded for Logs
/// on the host, and a gag drops a player's public messages there too, whether this module is on or off.
/// </summary>
public sealed class SuperuserChatModule : SuperuserModule
{
	public const string Pm = "chat.pm";
	public const string Staff = "chat.staff";
	public const string SeeStaff = "chat.see_staff";

	public override string Id() => "chat";
	public override string Title() => "Staff messages";
	public override string Description() => "Adds /pm and /asay on the game's chat. Turn it off and those commands go away. The game's chat box stays.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( Pm, "Private messages", "Send a private chat line with /pm.", "player" );
		Superuser.Permission( Staff, "Staff chat", "Send a line only staff with chat.see_staff can read, with /asay.", "moderator" );
		Superuser.Permission( SeeStaff, "See staff chat", "Read staff chat lines.", "moderator" );
		Superuser.Command( new SuperuserCommandDescriptor( "pm", Pm, "Send a private message.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who receives it.", SuperuserTargetPolicy.OnlinePlayer ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The message." ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "asay", Staff, "Send a line to online staff.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The message." ) ) );
		SuperuserChatNet.Ensure( Game.ActiveScene );
	}

	public override void Stop()
	{
		var net = SuperuserChatNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.GameObject.Destroy();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserChatNet.Find( Game.ActiveScene );
		if ( net is null )
		{
			Superuser.Refuse( "unsupported", "Staff messages aren't ready yet." );
			return;
		}

		if ( command == "pm" ) net.Private( caller, Superuser.ArgConnection( "target" ), Superuser.ArgText( "text" ) );
		else net.Staff( caller, Superuser.ArgText( "text" ) );
	}
}

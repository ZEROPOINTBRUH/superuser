/// <summary>
/// The smallest useful module: one permission, one command with an optional argument, one setting, and a private
/// answer. /greet [name] says the server's greeting to you or to the name you give.
/// </summary>
public sealed class DocsGreeterModule : SuperuserModule
{
	// A unique lowercase id: it starts every key the module registers (greeter.greet, greeter.message)
	public override string Id() => "greeter";
	public override string Title() => "Greeter";
	public override string Description() => "Answers /greet with the server's greeting.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		// Everyone gets greeter.greet the first time the server sees it; owners can take it away later
		Superuser.Permission( "greeter.greet", "Greet", "Run /greet.", "player" );

		// A text setting staff change with /set greeter.message "Welcome aboard"
		Superuser.Setting( "greeter.message", "text", "Hello", 0, 0, "", "Greeting", "", "Greeting",
			"What /greet says before the name.", false );

		// Read-only: it changes nothing, so it isn't written to the audit log
		Superuser.Command( new SuperuserCommandDescriptor( "greet", "greeter.greet", "Say the server's greeting.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "Who to greet; you if left out." ).Optional() ) );
	}

	public override void OnCommand( string command, Connection caller )
	{
		// caller is null when the server console runs the command
		var name = Superuser.HasArg( "name" ) ? Superuser.ArgText( "name" ) : caller?.DisplayName ?? "console";
		Superuser.Reply( $"{Superuser.SettingValue( "greeter.message" )}, {name}!" );
	}
}

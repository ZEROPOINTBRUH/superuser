# Write a module

Save each example in its own `.csx` file under your addon's `Assets` folder.
Enable your addon alongside Superuser. Superuser finds each `SuperuserModule`
automatically and lists it under **Modules**. Give each module a unique lowercase
ID and use it as the prefix for its settings and permissions.

## Add a command

`GreeterModule.csx` lets players run `/greet Alex`. Without a name, `/greet`
uses the caller's name. Only the caller sees the reply.

```csharp
public sealed class GreeterModule : SuperuserModule
{
	public override string Id() => "greeter";
	public override string Title() => "Greeter";

	public override void Start()
	{
		Superuser.Permission( "greeter.greet", "Greet", "Run /greet.", "player" );
		Superuser.Command( new SuperuserCommandDescriptor(
			"greet", "greeter.greet", "Say hello.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "Who to greet." ).Optional() ) );
	}

	public override void OnCommand( string command, Connection caller )
	{
		var name = Superuser.HasArg( "name" ) ? Superuser.ArgText( "name" ) : caller?.DisplayName ?? "console";
		Superuser.Reply( $"Hello, {name}!" );
	}
}
```

## Send a welcome message by rank

`WelcomeModule.csx` sends a private chat message when a player joins.
`OnJoin` also runs for players already online when the module starts.

```csharp
public sealed class WelcomeModule : SuperuserModule
{
	public override string Id() => "welcome";
	public override string Title() => "Welcome";

	public override void Start()
	{
		Superuser.Setting( "welcome.message", "text", "Welcome to the server!",
			0, 0, "", "Greeting", "", "Message", "What players see when they join.", false );
	}

	public override void OnJoin( Connection player )
	{
		var message = Superuser.SettingFor( "welcome.message", player );
		Superuser.Notify( player, message );
	}
}
```

Set a greeting for everyone, then give moderators their own message:

```console
/set welcome.message "Welcome! Please read the server rules."
/set welcome.message "Welcome back. Check the reports queue." --rank moderator
```

See the [module guide](https://sbox.chomnr.com/superuser/developers/) or browse
[more examples](../addon/Fixtures/Modules/Docs), including scheduled reminders and spawn cooldowns.

## Permission categories

`Superuser.Permission` accepts an optional category. The ranks page groups keys by that label
(or by the key's first segment when you leave it empty).

```csharp
Superuser.Permission( "greeter.greet", "Greet", "Run /greet.", "player", "Chat" );
```

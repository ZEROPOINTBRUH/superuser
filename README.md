# Superuser

<img src="Assets/ui/branding/superuser-mark-readme.svg" alt="Superuser" width="88" align="right">

Superuser is a server administration addon for s&box's [Sandbox](https://sbox.game/facepunch/sandbox) by chomnr.
Use the in-game menu to assign ranks, moderate players, and review staff actions.

## Get started

Subscribe to [Superuser on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3852182886) and start a Sandbox server.
If you host the game yourself, you're already the owner. On a dedicated server,
press **/** in-game and enter the one-time `/claim <code>` command printed in the server console.

Press **Insert** to open the admin menu, or hold it to peek. If you don't have
an Insert key, run `/menu` from the command bar. Use `/menu key home` to bind it to Home.

The command bar suggests commands you have permission to run. For example,
`/rank Alex moderator 7d` makes Alex a moderator for a week. Use `/history Alex`
to review their moderation history.

<p>
  <img src="docs/images/command-bar.jpg" alt="The command bar with the ban form and an Undo toast" width="49%">
  <img src="docs/images/ranks.jpg" alt="The Ranks section with a rank's permissions" width="49%">
</p>
<p>
  <img src="docs/images/logs.jpg" alt="The audit log" width="49%">
  <img src="docs/images/prefixes.jpg" alt="The prefix editor" width="49%">
</p>

Open **Modules** to choose which tools run on your server. For example, you can
set up rank prefixes or configure CAnticheat to log suspicious activity for
staff to review. See the [documentation](https://sbox.chomnr.com/superuser/)
for commands, permissions, and server settings.

<img src="docs/images/canticheat.jpg" alt="The CAnticheat section with its checks" width="49%">

## Write a module

Save each example in its own `.csx` file under your addon's `Assets` folder.
Enable your addon alongside Superuser. Superuser finds each `SuperuserModule`
automatically and lists it under **Modules**. Give each module a unique lowercase
ID and use it as the prefix for its settings and permissions.

### Add a command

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

### Send a welcome message by rank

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
[more examples](Fixtures/Modules/Docs), including scheduled reminders and spawn cooldowns.

## License

[MIT](LICENSE)

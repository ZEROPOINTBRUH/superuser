/// <summary>
/// A minimal module (never shipped: it lives outside Assets/) that proves discovery, commands with arguments, private
/// replies, refusals, Undo, event cancelling, default grants, settings with rank overrides and presets, and module
/// files: /hello [name] (greets with the example.greeting setting, tells the caller their example.maxprops, counts
/// greetings in the example.hellos file), and cancelling spawns while /nospawn true is on (asking for the state it is
/// already in is refused as nochange; each change answers with the line that undoes it).
/// </summary>
public sealed class SuperuserExampleModule : SuperuserModule
{
	bool _blockSpawns;

	public override string Id() => "example";
	public override string Title() => "Example";
	public override string Description() => "Says hello and can block spawning.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( "example.hello", "Say hello", "Run /hello.", "player" );
		Superuser.Permission( "example.nospawn", "Block spawning", "Turn the spawn block on or off.", "" );
		Superuser.Command( new SuperuserCommandDescriptor( "hello", "example.hello", "Say hello.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "Who to greet." ).Optional() ) );
		Superuser.Command( new SuperuserCommandDescriptor( "nospawn", "example.nospawn", "Block or allow spawning.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Boolean( "on", "true blocks spawning." ) ) );
		Superuser.Setting( "example.greeting", "text", "Hello", 0, 0, "", "Greeting", "", "Greeting", "What /hello says first.", false );
		Superuser.Setting( "example.maxprops", "integer", "10", 0, 100, "", "Limits", "", "Props per player", "How many props one player may spawn.", false );
		Superuser.Setting( "example.mode", "choice", "normal", 0, 0, "normal,strict", "Limits", "", "Mode", "How strict the limits are.", true );
		Superuser.SettingPreset( "strict", "example.maxprops", "2" );
		Superuser.SettingPreset( "strict", "example.mode", "strict" );
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command == "hello" )
		{
			var name = Superuser.HasArg( "name" ) ? Superuser.ArgText( "name" ) : caller?.DisplayName ?? "console";
			var limit = caller is null ? Superuser.SettingNumber( "example.maxprops" ) : Superuser.SettingNumberFor( "example.maxprops", caller );
			Superuser.Reply( $"{Superuser.SettingValue( "example.greeting" )}, {name}! Your prop limit is {limit}. Greetings so far: {Count()}." );
			return;
		}

		var on = Superuser.ArgBoolean( "on" );
		if ( on == _blockSpawns )
		{
			Superuser.Refuse( "nochange", on ? "Spawning is already blocked." : "Spawning is already allowed." );
			return;
		}

		_blockSpawns = on;
		Superuser.Reply( _blockSpawns ? "Spawning is blocked." : "Spawning is allowed." );
		Superuser.Undo( "nospawn " + (on ? "false" : "true") );
	}

	// The greeting count, kept in the module's own file
	long Count()
	{
		var text = Superuser.ModuleRead( "example.hellos" );
		var count = text is null ? 0 : JsonNode.Parse( text )["count"].GetValue<long>();
		count++;
		var json = new JsonObject();
		json["count"] = JsonValue.Create( count );
		var problem = Superuser.ModuleWrite( "example.hellos", json.ToJsonString() );
		if ( problem is not null ) Superuser.Reply( "The count wasn't saved: " + problem );
		return count;
	}

	public override void OnSettingChanged( string key )
	{
		Log.Info( $"Example: {key} is now {Superuser.SettingValue( key )}" );
	}

	public override void OnSpawn( Connection player )
	{
		if ( _blockSpawns ) Superuser.Cancel();
	}
}

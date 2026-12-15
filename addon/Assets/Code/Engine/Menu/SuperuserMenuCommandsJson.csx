/// <summary>
/// The commands one staff member may run, in full (arguments, kinds, choices, bounds), so their menu builds forms and
/// completes command lines without asking: [{"name","permission","description","changes","aliases","module","confirm","arguments":[…]}].
/// </summary>
public static class SuperuserMenuCommandsJson
{
	public static JsonArray Catalog( SuperuserHostState state, string id )
	{
		var commands = new JsonArray();
		foreach ( var command in state.Dispatcher.Catalog( state.Resolver, id ) )
		{
			var json = new JsonObject();
			json["name"] = JsonValue.Create( command.Name );
			// The key that lets them run it (a narrow one, like unbanning their own bans, when that is what they hold)
			json["permission"] = JsonValue.Create( command.PermissionFor( state.Resolver, id ) );
			json["description"] = JsonValue.Create( command.Description );
			json["changes"] = JsonValue.Create( command.ExecutionPolicy == SuperuserExecutionPolicy.ChangesState );
			json["aliases"] = SuperuserMenuJson.Texts( command.Aliases );
			var owner = state.Dispatcher.OwnerOf( command.Name );
			json["module"] = JsonValue.Create( owner == SuperuserDispatcher.SuperuserOwner || owner == SuperuserClaim.Owner ? "" : owner );
			json["confirm"] = JsonValue.Create( command.Name == "kick" ? "always" : command.Name == "ban" ? "perm" : "" );
			var arguments = new JsonArray();
			foreach ( var argument in command.Arguments ) arguments.Add( Argument( argument ) );
			json["arguments"] = arguments;
			commands.Add( json );
		}

		return commands;
	}

	static JsonObject Argument( SuperuserArgumentDescriptor argument )
	{
		var json = new JsonObject();
		json["name"] = JsonValue.Create( argument.Name );
		json["description"] = JsonValue.Create( argument.Description );
		json["kind"] = JsonValue.Create( Kind( argument.Kind ) );
		json["target"] = JsonValue.Create( Target( argument.TargetPolicy ) );
		json["optional"] = JsonValue.Create( argument.IsOptional );
		json["remainder"] = JsonValue.Create( argument.IsRemainder );
		json["bounded"] = JsonValue.Create( argument.HasBounds );
		json["min"] = JsonValue.Create( argument.Minimum );
		json["max"] = JsonValue.Create( argument.Maximum );
		json["choices"] = SuperuserMenuJson.Texts( argument.Choices );
		return json;
	}

	public static string Kind( SuperuserArgumentKind kind )
	{
		switch ( kind )
		{
			case SuperuserArgumentKind.Integer: return "integer";
			case SuperuserArgumentKind.Number: return "number";
			case SuperuserArgumentKind.Boolean: return "boolean";
			case SuperuserArgumentKind.Choice: return "choice";
			case SuperuserArgumentKind.Duration: return "duration";
			case SuperuserArgumentKind.Player: return "player";
		}

		return "text";
	}

	public static string Target( SuperuserTargetPolicy policy )
	{
		switch ( policy )
		{
			case SuperuserTargetPolicy.OnlinePlayer: return "online";
			case SuperuserTargetPolicy.AnyPlayer: return "any";
			case SuperuserTargetPolicy.PunitiveOnlinePlayer: return "punitive-online";
			case SuperuserTargetPolicy.PunitiveAnyPlayer: return "punitive-any";
		}

		return "none";
	}
}

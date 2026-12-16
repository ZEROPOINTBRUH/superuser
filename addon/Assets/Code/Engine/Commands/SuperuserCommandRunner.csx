/// <summary>
/// Runs a command line for a caller on the host: the dispatcher's checks (permission, arguments, rank and immunity
/// against every target), then the audit intent, the command itself (Superuser's or a module's) and the audit outcome.
/// The intent reaches the journal on disk before anything changes: with the command's first change (see
/// <see cref="SuperuserHostState.Commit"/>), or alone before a module's handler runs. Read-only commands aren't
/// audited; refusals for lack of rank are.
/// </summary>
public static class SuperuserCommandRunner
{
	public static SuperuserCommandResult Run( SuperuserHostState state, SuperuserHost host, Connection caller, string line )
	{
		if ( !state.IsReady ) return SuperuserCommandResult.Refused( "unsupported", "Superuser is still starting; try again in a moment." );
		var actor = caller is null ? SuperuserRankResolver.Console : SuperuserHostState.PlayerId( caller );
		if ( actor is null ) return SuperuserCommandResult.Refused( "denied", "Your Steam ID couldn't be read." );
		var actorName = caller is null ? "Console" : caller.DisplayName;
		var dispatch = state.Dispatcher.Prepare( actor, line, state.Resolver, state.Candidates( actor ) );
		return Finish( state, host, caller, actor, actorName, dispatch, Arguments( line ) );
	}

	/// <summary>
	/// Runs a command given as tokens (its name first) as the server console, with <paramref name="actorName"/> (e.g. a
	/// module's title) as the actor's name in the audit: the same checks, journal, audit and moderation history as a
	/// typed line, without quoting anything (see <see cref="Superuser.Kick"/>).
	/// </summary>
	public static SuperuserCommandResult RunAs( SuperuserHostState state, SuperuserHost host, string actorName, List<string> tokens )
	{
		if ( !state.IsReady ) return SuperuserCommandResult.Refused( "unsupported", "Superuser is still starting; try again in a moment." );
		var actor = SuperuserRankResolver.Console;
		var dispatch = state.Dispatcher.PrepareTokens( actor, tokens, state.Resolver, state.Candidates( actor ) );
		return Finish( state, host, null, actor, actorName, dispatch, SuperuserTokenizer.Join( tokens, 1 ) );
	}

	static SuperuserCommandResult Finish( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, string actorName,
		SuperuserDispatch dispatch, string arguments )
	{
		if ( !dispatch.IsReady )
		{
			if ( dispatch.Outcome == "denied" && dispatch.Command is not null )
				state.AuditRefusal( actor + "|" + dispatch.Command.Name, actor, actorName, dispatch.Command.Name, arguments, null, dispatch.Message );
			return SuperuserCommandResult.Refused( dispatch.Outcome, dispatch.Message + Choices( dispatch ) );
		}

		var command = dispatch.Command;
		var gated = SuperuserSettingActions.Gate( state, actor, dispatch );
		if ( gated is not null )
		{
			state.AuditRefusal( actor + "|" + command.Name, actor, actorName, command.Name, arguments, null, gated.Message );
			return gated;
		}

		var audited = command.ExecutionPolicy == SuperuserExecutionPolicy.ChangesState;
		if ( command.Name == "storage" && dispatch.Arguments.Text( "action" ) == "status" ) audited = false;
		if ( dispatch.Owner == SuperuserDispatcher.SuperuserOwner ) SuperuserCommands.NameTargets( state, dispatch );
		var id = Guid.NewGuid().ToString();
		if ( audited ) state.Journal.Begin( state.Audit( id, SuperuserAuditStage.Intent, actor, actorName, command.Name, arguments, dispatch.Targets, "", "" ) );
		var result = Execute( state, host, caller, actor, actorName, dispatch, audited );
		if ( audited )
		{
			var outcome = state.Audit( id, SuperuserAuditStage.Outcome, actor, actorName, command.Name, arguments, dispatch.Targets, result.Outcome, result.Message );
			state.Journal.End( state.Store, outcome );
		}
		else if ( result.Outcome == "denied" )
		{
			// A read-only command refused for rank: recorded like the dispatcher's own refusals, throttled per actor and command
			state.AuditRefusal( actor + "|" + command.Name, actor, actorName, command.Name, arguments, dispatch.Targets, result.Message );
		}

		if ( audited && result.Outcome == "success" )
		{
			state.AwaitSave( caller );
			SuperuserStaffEcho.After( state, host, actorName, command.Name, result.Message );
		}
		return result;
	}

	static SuperuserCommandResult Execute( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, string actorName,
		SuperuserDispatch dispatch, bool audited )
	{
		try
		{
			var builtIn = dispatch.Owner == SuperuserDispatcher.SuperuserOwner || dispatch.Owner == SuperuserClaim.Owner;
			if ( builtIn ) return SuperuserCommands.Run( state, host, caller, actor, dispatch );
			var unsaved = audited ? state.Journal.WriteIntent( state.Store ) : null;
			if ( unsaved is not null ) return SuperuserCommandResult.Refused( "failed", "Not saved: " + unsaved );
			return state.Modules.Command( state, caller, dispatch );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Superuser: /{dispatch.Command.Name} from {actorName} failed: {e.Message}" );
			return SuperuserCommandResult.Refused( "failed", $"/{dispatch.Command.Name} failed: {e.Message}" );
		}
	}

	/// <summary>The answer a client receives: {"id","outcome","text"}.</summary>
	public static string AnswerJson( string id, string outcome, string text )
	{
		var root = new JsonObject();
		root["id"] = JsonValue.Create( id ?? "" );
		root["outcome"] = JsonValue.Create( outcome ?? "" );
		root["text"] = JsonValue.Create( text ?? "" );
		return root.ToJsonString();
	}

	/// <summary>A command's answer: {"id","outcome","text"}, plus "undo" (command lines, '\n' between them) when it can be undone.</summary>
	public static string ResultJson( string id, SuperuserCommandResult result )
	{
		var root = new JsonObject();
		root["id"] = JsonValue.Create( id ?? "" );
		root["outcome"] = JsonValue.Create( result.Outcome ?? "" );
		root["text"] = JsonValue.Create( result.Message ?? "" );
		if ( result.Outcome == "success" && result.Undo != "" ) root["undo"] = JsonValue.Create( result.Undo );
		if ( result.Listing is not null ) root["listing"] = result.Listing;
		return root.ToJsonString();
	}

	// What follows the command name, as typed (the audit entry cuts it to fit)
	static string Arguments( string line )
	{
		var text = (line ?? "").Trim();
		var space = text.IndexOf( ' ' );
		return space < 0 ? "" : text.Substring( space + 1 ).Trim();
	}

	static string Choices( SuperuserDispatch dispatch )
	{
		if ( dispatch.Choices.Count == 0 ) return "";
		var names = new List<string>();
		foreach ( var choice in dispatch.Choices ) names.Add( $"{choice.DisplayName} ({choice.SteamId})" );
		return " Did you mean: " + string.Join( ", ", names ) + "?";
	}
}

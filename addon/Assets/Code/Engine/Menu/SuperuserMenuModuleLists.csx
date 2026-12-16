/// <summary>
/// Modules for the admin menu (every staff member may see them; switching them takes admin.modules.manage), and the
/// lists modules register for their own menu sections (Superuser.MenuList): the host checks the list's permission,
/// then asks the module for the page (SuperuserModule.MenuPage) and passes on only a well-formed, bounded answer.
/// </summary>
public static class SuperuserMenuModuleLists
{
	const int MaximumModuleAnswer = 49152;

	public static JsonObject Answer( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		var owner = state.Resolver.RankGroup( actor ) == SuperuserGroup.OwnerId;
		if ( !owner && !state.Has( actor, SuperuserPermissions.ModulesManage ) && !state.Has( actor, SuperuserPermissions.ModulesView ) )
			return SuperuserMenuJson.Failed( "You can't see the modules." );
		var entries = state.Modules.Entries();
		if ( request.List == "module" )
		{
			foreach ( var entry in entries )
				if ( entry.Id == request.Key ) return SuperuserMenuJson.One( Module( state, entry, true ) );
			return SuperuserMenuJson.Failed( $"There is no module '{request.Key}'." );
		}

		var search = request.Search.ToLowerInvariant();
		var matches = new List<SuperuserModuleEntry>();
		foreach ( var entry in entries )
			if ( search == "" || entry.Id.Contains( search ) || entry.Title.ToLowerInvariant().Contains( search ) ) matches.Add( entry );
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( Module( state, matches[i], false ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	/// <summary>A module as the menu shows it: the summary, or with <paramref name="full"/> what it added and its errors.</summary>
	public static JsonObject Module( SuperuserHostState state, SuperuserModuleEntry entry, bool full )
	{
		var commands = state.Dispatcher.Names( entry.Id );
		var permissions = state.ModulePermissions( entry.Id );
		var json = new JsonObject();
		json["id"] = JsonValue.Create( entry.Id == "" ? entry.TypeName : entry.Id );
		json["title"] = JsonValue.Create( entry.Title );
		json["version"] = JsonValue.Create( entry.Version );
		json["author"] = JsonValue.Create( entry.Author );
		json["running"] = JsonValue.Create( entry.IsRunning );
		json["problem"] = JsonValue.Create( entry.IsRunning || entry.State == "stopped" || entry.State == "disabled" ? "" : entry.Reason );
		json["description"] = JsonValue.Create( state.Modules.Describe( entry.Id ) );
		json["source"] = JsonValue.Create( Bundled( entry.Id ) ? "bundled" : "workshop" );
		json["enabled"] = JsonValue.Create( entry.Id != "" && state.Data.Modules.IsEnabled( entry.Id ) );
		json["requires"] = SuperuserMenuJson.Texts( entry.Requires );
		json["added"] = JsonValue.Create( Added( commands.Count, permissions.Count ) );
		if ( !full ) return json;
		json["commands"] = SuperuserMenuJson.Texts( commands );
		json["permissions"] = SuperuserMenuJson.Texts( permissions );
		json["sections"] = SuperuserMenuJson.Texts( state.Menu.Lists( entry.Id ) );
		json["errors"] = SuperuserMenuJson.Texts( state.Modules.Errors( entry.Id ) );
		json["website"] = JsonValue.Create( "" );
		return json;
	}

	// The modules that ship in this package (author chomnr), whatever the Workshop says
	static bool Bundled( string id ) => id == "canticheat" || id == "gameplay" || id == "playercommands" || id == "propprotection" || id == "prefixes"
		|| id == "chatbox" || id == "maps" || id == "localization" || id == "stime" || id == "spromote" || id == "motd" || id == "performance";

	static string Added( int commands, int permissions )
	{
		if ( commands == 0 && permissions == 0 ) return "";
		var parts = new List<string>();
		if ( commands > 0 ) parts.Add( commands + (commands == 1 ? " command" : " commands") );
		if ( permissions > 0 ) parts.Add( permissions + (permissions == 1 ? " permission" : " permissions") );
		return string.Join( ", ", parts );
	}

	/// <summary>A module's own list: permission first, then the module's page, checked before it goes out.</summary>
	public static JsonObject Owned( SuperuserHostState state, Connection caller, string actor, SuperuserMenuRequest request )
	{
		var owner = state.Menu.ListOwner( request.List );
		if ( owner is null ) return SuperuserMenuJson.Failed( $"There is no list '{request.List}'." );
		var permission = state.Menu.ListPermission( request.List );
		// "" is anyone who may see the players lists, never any staff member at all
		if ( permission == "" ? !state.SeesPlayers( actor ) : !state.Has( actor, permission ) ) return SuperuserMenuJson.Failed( "You can't see that list." );
		var text = state.Modules.MenuPage( owner, caller, request.List, request.Key, request.Search, request.Page );
		if ( text is null ) return SuperuserMenuJson.Failed( $"The module {owner} didn't answer '{request.List}'." );
		if ( text.Length > MaximumModuleAnswer ) return SuperuserMenuJson.Failed( $"The module {owner} answered '{request.List}' with too much." );
		try
		{
			var answer = SuperuserJson.Parse( text );
			SuperuserJson.Fields( answer, "count,items", request.List );
			var count = SuperuserJson.Long( answer, "count", request.List );
			var items = SuperuserJson.Array( answer, "items", SuperuserMenuHost.PageSize, request.List );
			for ( var i = 0; i < items.Count; i++ ) SuperuserJson.Item( items, i, request.List );
			if ( count < items.Count || count > int.MaxValue ) throw new Exception( "'count' is out of range." );
			// A copy: a node can't move to another parent
			var copy = JsonNode.Parse( items.ToJsonString() ) as JsonArray;
			return SuperuserMenuJson.Page( copy, (int)count );
		}
		catch ( Exception e )
		{
			return SuperuserMenuJson.Failed( $"The module {owner} answered '{request.List}' badly: {e.Message}" );
		}
	}
}

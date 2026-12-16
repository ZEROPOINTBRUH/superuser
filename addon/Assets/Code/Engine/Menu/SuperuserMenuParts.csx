/// <summary>
/// What the host pushes to one staff member's menu, part by part, each sent only when it changed for them:
/// access (their permissions, owner, immunity), the server, problems for Home, recent activity, their commands, the
/// modules (summaries for the rail) and the version of every paged list. Message: {"op":"state", "&lt;part&gt;":…}.
/// </summary>
public static class SuperuserMenuParts
{
	public const string SuperuserVersion = "0.1.0";
	const int MostProblems = 16;

	/// <summary>Sent once to someone who lost every staff permission: the client drops the menu and its data.</summary>
	public static string Revoked()
	{
		var access = new JsonObject();
		access["admin"] = JsonValue.Create( false );
		var message = new JsonObject();
		message["op"] = JsonValue.Create( "state" );
		message["access"] = access;
		return message.ToJsonString();
	}

	// Settings a staff member may change, sent whole (the Settings section searches and groups them itself)
	public const int MostSettings = 512;

	/// <summary>The parts that changed for <paramref name="subscriber"/> since they last got them; null when none did.</summary>
	public static string Changes( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu, SuperuserMenuSubscriber subscriber )
	{
		var id = subscriber.SteamId;
		var message = new JsonObject();
		var any = false;
		if ( Add( message, subscriber, "access", Access( state, id ) ) ) any = true;
		if ( Add( message, subscriber, "server", Server( state, menu ) ) ) any = true;
		if ( Add( message, subscriber, "online", SuperuserMenuPlayerLists.Pushed( state, menu, id ) ) ) any = true;
		if ( Add( message, subscriber, "problems", Problems( state, id ) ) ) any = true;
		if ( Add( message, subscriber, "activity", Activity( state, menu, id ) ) ) any = true;
		if ( Add( message, subscriber, "commands", SuperuserMenuCommandsJson.Catalog( state, id ) ) ) any = true;
		if ( Add( message, subscriber, "modules", Modules( state, id ) ) ) any = true;
		if ( Add( message, subscriber, "settings", SuperuserSettings.Visible( state, id, MostSettings ) ) ) any = true;
		if ( Add( message, subscriber, "logs", Logs( state, menu, id ) ) ) any = true;
		if ( Add( message, subscriber, "versions", Versions( menu ) ) ) any = true;
		if ( !any ) return null;
		message["op"] = JsonValue.Create( "state" );
		return message.ToJsonString();
	}

	static bool Add( JsonObject message, SuperuserMenuSubscriber subscriber, string part, JsonNode value )
	{
		if ( !subscriber.Differs( part, value.ToJsonString() ) ) return false;
		message[part] = value;
		return true;
	}

	static JsonObject Access( SuperuserHostState state, string id )
	{
		var rank = state.Resolver.RankGroup( id );
		var owner = rank == SuperuserGroup.OwnerId;
		var granted = new List<string>();
		if ( !owner )
			foreach ( var key in state.KnownPermissions() )
				if ( state.Has( id, key ) ) granted.Add( key );
		var json = new JsonObject();
		json["admin"] = JsonValue.Create( true );
		json["owner"] = JsonValue.Create( owner );
		json["immunity"] = JsonValue.Create( state.Resolver.Immunity( id ) );
		json["rank"] = JsonValue.Create( rank );
		json["steamId"] = JsonValue.Create( id ?? "" );
		json["permissions"] = SuperuserMenuJson.Texts( granted );
		return json;
	}

	static JsonObject Server( SuperuserHostState state, SuperuserMenuHost menu )
	{
		var json = new JsonObject();
		json["name"] = JsonValue.Create( Networking.ServerName ?? "" );
		json["map"] = JsonValue.Create( Networking.MapName ?? "" );
		json["players"] = JsonValue.Create( state.Players().Count );
		json["maxPlayers"] = JsonValue.Create( Networking.MaxPlayers );
		json["started"] = JsonValue.Create( SuperuserMenuJson.Ticks( menu.Started ) );
		json["version"] = JsonValue.Create( SuperuserVersion );
		json["dedicated"] = JsonValue.Create( Networking.IsDedicatedServer );
		return json;
	}

	// Storage trouble for audit readers, modules that didn't start for module managers; worst first
	static JsonArray Problems( SuperuserHostState state, string id )
	{
		var problems = new JsonArray();
		if ( state.Has( id, SuperuserPermissions.AuditRead ) )
		{
			if ( state.SaveError != "" ) problems.Add( Problem( "storage.save", "red", "Changes aren't being saved", state.SaveError, "", "" ) );
			var warnings = state.Menu.Warnings();
			for ( var i = 0; i < warnings.Count && problems.Count < MostProblems; i++ )
				problems.Add( Problem( "storage.warning." + i, "red", "Storage warning", warnings[i], "logs", "" ) );
			if ( state.BackupError != "" ) problems.Add( Problem( "storage.backup", "amber", "Today's backup failed", state.BackupError, "", "" ) );
		}

		if ( state.Has( id, SuperuserPermissions.ReportsRead ) && problems.Count < MostProblems )
		{
			var waiting = state.Data.Reports.OpenCount();
			if ( waiting > 0 )
			{
				var title = waiting == 1 ? "1 report waiting" : $"{waiting} reports waiting";
				problems.Add( Problem( "reports.open", "amber", title, "Review open player reports below.", "home", "reports" ) );
			}
		}

		foreach ( var problem in state.Menu.ModuleProblems() )
		{
			if ( problems.Count >= MostProblems ) break;
			if ( problem.Permission == "" ? state.SeesPlayers( id ) : state.Has( id, problem.Permission ) )
				problems.Add( Problem( problem.Id, problem.Severity, problem.Title, problem.Detail, problem.Section, problem.Key ) );
		}

		foreach ( var alert in state.JoinWatch.Visible( state, id ) )
		{
			if ( problems.Count >= MostProblems ) break;
			var who = alert.Name == "" ? alert.SteamId : $"{alert.Name} ({alert.SteamId})";
			problems.Add( Problem( "join." + alert.SteamId, "amber", $"Join alert: {who}", string.Join( " ", alert.Lines() ), "players", alert.SteamId ) );
		}

		if ( !state.Has( id, SuperuserPermissions.ModulesManage ) ) return problems;
		foreach ( var entry in state.Modules.Entries() )
		{
			if ( problems.Count >= MostProblems ) break;
			if ( entry.State != "failed" && entry.State != "skipped" ) continue;
			var red = entry.State == "failed";
			problems.Add( Problem( "module." + (entry.Id == "" ? entry.TypeName : entry.Id), red ? "red" : "amber", $"{entry.Title} isn't running", entry.Reason, "modules", entry.Id ) );
		}

		return problems;
	}

	static JsonObject Problem( string id, string severity, string title, string detail, string section, string key )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( id );
		json["severity"] = JsonValue.Create( severity );
		json["title"] = JsonValue.Create( title );
		json["detail"] = JsonValue.Create( detail );
		json["section"] = JsonValue.Create( section );
		json["key"] = JsonValue.Create( key );
		return json;
	}

	// The latest outcomes, newest first; without admin.audit.read only the viewer's own
	static JsonArray Activity( SuperuserHostState state, SuperuserMenuHost menu, string id )
	{
		var all = state.Has( id, SuperuserPermissions.AuditRead );
		var activity = new JsonArray();
		foreach ( var entry in menu.Activity() )
		{
			if ( !all && entry.Actor != id ) continue;
			var json = new JsonObject();
			json["at"] = JsonValue.Create( SuperuserMenuJson.Ticks( entry.Time ) );
			json["actor"] = JsonValue.Create( entry.ActorName );
			json["actorSteamId"] = JsonValue.Create( entry.Actor == SuperuserRankResolver.Console ? "" : entry.Actor );
			json["text"] = JsonValue.Create( entry.Message == "" ? entry.Command + " " + entry.Arguments : entry.Message );
			json["command"] = JsonValue.Create( "/" + entry.Command + (entry.Arguments == "" ? "" : " " + entry.Arguments) );
			json["outcome"] = JsonValue.Create( entry.Outcome == "success" ? "ok" : "failed" );
			activity.Add( json );
		}

		return activity;
	}

	// Every module, briefly (the rail shows a running module's section)
	static JsonArray Modules( SuperuserHostState state, string id )
	{
		var modules = new JsonArray();
		foreach ( var entry in state.Modules.Entries() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( entry.Id == "" ? entry.TypeName : entry.Id );
			json["title"] = JsonValue.Create( entry.Title );
			json["version"] = JsonValue.Create( entry.Version );
			json["author"] = JsonValue.Create( entry.Author );
			json["running"] = JsonValue.Create( entry.IsRunning );
			// Why a module isn't running only to who may see the modules; the rail needs only its section
			json["problem"] = JsonValue.Create( !SeesModules( state, id ) || entry.IsRunning || entry.State == "stopped" || entry.State == "disabled" ? "" : entry.Reason );
			modules.Add( json );
		}

		return modules;
	}

	static bool SeesModules( SuperuserHostState state, string id )
	{
		return state.Resolver.RankGroup( id ) == SuperuserGroup.OwnerId || state.Has( id, SuperuserPermissions.ModulesManage ) || state.Has( id, SuperuserPermissions.ModulesView );
	}

	// [{"list","version"}], in a fixed order so an unchanged set compares equal
	static JsonArray Versions( SuperuserMenuHost menu )
	{
		var lists = menu.ListNames();
		lists.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var versions = new JsonArray();
		foreach ( var list in lists )
		{
			var json = new JsonObject();
			json["list"] = JsonValue.Create( list );
			json["version"] = JsonValue.Create( menu.Version( list ) );
			versions.Add( json );
		}

		return versions;
	}

	// The logs this staff member can read (the audit log: all of it with admin.audit.read, else their own actions) and, for owners, its storage
	static JsonObject Logs( SuperuserHostState state, SuperuserMenuHost menu, string id )
	{
		var json = new JsonObject();
		var kinds = new JsonArray();
		kinds.Add( JsonValue.Create( "audit" ) );
		kinds.Add( JsonValue.Create( "connections" ) );
		kinds.Add( JsonValue.Create( "chat" ) );
		kinds.Add( JsonValue.Create( "spawns" ) );
		kinds.Add( JsonValue.Create( "kills" ) );
		kinds.Add( JsonValue.Create( "tools" ) );
		json["kinds"] = kinds;
		if ( state.Resolver.RankGroup( id ) == SuperuserGroup.OwnerId ) json["store"] = menu.Audit.Store( state );
		return json;
	}
}

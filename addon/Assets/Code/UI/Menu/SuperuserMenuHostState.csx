/// <summary>
/// Applies the parts the host pushed ({"op":"state", …}) to the menu's data: access (losing it wipes everything held),
/// the server, problems, activity, commands, modules, logs, and list versions (a list that moved goes stale).
/// </summary>
public static class SuperuserMenuHostState
{
	const int MostRows = 1024;

	public static void Apply( SuperuserMenuData menu, JsonObject message, Dictionary<string, int> versions )
	{
		if ( message["access"] is JsonObject access && !Access( menu, access, versions ) ) return;
		if ( message["server"] is JsonObject server ) Server( menu, server );
		if ( message["online"] is JsonArray online ) Online( menu, online );
		if ( message["problems"] is JsonArray problems ) Problems( menu, problems );
		if ( message["activity"] is JsonArray activity ) Activity( menu, activity );
		if ( message["commands"] is JsonArray commands ) Commands( menu, commands );
		if ( message["modules"] is JsonArray modules ) Modules( menu, modules );
		if ( message["logs"] is JsonObject logs ) Logs( menu, logs );
		if ( message["settings"] is JsonArray settings ) Settings( menu, settings );
		if ( message["versions"] is JsonArray moved ) Versions( menu, moved, versions );
		menu.Changed();
	}

	// False when access ended: everything held goes
	static bool Access( SuperuserMenuData menu, JsonObject json, Dictionary<string, int> versions )
	{
		if ( !SuperuserMenuHostRows.Bool( json, "admin" ) )
		{
			Forget( menu );
			versions.Clear();
			return false;
		}

		var owner = SuperuserMenuHostRows.Bool( json, "owner" );
		menu.SetAccess( true, owner, SuperuserMenuHostRows.Texts( json, "permissions" ) );
		menu.SetOwner( owner );
		menu.SetImmunity( SuperuserMenuHostRows.Int( json, "immunity" ) );
		menu.SetSteamId( SuperuserMenuHostRows.Text( json, "steamId" ) );
		return true;
	}

	/// <summary>Drops everything the host sent and every request.</summary>
	public static void Forget( SuperuserMenuData menu )
	{
		menu.Forget();
	}

	static void Server( SuperuserMenuData menu, JsonObject json )
	{
		var server = menu.Server();
		server.Name = SuperuserMenuHostRows.Text( json, "name" );
		server.Map = SuperuserMenuHostRows.Text( json, "map" );
		server.Players = SuperuserMenuHostRows.Int( json, "players" );
		server.MaxPlayers = SuperuserMenuHostRows.Int( json, "maxPlayers" );
		server.StartedTicks = SuperuserMenuHostRows.Long( json, "started" );
		server.Version = SuperuserMenuHostRows.Text( json, "version" );
		server.Dedicated = SuperuserMenuHostRows.Bool( json, "dedicated" );
	}

	// Who is online, as the host saw them for this staff member (names, ranks, states, what they may do to each)
	static void Online( SuperuserMenuData menu, JsonArray array )
	{
		var players = menu.Players();
		players.Clear();
		for ( int i = 0; i < array.Count && i < MostRows; i++ )
			if ( array[i] is JsonObject json ) players.Add( SuperuserMenuHostRows.Player( json ) );
	}

	static void Problems( SuperuserMenuData menu, JsonArray array )
	{
		var problems = menu.Problems();
		problems.Clear();
		for ( int i = 0; i < array.Count && i < MostRows; i++ )
		{
			if ( array[i] is not JsonObject json ) continue;
			var problem = new SuperuserMenuProblem();
			problem.Id = SuperuserMenuHostRows.Text( json, "id" );
			problem.Severity = SuperuserMenuHostRows.Text( json, "severity" );
			problem.Title = SuperuserMenuHostRows.Text( json, "title" );
			problem.Detail = SuperuserMenuHostRows.Text( json, "detail" );
			problem.Section = SuperuserMenuHostRows.Text( json, "section" );
			problem.Key = SuperuserMenuHostRows.Text( json, "key" );
			problems.Add( problem );
		}
	}

	static void Activity( SuperuserMenuData menu, JsonArray array )
	{
		var activity = menu.Activity();
		activity.Clear();
		for ( int i = 0; i < array.Count && i < 50; i++ )
		{
			if ( array[i] is not JsonObject json ) continue;
			var entry = new SuperuserMenuActivity();
			entry.AtTicks = SuperuserMenuHostRows.Long( json, "at" );
			entry.Actor = SuperuserMenuHostRows.Text( json, "actor" );
			entry.ActorSteamId = SuperuserMenuHostRows.Text( json, "actorSteamId" );
			entry.Text = SuperuserMenuHostRows.Text( json, "text" );
			entry.Command = SuperuserMenuHostRows.Text( json, "command" );
			entry.Outcome = SuperuserMenuHostRows.Text( json, "outcome" );
			activity.Add( entry );
		}
	}

	static void Commands( SuperuserMenuData menu, JsonArray array )
	{
		var commands = menu.Commands();
		commands.Clear();
		for ( int i = 0; i < array.Count && i < SuperuserDispatcher.MaximumCommands; i++ )
		{
			if ( array[i] is not JsonObject json ) continue;
			var command = SuperuserMenuHostRows.Command( json );
			if ( command is null ) continue;
			commands.Add( command );
			var info = new SuperuserMenuCommandInfo();
			info.Name = command.Name;
			info.Module = SuperuserMenuHostRows.Text( json, "module" );
			info.Confirm = SuperuserMenuHostRows.Text( json, "confirm" );
			menu.SetCommandInfo( info );
		}

		menu.ForgetPages( "commands" );
	}

	static void Modules( SuperuserMenuData menu, JsonArray array )
	{
		var modules = menu.Modules();
		modules.Clear();
		for ( int i = 0; i < array.Count && i < MostRows; i++ )
			if ( array[i] is JsonObject json ) modules.Add( SuperuserMenuHostRows.Module( json ) );
	}

	// The settings this admin may change, with their values
	static void Settings( SuperuserMenuData menu, JsonArray array )
	{
		menu.ClearSettings();
		var settings = menu.Settings();
		for ( int i = 0; i < array.Count && i < MostRows; i++ )
		{
			if ( array[i] is not JsonObject json ) continue;
			var setting = new SuperuserMenuSetting();
			setting.Key = SuperuserMenuHostRows.Text( json, "key" );
			setting.Title = SuperuserMenuHostRows.Text( json, "title" );
			setting.Description = SuperuserMenuHostRows.Text( json, "description" );
			setting.Group = SuperuserMenuHostRows.Text( json, "group" );
			setting.Section = SuperuserMenuHostRows.Text( json, "section" );
			setting.Kind = SuperuserMenuHostRows.Text( json, "kind" );
			setting.Min = SuperuserMenuHostRows.Float( json, "min" );
			setting.Max = SuperuserMenuHostRows.Float( json, "max" );
			setting.Choices = SuperuserMenuHostRows.Texts( json, "choices" );
			setting.Step = SuperuserMenuHostRows.Float( json, "step" );
			setting.HasDefault = json["default"] is not null;
			setting.Default = SuperuserMenuHostRows.Text( json, "default" );
			var source = json["value"] is not null ? "value" : json["last"] is not null ? "last" : "default";
			setting.Value = SuperuserMenuHostRows.Text( json, source );
			if ( json["overrides"] is JsonArray overrides )
			{
				for ( int j = 0; j < overrides.Count && j < SuperuserSettingValues.MaximumOverrides; j++ )
				{
					if ( overrides[j] is not JsonObject entry || entry["value"] is not JsonValue value ) continue;
					var rank = SuperuserMenuHostRows.Text( entry, "rank" );
					if ( rank != "" ) setting.SetOverride( rank, SuperuserMenuHostRows.Value( value ) );
				}
			}
			settings.Add( setting );
		}
	}

	// The logs this admin may read (tabs) and, for owners, the audit log's storage
	static void Logs( SuperuserMenuData menu, JsonObject json )
	{
		var kinds = menu.LogKinds();
		kinds.Clear();
		var texts = SuperuserMenuHostRows.Texts( json, "kinds" );
		for ( int i = 0; i < texts.Count && i < 8; i++ ) kinds.Add( texts[i] );
		if ( json["store"] is not JsonObject stored ) return;
		var store = menu.AuditStore();
		store.RetentionDays = SuperuserMenuHostRows.Int( stored, "retention" );
		store.MinimumDays = SuperuserMenuHostRows.Int( stored, "minimum" );
		store.MaximumDays = SuperuserMenuHostRows.Int( stored, "maximum" );
		store.OldestTicks = SuperuserMenuHostRows.Long( stored, "oldest" );
		store.Bytes = SuperuserMenuHostRows.Long( stored, "bytes" );
		store.LastExport = SuperuserMenuHostRows.Text( stored, "lastExport" );
	}

	// A list whose version moved goes stale (fetched again where a screen still shows it)
	static void Versions( SuperuserMenuData menu, JsonArray array, Dictionary<string, int> versions )
	{
		for ( int i = 0; i < array.Count && i < MostRows; i++ )
		{
			if ( array[i] is not JsonObject json ) continue;
			var name = SuperuserMenuHostRows.Text( json, "list" );
			var version = SuperuserMenuHostRows.Int( json, "version" );
			if ( versions.ContainsKey( name ) && versions[name] != version )
			{
				menu.ListChanged( name );
				// The audit log's pages are the Logs section's own (Log): asked for again
				if ( name == "audit" ) menu.ForgetLogs();
			}
			versions[name] = version;
		}
	}
}

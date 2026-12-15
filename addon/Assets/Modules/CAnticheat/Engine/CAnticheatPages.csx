/// <summary>
/// CAnticheat's lists for the menu, a page at a time ({"count":N,"items":[…]}, at most 20 items): canticheat.summary
/// (one item: the switches, the preset in force and the last day's flags), canticheat.checks (a row per check),
/// canticheat.flags (newest first; key "" every check, a check id, or "player:&lt;Steam ID&gt;") and canticheat.evidence
/// (key: a flag id; its row and its bundle). Also /ac's answer.
/// </summary>
public static class CAnticheatPages
{
	const int Size = 20;
	const long Day = 86400;

	/// <summary>The page, or null for a list it doesn't know.</summary>
	public static string Page( CAnticheatModule module, Connection caller, string list, string key, string search, int page )
	{
		if ( list == "canticheat.summary" ) return Wrap( One( Summary( module ) ), 1 );
		if ( list == "canticheat.checks" ) return Checks( module, Math.Max( 0, page ) );
		if ( list == "canticheat.flags" ) return Flags( module, caller, key ?? "", (search ?? "").Trim().ToLowerInvariant(), Math.Max( 0, page ) );
		if ( list == "canticheat.evidence" ) return Evidence( module, caller, key ?? "" );
		return null;
	}

	static JsonObject Summary( CAnticheatModule module )
	{
		var settings = module.Config;
		var since = CAnticheatModule.UnixNow() - Day;
		var item = new JsonObject();
		item["on"] = JsonValue.Create( settings.On );
		item["dryRun"] = JsonValue.Create( settings.DryRun );
		item["silent"] = JsonValue.Create( settings.Silent );
		item["action"] = JsonValue.Create( settings.Action );
		item["preset"] = JsonValue.Create( Superuser.SettingPresetOf( CAnticheatSettings.Module, "" ) ?? "" );
		item["flags24h"] = JsonValue.Create( module.Flags.CountSince( "", "", since ) );
		item["checks"] = JsonValue.Create( module.Checks.Count );
		var last = module.Flags.Last( "" );
		item["lastId"] = JsonValue.Create( last is null ? "" : last.Id );
		item["lastText"] = JsonValue.Create( last is null ? "" : $"{last.Name} {CAnticheatUi.Outcome( last.Action, last.DryRun, last.Failed )} by {Title( module, last.Check )}: {last.Reason}" );
		return item;
	}

	static string Checks( CAnticheatModule module, int page )
	{
		var items = new JsonArray();
		var checks = module.Checks;
		var since = CAnticheatModule.UnixNow() - Day;
		for ( int i = page * Size; i < checks.Count && items.Count < Size; i++ )
		{
			var check = checks[i];
			var id = check.Id();
			var row = new JsonObject();
			row["id"] = JsonValue.Create( id );
			row["title"] = JsonValue.Create( check.Title() );
			row["description"] = JsonValue.Create( check.Description() );
			row["actions"] = JsonValue.Create( check.Actions() );
			row["on"] = JsonValue.Create( module.Config.CheckOn( id ) );
			row["action"] = JsonValue.Create( module.Config.CheckAction( id ) );
			row["sensitivity"] = JsonValue.Create( Superuser.SettingPresetOf( CAnticheatSettings.Module, "canticheat." + id ) ?? "" );
			row["flags24h"] = JsonValue.Create( module.Flags.CountSince( id, "", since ) );
			var last = module.Flags.Last( id );
			row["lastAt"] = JsonValue.Create( last is null ? 0L : last.At );
			row["lastName"] = JsonValue.Create( last is null ? "" : last.Name );
			row["basic"] = module.Config.Keys( id, false );
			row["advanced"] = module.Config.Keys( id, true );
			items.Add( row );
		}

		return Wrap( items, checks.Count );
	}

	static string Flags( CAnticheatModule module, Connection caller, string key, string search, int page )
	{
		var check = key.StartsWith( "player:" ) ? "" : key;
		var steamId = key.StartsWith( "player:" ) ? key.Substring( 7 ) : "";
		var total = new int[1];
		var flags = module.Flags.Page( check, steamId, search, page, Size, total );
		var canShot = MaySeeScreenshots( caller );
		var items = new JsonArray();
		foreach ( var flag in flags )
		{
			var row = flag.Row();
			if ( !canShot ) row.Remove( "screenshot" );
			row["checkTitle"] = JsonValue.Create( Title( module, flag.Check ) );
			items.Add( row );
		}

		return Wrap( items, total[0] );
	}

	static string Evidence( CAnticheatModule module, Connection caller, string flagId )
	{
		var flag = module.Flags.Find( flagId );
		if ( flag is null ) return Wrap( new JsonArray(), 0 );
		var canShot = MaySeeScreenshots( caller );
		var row = flag.Row();
		row["checkTitle"] = JsonValue.Create( Title( module, flag.Check ) );
		var text = flag.HasEvidence ? module.Store.ReadEvidence( flag.Id ) : null;
		var bundle = text is null ? null : JsonNode.Parse( text ) as JsonObject;
		if ( !canShot )
		{
			row.Remove( "screenshot" );
			if ( bundle is not null ) bundle.Remove( "screenshot" );
		}
		else if ( flag.ScreenshotId != "" )
		{
			row["screenshotStatus"] = JsonValue.Create( Superuser.ScreenshotStatus( flag.ScreenshotId ) );
		}

		row["bundle"] = bundle;
		return Wrap( One( row ), 1 );
	}

	static bool MaySeeScreenshots( Connection caller ) => caller is not null && Superuser.Has( caller, SuperuserPermissions.Screenshot );

	static string Title( CAnticheatModule module, string id )
	{
		foreach ( var check in module.Checks )
			if ( check.Id() == id ) return check.Title();
		return id;
	}

	static JsonArray One( JsonObject item )
	{
		var items = new JsonArray();
		items.Add( item );
		return items;
	}

	static string Wrap( JsonArray items, int count )
	{
		var root = new JsonObject();
		root["count"] = JsonValue.Create( count );
		root["items"] = items;
		return root.ToJsonString();
	}

	/// <summary>/ac: whether it is on, the preset, the last day's flags, and each check in a line.</summary>
	public static string Status( CAnticheatModule module )
	{
		var settings = module.Config;
		var since = CAnticheatModule.UnixNow() - Day;
		var preset = Superuser.SettingPresetOf( CAnticheatSettings.Module, "" ) ?? "";
		var lines = new List<string>();
		var state = settings.On ? "on" : "off";
		lines.Add( $"CAnticheat is {state} ({(preset == "" ? "custom" : preset)}{(settings.DryRun ? ", dry run" : "")}{(settings.Silent ? ", silent" : "")}); {module.Flags.CountSince( "", "", since )} flags in the last 24 h." );
		foreach ( var check in module.Checks )
		{
			var id = check.Id();
			var action = settings.CheckAction( id );
			var shown = action == "" ? "default (" + CAnticheatActions.Title( settings.Action ).ToLowerInvariant() + ")" : CAnticheatActions.Title( action ).ToLowerInvariant();
			lines.Add( $"{check.Title()}: {(settings.CheckOn( id ) ? "on" : "off")}, {shown}, {module.Flags.CountSince( id, "", since )} flags in 24 h." );
		}

		return string.Join( "\n", lines );
	}
}

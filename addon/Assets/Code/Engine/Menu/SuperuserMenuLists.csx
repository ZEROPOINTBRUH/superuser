/// <summary>
/// The paged lists of the admin menu, answered on the host for one staff member's request, one page at a time and only
/// with what their permissions let them see: players online and recently left, restrictions in force, a player's
/// profile, history, notes and addresses; ranks (<see cref="SuperuserMenuRankLists"/>), modules and modules' own lists
/// (<see cref="SuperuserMenuModuleLists"/>). Each answer is {"ok","count","pages","items"} or {"ok":false,"problem"}.
/// </summary>
public static class SuperuserMenuLists
{
	public static JsonObject Failed( string problem ) => SuperuserMenuJson.Failed( problem );

	public static JsonObject Answer( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu, Connection caller, string actor, SuperuserMenuRequest request )
	{
		string list = request.List;
		switch ( list )
		{
			case "players": return !state.SeesPlayers( actor ) ? Failed( "You can't see the players." ) : SuperuserMenuPlayerLists.Online( state, actor, request );
			case "recent": return !state.SeesPlayers( actor ) ? Failed( "You can't see the players." ) : SuperuserMenuPlayerLists.Recent( state, menu, actor, request );
			case "seen": return !state.SeesPlayers( actor ) ? Failed( "You can't see the players." ) : SuperuserMenuPlayerLists.Seen( state, menu, actor, request );
			case "restrictions": return Restrictions( state, actor, request );
			case "profile": return !state.SeesPlayers( actor ) ? Failed( "You can't see players' profiles." ) : SuperuserMenuPlayerLists.Profile( state, actor, request.Key );
			case "history": return Records( state, actor, request, false );
			case "notes": return Records( state, actor, request, true );
			case "addresses": return Addresses( state, actor, request );
			case "linked": return Linked( state, actor, request );
			case "evidence": return Evidence( state, actor, request );
			case "reports": return Reports( state, actor, request );
			case "ranks":
			case "rank":
			case "members":
			case "user":
			case "permissions":
			case "granted": return SuperuserMenuRankLists.Answer( state, actor, request );
			case "modules":
			case "module": return SuperuserMenuModuleLists.Answer( state, actor, request );
		}

		return SuperuserMenuModuleLists.Owned( state, caller, actor, request );
	}

	/// <summary>Whether the actor may see bans in force, with their reason, actor and end: ban, unban, unban.own or history.</summary>
	public static bool SeesBans( SuperuserHostState state, string actor ) => SuperuserModerationMenu.SeesBans( state.Resolver, actor );

	/// <summary>Whether the actor may see gags' reason, actor and end (that a player is gagged, every machine knows): gag, ungag or history.</summary>
	public static bool SeesGags( SuperuserHostState state, string actor ) => SuperuserModerationMenu.SeesGags( state.Resolver, actor );

	// Bans need ban, unban or history; gags need gag, ungag or history. Newest first.
	static JsonObject Restrictions( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		var bans = SeesBans( state, actor );
		var gags = SeesGags( state, actor );
		if ( request.Key == "ban" ) gags = false;
		else if ( request.Key == "gag" ) bans = false;
		else if ( request.Key != "" ) return Failed( "Restrictions are \"ban\", \"gag\" or both." );
		if ( !bans && !gags ) return Failed( "You can't see bans or gags." );

		var now = SuperuserHostState.Now();
		var matches = new List<SuperuserModerationRecord>();
		var records = state.Data.Ledger.All();
		var limit = Math.Min( records.Count, SuperuserModerationLedger.MaximumRecords );
		for ( var i = limit - 1; i >= 0; i-- )
		{
			var record = records[i];
			if ( !record.IsActive( now ) ) continue;
			if ( record.Kind == SuperuserModerationKind.Ban ? !bans : !gags ) continue;
			if ( request.Search != "" && !SuperuserModerationMenu.MatchesRestriction( request.Search, record, SuperuserMenuJson.Name( state, record.Target ), SuperuserMenuJson.Name( state, record.Actor ) ) ) continue;
			matches.Add( record );
		}

		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( Restriction( state, matches[i] ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	static JsonObject Restriction( SuperuserHostState state, SuperuserModerationRecord record )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( record.Id );
		json["kind"] = JsonValue.Create( SuperuserMenuJson.Kind( record.Kind ) );
		json["steamId"] = JsonValue.Create( record.Target );
		json["name"] = JsonValue.Create( SuperuserMenuJson.Name( state, record.Target ) );
		json["reason"] = JsonValue.Create( record.Reason );
		json["actorSteamId"] = JsonValue.Create( record.Actor == SuperuserRankResolver.Console ? "" : record.Actor );
		json["actorName"] = JsonValue.Create( SuperuserMenuJson.Name( state, record.Actor ) );
		json["created"] = JsonValue.Create( SuperuserMenuJson.Ticks( record.Created ) );
		json["expires"] = JsonValue.Create( SuperuserMenuJson.Ticks( record.Expires ) );
		SuperuserModerationMenu.WritePunishmentMeta( json, record, SuperuserMenuJson.Edits( state, record ) );
		return json;
	}

	// A player's history (everything but notes) or notes, newest first; both need the history permission
	static JsonObject Records( SuperuserHostState state, string actor, SuperuserMenuRequest request, bool notes )
	{
		if ( !SuperuserSteamId.IsValid( request.Key ) ) return Failed( "Name a player by Steam ID." );
		if ( !state.Has( actor, SuperuserPermissions.History ) ) return Failed( "You can't see players' history." );
		var matches = new List<SuperuserModerationRecord>();
		var records = state.Data.Ledger.All();
		for ( var i = records.Count - 1; i >= 0; i-- )
		{
			var record = records[i];
			if ( record.Target != request.Key || (record.Kind == SuperuserModerationKind.Note) != notes ) continue;
			if ( notes && record.IsRevoked ) continue;
			matches.Add( record );
		}

		var now = SuperuserHostState.Now();
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( SuperuserMenuJson.Record( state, matches[i], now ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	// The addresses a player was seen from, newest first: only for staff with admin.players.ip
	static JsonObject Addresses( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		if ( !SuperuserSteamId.IsValid( request.Key ) ) return Failed( "Name a player by Steam ID." );
		if ( !state.Has( actor, SuperuserPermissions.Ip ) ) return Failed( "You can't see players' addresses." );
		var player = state.Menu.Seen.Player( request.Key );
		var addresses = player is null ? new List<string>() : player.Addresses();
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( addresses.Count, request.Page );
		for ( var i = first; i < addresses.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( JsonValue.Create( addresses[i] ) );
		return SuperuserMenuJson.Page( items, addresses.Count );
	}

	// Linked accounts for a player (staff links, family sharing, shared tokens/IPs/networks, flagged matches): only for admin.evasion.review; never raw IPs or hashes
	static JsonObject Linked( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		if ( !SuperuserSteamId.IsValid( request.Key ) ) return Failed( "Name a player by Steam ID." );
		if ( !state.Has( actor, SuperuserPermissions.EvasionReview ) ) return Failed( "You can't review ban evasion." );
		var now = SuperuserHostState.Now();
		var linked = SuperuserEvasionMenu.Linked( state.Data.Identities, state.Evasion.Result( request.Key ), request.Key );
		var banned = new HashSet<string>();
		for ( var i = 0; i < linked.Count && i < SuperuserEvasionMenu.MaximumLinked; i++ )
			if ( state.Data.Ledger.Active( linked[i].SteamId, SuperuserModerationKind.Ban, now ) is not null ) banned.Add( linked[i].SteamId );
		linked.Sort( ( a, b ) => a.Priority != b.Priority ? a.Priority.CompareTo( b.Priority )
			: banned.Contains( b.SteamId ).CompareTo( banned.Contains( a.SteamId ) ) != 0 ? banned.Contains( b.SteamId ).CompareTo( banned.Contains( a.SteamId ) )
			: string.CompareOrdinal( a.SteamId, b.SteamId ) );
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( linked.Count, request.Page );
		for ( var i = first; i < linked.Count && i < first + SuperuserMenuHost.PageSize; i++ )
		{
			var entry = linked[i];
			var row = new JsonObject();
			row["steamId"] = JsonValue.Create( entry.SteamId );
			row["name"] = JsonValue.Create( SuperuserMenuJson.Name( state, entry.SteamId ) );
			row["why"] = JsonValue.Create( entry.Why );
			row["banned"] = JsonValue.Create( banned.Contains( entry.SteamId ) );
			items.Add( row );
		}

		return SuperuserMenuJson.Page( items, linked.Count );
	}

	// Evidence rows behind a player's latest ban-evasion score: only for admin.evasion.review; never raw IPs or hashes
	static JsonObject Evidence( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		if ( !SuperuserSteamId.IsValid( request.Key ) ) return Failed( "Name a player by Steam ID." );
		if ( !state.Has( actor, SuperuserPermissions.EvasionReview ) ) return Failed( "You can't review ban evasion." );
		var rows = SuperuserEvasionMenu.Evidence( state.Evasion.Result( request.Key ) );
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( rows.Count, request.Page );
		for ( var i = first; i < rows.Count && i < first + SuperuserMenuHost.PageSize; i++ )
		{
			var entry = rows[i];
			var row = new JsonObject();
			row["signal"] = JsonValue.Create( SuperuserEvasionMenu.SignalTitle( entry.Signal ) );
			row["points"] = JsonValue.Create( entry.Points );
			row["detail"] = JsonValue.Create( entry.Text );
			items.Add( row );
		}

		return SuperuserMenuJson.Page( items, rows.Count );
	}

	// Open player reports, newest first: only for staff with admin.reports.read; vanished players never leak online names
	static JsonObject Reports( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		if ( !state.Has( actor, SuperuserPermissions.ReportsRead ) ) return Failed( "You can't read player reports." );
		var all = state.Data.Reports.All();
		var matches = new List<SuperuserReport>();
		for ( var i = all.Count - 1; i >= 0 && matches.Count < SuperuserReportBook.MaximumReports; i-- )
		{
			var report = all[i];
			if ( !report.IsOpen ) continue;
			if ( request.Search != "" && !MatchesReport( state, actor, report, request.Search ) ) continue;
			matches.Add( report );
		}

		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( ReportRow( state, actor, matches[i] ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	static bool MatchesReport( SuperuserHostState state, string actor, SuperuserReport report, string search )
	{
		if ( SuperuserMenuJson.Matches( search, VisibleName( state, actor, report.Target ), report.Target ) ) return true;
		if ( SuperuserMenuJson.Matches( search, VisibleName( state, actor, report.Reporter ), report.Reporter ) ) return true;
		var lower = search.ToLowerInvariant();
		return report.Text.ToLowerInvariant().Contains( lower ) || report.Id.StartsWith( lower );
	}

	static JsonObject ReportRow( SuperuserHostState state, string actor, SuperuserReport report )
	{
		var row = new JsonObject();
		row["id"] = JsonValue.Create( report.Id );
		row["shortId"] = JsonValue.Create( report.ShortId );
		row["reporterSteamId"] = JsonValue.Create( report.Reporter );
		row["reporterName"] = JsonValue.Create( VisibleName( state, actor, report.Reporter ) );
		row["targetSteamId"] = JsonValue.Create( report.Target );
		row["targetName"] = JsonValue.Create( VisibleName( state, actor, report.Target ) );
		row["text"] = JsonValue.Create( report.Text );
		row["created"] = JsonValue.Create( SuperuserMenuJson.Ticks( report.Created ) );
		return row;
	}

	static string VisibleName( SuperuserHostState state, string actor, string steamId )
	{
		if ( state.Vanish.IsVanished( steamId ) && !state.Vanish.MayFind( state, actor ) ) return state.Menu.Seen.Name( steamId );
		return SuperuserMenuJson.Name( state, steamId );
	}
}

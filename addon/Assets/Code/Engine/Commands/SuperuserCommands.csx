/// <summary>Superuser's own commands: what they take, and which handler runs each.</summary>
public static class SuperuserCommands
{
	public static void Register( SuperuserHostState state )
	{
		foreach ( var command in Descriptors() ) Add( state, command, false );
		// Anyone may try these: the setting's own key (admin.settings.<key>) or admin.settings.edit decides, on the host
		foreach ( var command in SettingDescriptors() ) Add( state, command, true );
	}

	static void Add( SuperuserHostState state, SuperuserCommandDescriptor command, bool open )
	{
		var problem = state.Dispatcher.Register( command, SuperuserDispatcher.SuperuserOwner, open );
		if ( problem is not null ) Log.Warning( "Superuser: " + problem );
	}

	/// <summary>
	/// Adds the players a command acts on that no player argument names, so its audit rows name them: /amend's
	/// punishment ID stands for the punished player.
	/// </summary>
	public static void NameTargets( SuperuserHostState state, SuperuserDispatch dispatch )
	{
		if ( dispatch.Targets is null ) return;
		if ( dispatch.Command.Name == "amend" )
		{
			var record = state.Data.Ledger.Find( dispatch.Arguments.Text( "id" ) );
			if ( record is not null && !dispatch.Targets.Contains( record.Target ) ) dispatch.Targets.Add( record.Target );
			return;
		}

		if ( dispatch.Command.Name != "reports" || !dispatch.Arguments.Has( "id" ) ) return;
		var what = dispatch.Arguments.Text( "what" ).Trim().ToLowerInvariant();
		if ( what != "handle" && what != "dismiss" ) return;
		var report = state.Data.Reports.Find( dispatch.Arguments.Text( "id" ) );
		if ( report is not null && !dispatch.Targets.Contains( report.Target ) ) dispatch.Targets.Add( report.Target );
	}

	public static SuperuserCommandResult Run( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, SuperuserDispatch dispatch )
	{
		var arguments = dispatch.Arguments;
		string name = dispatch.Command.Name;
		switch ( name )
		{
			case "help": return Help( state, actor, arguments );
			case "claim": return state.Claim.Run( state, host, actor, arguments.Text( "code" ) );
			case "rank": return SuperuserRankActions.Rank( state, host, actor, arguments );
			case "rankof": return SuperuserCommandResult.Success( SuperuserRankActions.Describe( state, arguments.Player( "target" ), SuperuserHostState.Now() ) );
			case "kick": return SuperuserModerationActions.Kick( state, actor, arguments );
			case "ban": return SuperuserModerationActions.Restrict( state, host, actor, arguments, SuperuserModerationKind.Ban );
			case "gag": return SuperuserModerationActions.Restrict( state, host, actor, arguments, SuperuserModerationKind.VoiceGag );
			case "unban": return SuperuserModerationActions.Lift( state, host, actor, arguments, SuperuserModerationKind.Ban );
			case "ungag": return SuperuserModerationActions.Lift( state, host, actor, arguments, SuperuserModerationKind.VoiceGag );
			case "warn": return SuperuserModerationActions.Warn( state, host, actor, arguments );
			case "unwarn": return SuperuserModerationActions.Unwarn( state, actor, arguments );
			case "note": return SuperuserModerationActions.Note( state, actor, arguments );
			case "unnote": return SuperuserModerationActions.Unnote( state, actor, arguments );
			case "history": return SuperuserModerationActions.History( state, arguments );
			case "record": return SuperuserPunishmentEditActions.Show( state, actor, arguments );
			case "amend": return SuperuserPunishmentEditActions.Amend( state, actor, arguments );
			case "banip": return SuperuserPunishmentEditActions.BanIp( state, host, actor, arguments );
			case "rollback": return SuperuserRollbackActions.Run( state, host, actor, arguments );
			case "recent": return SuperuserCommandResult.Success( string.Join( "\n", state.Departures.Page( arguments.Has( "page" ) ? (int)arguments.Integer( "page" ) - 1 : 0, SuperuserHostState.Now(), state.Vanish.MayFind( state, actor ) ) ) );
			case "alerts": return Alerts( state, actor, arguments );
			case "report": return SuperuserReportActions.File( state, host, caller, actor, arguments );
			case "reports": return SuperuserReportActions.Reports( state, host, actor, arguments );
			case "punish": return SuperuserPunishActions.Punish( state, host, actor, arguments );
			case "punishments": return SuperuserPunishActions.Rules( state );
			case "punishment": return SuperuserPunishActions.Edit( state, arguments );
			case "evasion": return SuperuserEvasionActions.Run( state, actor, dispatch );
			case "screenshot": return Screenshot( state, host, caller, arguments );
			case "screenshots": return Screenshots( state, host, caller, arguments );
			case "vanish": return state.Vanish.Run( state, host, caller, actor, true );
			case "unvanish": return state.Vanish.Run( state, host, caller, actor, false );
			case "modules": return state.Modules.List();
			case "module": return state.Modules.Toggle( state, host, arguments.Text( "id" ), arguments.Text( "state" ) == "on" );
			case "set": return SuperuserSettingActions.Set( state, host, caller, actor, arguments, false );
			case "reset": return SuperuserSettingActions.Set( state, host, caller, actor, arguments, true );
			case "preset": return SuperuserSettingActions.Preset( state, actor, arguments );
			case "group": return SuperuserRankDefinitionActions.Group( state, host, actor, arguments );
			case "user": return SuperuserRankDefinitionActions.User( state, host, actor, arguments );
			case "explain": return SuperuserRankDefinitionActions.Explain( state, arguments );
			case "audit": return Audit( state, host, caller, actor, arguments );
			case "storage": return state.Storage.Run( state, actor, arguments.Text( "action" ) );
		}

		return SuperuserCommandResult.Refused( "unsupported", $"/{name} has no handler." );
	}

	static List<SuperuserCommandDescriptor> Descriptors()
	{
		var players = SuperuserTargetPolicy.PunitiveOnlinePlayer;
		var anyone = SuperuserTargetPolicy.PunitiveAnyPlayer;
		return new List<SuperuserCommandDescriptor>
		{
			Read( "help", SuperuserPermissions.Help, "List your commands, or explain one." ).Argument( SuperuserArgumentDescriptor.Text( "command", "The command to explain." ).Optional() ),
			Change( "rank", SuperuserPermissions.RanksManage, "Set a player's rank (player, a group, or owner), for good or for a length of time.", anyone )
				.Argument( SuperuserArgumentDescriptor.Text( "rank", "The rank to give." ) )
				.Argument( SuperuserArgumentDescriptor.Duration( "length", "For how long: 30m, 2h, 7d; perm or left out for good. Then they go back to the rank they had." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Text( "back", "After a length: the ranks to go back to instead, comma-separated (player for none)." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Integer( "until", "After back: end at this time (UTC Unix seconds) instead of after the length." ).Between( 1, SuperuserUtc.MaximumSeconds ).Optional() ),
			Read( "rankof", SuperuserPermissions.RanksManage, "Show a player's rank, and how long a temporary one has left." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose rank: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) ),
			Change( "kick", SuperuserPermissions.Kick, "Remove a player from the server.", players ).Argument( Reason() ),
			Change( "ban", SuperuserPermissions.Ban, "Ban a player, online or not, for a length of time or for good.", anyone ).Argument( Length() ).Argument( Reason() ),
			Change( "unban", SuperuserPermissions.Unban, "Lift a player's ban (with unban.own: only a ban you made).", SuperuserTargetPolicy.AnyPlayer )
				.OrNarrow( SuperuserPermissions.UnbanOwn ).Argument( Reason() ),
			Change( "banip", SuperuserPermissions.BanIp, "Ban a player and the network address they joined from (dedicated servers).", anyone )
				.Argument( Length() ).Argument( Reason() ),
			Change( "gag", SuperuserPermissions.Gag, "Stop a player's voice and drop their public chat for a length of time.", anyone ).Argument( Length() ).Argument( Reason() ),
			Change( "ungag", SuperuserPermissions.Ungag, "Lift a player's gag.", SuperuserTargetPolicy.AnyPlayer ).Argument( Reason() ),
			Change( "warn", SuperuserPermissions.Warn, "Warn a player; enough warnings punish on their own.", anyone ).Argument( Reason() ),
			Change( "unwarn", SuperuserPermissions.Unwarn, "Remove one of a player's warnings; it stays in their history.", anyone )
				.Argument( SuperuserArgumentDescriptor.Text( "warning", "The warning's id, from their history." ) ).Argument( Reason() ),
			Change( "note", SuperuserPermissions.Note, "Leave a note on a player for staff; they never see it.", anyone )
				.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The note." ) ),
			Change( "unnote", SuperuserPermissions.Note, "Remove one of a player's staff notes.", anyone )
				.Argument( SuperuserArgumentDescriptor.Text( "note", "The note's id." ) ),
			Change( "screenshot", SuperuserPermissions.Screenshot, "See what a player's game shows: their machine sends a screenshot of its own rendered frame.", players )
				.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why, for the record." ).Optional() ),
			Read( "screenshots", SuperuserPermissions.Screenshot, "Open a player's kept screenshots in the viewer, online or not." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose screenshots: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) ),
			Read( "history", SuperuserPermissions.History, "A player's bans, gags, warnings, notes and kicks, newest first." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose history.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Integer( "page", "The page, from 1." ).Between( 1, 1000 ).Optional() ),
			Read( "record", SuperuserPermissions.History, "Show a punishment by its ID (the one on the ban screen): its state, who made it and every change." )
				.Argument( SuperuserArgumentDescriptor.Text( "id", "The punishment ID, e.g. 3f2a9c1d." ) ),
			new SuperuserCommandDescriptor( "amend", SuperuserPermissions.Amend, "Change a punishment's length (from when it was made) or reason; the change is kept in its history.",
					SuperuserExecutionPolicy.ChangesState )
				.OrNarrow( SuperuserPermissions.AmendOwn )
				.Argument( SuperuserArgumentDescriptor.Text( "id", "The punishment ID, e.g. 3f2a9c1d." ) )
				.Argument( SuperuserArgumentDescriptor.Choice( "what", "length or reason.", new List<string> { "length", "reason" } ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "value", "The new length (30m, 7d, perm) or reason." ) ),
			new SuperuserCommandDescriptor( "rollback", SuperuserPermissions.Rollback, "Undo a staff member's bans, gags, warnings, notes, unbans and edits over a period: preview, then confirm.",
					SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Player( "staff", "The staff member whose actions are undone.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Duration( "period", "How far back: 2h, 7d." ) )
				.Argument( SuperuserArgumentDescriptor.Choice( "confirm", "confirm, to apply the plan you previewed.", new List<string> { "confirm" } ).Optional() ),
			Read( "recent", SuperuserPermissions.History, "Players who left this session, newest first: name them in offline actions." )
				.Argument( SuperuserArgumentDescriptor.Integer( "page", "The page, from 1." ).Between( 1, 1000 ).Optional() ),
			Read( "alerts", SuperuserPermissions.History, "Join alerts of players online now (returning offenders, flagged accounts), or dismiss one." )
				.Argument( SuperuserArgumentDescriptor.Text( "what", "A page (from 1), or dismiss to take a player's alert away." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "After dismiss: whose alert.", SuperuserTargetPolicy.AnyPlayer ).Optional() ),
			new SuperuserCommandDescriptor( "report", SuperuserPermissions.Report, "Report a player to staff.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "The player to report: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "reason", $"What happened (1-{SuperuserModerationRecord.MaximumReasonLength} characters)." ) ),
			new SuperuserCommandDescriptor( "reports", SuperuserPermissions.ReportsRead, "List open player reports, or mark one handled or dismissed.",
					SuperuserExecutionPolicy.ChangesState )
				.OrNarrow( SuperuserPermissions.ReportsHandle )
				.Argument( SuperuserArgumentDescriptor.Text( "what", "A page (from 1), or handle or dismiss." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Text( "id", "After handle or dismiss: the report ID." ).Optional() ),
			Change( "punish", SuperuserPermissions.Punish, "Punish a player by a template: their next step on its ladder, within your rank's limits.", anyone )
				.Argument( SuperuserArgumentDescriptor.Text( "template", "The template, e.g. harassment (see /punishments)." ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "note", "Added to the template's reason." ).Optional() ),
			Read( "punishments", SuperuserPermissions.Punish, "List the punishment templates and their ladders, rank limits and warning-points rules." ),
			new SuperuserCommandDescriptor( "punishment", SuperuserPermissions.PunishmentManage, "Change a rank's limit, when warning points expire, or a warning-points escalation.",
					SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "limit, expiry, escalation or template.", new List<string> { "limit", "expiry", "escalation", "template" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "first", "limit: the rank. expiry: days. escalation: points." ) )
				.Argument( SuperuserArgumentDescriptor.Text( "second", "limit: ban or gag. escalation: kick, ban, gag or none." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Text( "third", "limit: a length (30m, 7d, perm) or none. escalation: the ban or gag length." ).Optional() ),
			new SuperuserCommandDescriptor( "evasion", SuperuserPermissions.EvasionReview, "Show a player's ban-evasion score and evidence, or link, unlink (dismiss) or reset a match.",
					SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "what", "A player (name or Steam ID), or link, unlink or reset." ) )
				.Argument( SuperuserArgumentDescriptor.Player( "player", "After link, unlink or reset: the player.", anyone ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Player( "account", "After link, unlink or reset: the banned account (default: the one their score points to).", anyone ).Optional() ),
			new SuperuserCommandDescriptor( "vanish", SuperuserPermissions.Vanish,
				"Hide yourself from players without vanish: no body, voice, sounds, nameplate or scoreboard row for them, and they can't hurt you. "
				+ "You deal no damage and can't spawn, use tools, physgun or carry things, use or sit while vanished. Not while seated.", SuperuserExecutionPolicy.ChangesState ),
			new SuperuserCommandDescriptor( "unvanish", SuperuserPermissions.Vanish, "Become visible to everyone again.", SuperuserExecutionPolicy.ChangesState ),
			Read( "modules", SuperuserPermissions.ModulesManage, "List the installed modules and why any isn't running." ),
			new SuperuserCommandDescriptor( "module", SuperuserPermissions.ModulesManage, "Turn a module on or off.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "id", "The module's id." ) )
				.Argument( SuperuserArgumentDescriptor.Choice( "state", "on or off.", new List<string> { "on", "off" } ) ),
			new SuperuserCommandDescriptor( "preset", SuperuserPermissions.SettingsPresets, "List, save, load or delete a module's setting presets.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "list, save, load or delete.", new List<string> { "list", "save", "load", "delete" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "module", "The module's id." ) )
				.Argument( SuperuserArgumentDescriptor.Text( "name", "The preset's name." ).Optional() )
				.Argument( SuperuserArgumentDescriptor.Text( "group", "Load only this settings group." ).Optional() ),
			new SuperuserCommandDescriptor( "group", SuperuserPermissions.RanksDefine, "Create, change or delete a rank (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "What to change.", new List<string> { "create", "delete", "restore", "immunity", "parents", "allow", "deny", "unset", "limit" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "rank", "The rank's id." ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "value", "Immunity and parents (create), immunity, parents, a permission key, or ban|gag and a length (limit)." ).Optional() ),
			new SuperuserCommandDescriptor( "user", SuperuserPermissions.RanksDefine, "Allow, deny or unset a permission for one player directly (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "allow, deny or unset.", new List<string> { "allow", "deny", "unset" } ) )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The permission key." ) ),
			Read( "explain", SuperuserPermissions.PermissionsExplain, "Why a player has a permission, or doesn't." )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The permission key." ) ),
			new SuperuserCommandDescriptor( "storage", SuperuserPermissions.StorageManage, "Check storage, convert legacy files or save pending changes (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "status, convert or flush.", new List<string> { "status", "convert", "flush" } ) ),
			new SuperuserCommandDescriptor( "audit", SuperuserPermissions.AuditManage, "Export the audit log to the server's data folder (owners).", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Choice( "action", "export.", new List<string> { "export" } ) )
				.Argument( SuperuserArgumentDescriptor.Text( "value", "24h, 7d, 30d or all." ) ),
		};
	}

	static List<SuperuserCommandDescriptor> SettingDescriptors()
	{
		return new List<SuperuserCommandDescriptor>
		{
			new SuperuserCommandDescriptor( "set", SuperuserPermissions.SettingsEdit, "Change a setting, or one rank's own value of it.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The setting's key." ) )
				.Argument( SuperuserArgumentDescriptor.Text( "value", "The new value (quote text with spaces)." ) )
				.Argument( SuperuserArgumentDescriptor.Choice( "for", "--rank for one rank, or --add or --remove for one item in a server list.",
					new List<string> { SuperuserSettingActions.RankFlag, SuperuserSettingActions.AddFlag, SuperuserSettingActions.RemoveFlag } ).Optional() ).Argument( Rank() ),
			new SuperuserCommandDescriptor( "reset", SuperuserPermissions.SettingsEdit, "Restore a setting, its category, or one rank's override.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Text( "key", "The setting's key." ) )
				.Argument( SuperuserArgumentDescriptor.Choice( "for", "--rank for one rank, or --category for this setting's category.",
					new List<string> { SuperuserSettingActions.RankFlag, SuperuserSettingActions.CategoryFlag } ).Optional() ).Argument( Rank() ),
		};
	}

	static SuperuserArgumentDescriptor Rank() => SuperuserArgumentDescriptor.Text( "rank", "The rank (after --rank)." ).Optional();


	// Owners only, whatever the permission says: an export range (days kept are the audit.retention_days setting)
	static SuperuserCommandResult Audit( SuperuserHostState state, SuperuserHost host, Connection caller, string actor, SuperuserArguments arguments )
	{
		var may = state.Resolver.MayEditRanks( actor );
		if ( !may.IsAllowed ) return SuperuserCommandResult.Refused( "denied", "Only owners manage the audit log." );
		return state.Menu.Audit.Export( state, caller, arguments.Text( "value" ).Trim().ToLowerInvariant() );
	}

	static SuperuserCommandDescriptor Read( string name, string permission, string description )
		=> new SuperuserCommandDescriptor( name, permission, description, SuperuserExecutionPolicy.ReadOnly );

	static SuperuserCommandDescriptor Change( string name, string permission, string description, SuperuserTargetPolicy policy )
		=> new SuperuserCommandDescriptor( name, permission, description, SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "The player: their exact name, or a Steam ID.", policy ) );

	static SuperuserArgumentDescriptor Reason() => SuperuserArgumentDescriptor.Remainder( "reason", "Why, for the record and the player." ).Optional();

	static SuperuserArgumentDescriptor Length() => SuperuserArgumentDescriptor.Duration( "length", "How long: 30m, 2h, 7d or perm." );

	static SuperuserCommandResult Screenshot( SuperuserHostState state, SuperuserHost host, Connection caller, SuperuserArguments arguments )
	{
		var target = state.FindPlayer( arguments.Player( "target" ) );
		var request = state.Screenshots.Request( state, host, caller, "Console", target, arguments.Has( "reason" ) ? arguments.Text( "reason" ) : "" );
		if ( request is null ) return SuperuserCommandResult.Refused( "conflict", state.Screenshots.Refusal );
		var where = caller is null ? $"it is kept in {SuperuserScreenshots.Folder}/" : "it opens for you when it arrives";
		return SuperuserCommandResult.Success( $"Asked {request.TargetName} for a screenshot ({request.Id}); {where}." );
	}

	static SuperuserCommandResult Screenshots( SuperuserHostState state, SuperuserHost host, Connection caller, SuperuserArguments arguments )
	{
		if ( caller is null ) return SuperuserCommandResult.Refused( "unsupported", "Screenshots open in the game's viewer; the console can't show them." );
		var target = arguments.Player( "target" );
		state.Screenshots.Open( host, caller, target );
		return SuperuserCommandResult.Success( $"Opening the kept screenshots of {target}." );
	}

	static bool Digits( string text )
	{
		foreach ( var character in text )
			if ( character < '0' || character > '9' ) return false;
		return true;
	}

	const int AlertsPageSize = 20;
	const int AlertLinesShown = 4;

	// Only the lines the caller may see (evasion findings need evasion review), 20 alerts a page, 4 lines each
	static SuperuserCommandResult Alerts( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var what = arguments.Has( "what" ) ? arguments.Text( "what" ).ToLowerInvariant() : "1";
		if ( what == "dismiss" )
		{
			if ( !arguments.Has( "target" ) ) return SuperuserCommandResult.Refused( "invalid", "Name whose alert to dismiss: /alerts dismiss <player>." );
			var target = arguments.Player( "target" );
			if ( !state.JoinWatch.Dismiss( target ) ) return SuperuserCommandResult.Refused( "notfound", $"{state.WhoFor( target, actor )} has no join alert." );
			// It goes for every staff member, so who took it away is recorded (/alerts itself is read-only, never audited)
			var dismissed = $"Dismissed the join alert on {state.WhoFor( target, actor )}.";
			var by = state.FindPlayer( actor );
			state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, actor, by is null ? "" : by.DisplayName, "alerts", "dismiss " + target,
				new List<string> { target }, "success", dismissed );
			return SuperuserCommandResult.Success( dismissed );
		}

		if ( what.Length == 0 || what.Length > 4 || !Digits( what ) || int.Parse( what ) < 1 )
			return SuperuserCommandResult.Refused( "invalid", "Give a page from 1, or dismiss <player>." );
		var page = int.Parse( what );
		var alerts = state.JoinWatch.Visible( state, actor );
		if ( alerts.Count == 0 ) return SuperuserCommandResult.Success( "No join alerts." );
		var pages = (alerts.Count + AlertsPageSize - 1) / AlertsPageSize;
		var shown = Math.Min( page, pages ) - 1;
		var now = SuperuserHostState.Now();
		var lines = new List<string> { $"Join alerts: {alerts.Count}, page {shown + 1} of {pages}" };
		foreach ( var alert in alerts.Skip( shown * AlertsPageSize ).Take( AlertsPageSize ) )
		{
			var found = alert.Lines();
			var text = string.Join( " ", found.Take( AlertLinesShown ) ) + (found.Count > AlertLinesShown ? $" … ({found.Count - AlertLinesShown} more: /history {alert.SteamId})" : "");
			lines.Add( $"{alert.Name} ({alert.SteamId}), joined {SuperuserDuration.Span( now - alert.Since )} ago: {text}" );
		}

		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	static SuperuserCommandResult Help( SuperuserHostState state, string actor, SuperuserArguments arguments )
	{
		var catalog = state.Dispatcher.Catalog( state.Resolver, actor );
		if ( !arguments.Has( "command" ) )
		{
			var names = new List<string>();
			foreach ( var command in catalog ) names.Add( "/" + command.Name );
			return SuperuserCommandResult.Success( "Your commands: " + string.Join( " ", names ) + ". Type /help <command> for one." );
		}

		var wanted = state.Dispatcher.Find( arguments.Text( "command" ).TrimStart( '/', '!' ).ToLowerInvariant() );
		foreach ( var command in catalog )
		{
			if ( wanted is null || command.Name != wanted.Name ) continue;
			var lines = new List<string> { "/" + command.Syntax() + " — " + command.Description };
			lines.AddRange( command.ArgumentHelp() );
			return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
		}

		return SuperuserCommandResult.Refused( "notfound", "You have no such command. Type /help for yours." );
	}
}

/// <summary>
/// Turns the host's menu JSON into the menu's row classes (the host feed's only reader). Lenient by field: a missing
/// or mistyped field reads as empty, so an older host never breaks a newer menu; lists are cut to their caps.
/// </summary>
public static class SuperuserMenuHostRows
{
	const int MostTexts = 256;

	public static string Text( JsonObject json, string name )
	{
		if ( json is null || json[name] is not JsonValue value ) return "";
		try
		{
			return value.GetValue<string>() ?? "";
		}
		catch ( Exception )
		{
			return "";
		}
	}

	public static long Long( JsonObject json, string name )
	{
		if ( json is null || json[name] is not JsonValue value ) return 0;
		try
		{
			return value.GetValue<long>();
		}
		catch ( Exception )
		{
			return 0;
		}
	}

	public static int Int( JsonObject json, string name )
	{
		long value = Long( json, name );
		return value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;
	}

	public static float Float( JsonObject json, string name )
	{
		if ( json is null || json[name] is not JsonValue value ) return 0f;
		try
		{
			return (float)value.GetValue<double>();
		}
		catch ( Exception )
		{
			return 0f;
		}
	}

	public static bool Bool( JsonObject json, string name )
	{
		if ( json is null || json[name] is not JsonValue value ) return false;
		try
		{
			return value.GetValue<bool>();
		}
		catch ( Exception )
		{
			return false;
		}
	}

	public static List<string> Texts( JsonObject json, string name )
	{
		var texts = new List<string>();
		if ( json is null || json[name] is not JsonArray array ) return texts;
		for ( int i = 0; i < array.Count && i < MostTexts; i++ )
			if ( array[i] is JsonValue value ) texts.Add( Value( value ) );
		return texts;
	}

	public static string Value( JsonValue value )
	{
		try
		{
			return value.GetValue<string>() ?? "";
		}
		catch ( Exception )
		{
			return "";
		}
	}

	public static SuperuserMenuPlayer Player( JsonObject json )
	{
		var player = new SuperuserMenuPlayer();
		player.SteamId = Text( json, "steamId" );
		player.Name = Text( json, "name" );
		player.Rank = Text( json, "rank" );
		player.RankTitle = Text( json, "rankTitle" );
		player.RankEndsTicks = Long( json, "rankEnds" );
		player.IsStaff = Bool( json, "staff" );
		player.Ping = Int( json, "ping" );
		player.JoinedTicks = Long( json, "joined" );
		player.Online = Bool( json, "online" );
		player.LeftTicks = Long( json, "left" );
		player.Warnings = Int( json, "warnings" );
		player.Banned = Bool( json, "banned" );
		player.BanEndsTicks = Long( json, "banEnds" );
		player.BanBy = Text( json, "banBy" );
		player.BanReason = Text( json, "banReason" );
		player.Gagged = Bool( json, "gagged" );
		player.GagEndsTicks = Long( json, "gagEnds" );
		player.GagBy = Text( json, "gagBy" );
		player.GagReason = Text( json, "gagReason" );
		player.Actions = Texts( json, "actions" );
		player.Refused = Text( json, "refused" );
		return player;
	}

	public static SuperuserMenuRestriction Restriction( JsonObject json )
	{
		var restriction = new SuperuserMenuRestriction();
		restriction.Id = Text( json, "id" );
		restriction.ShortId = ShortId( json, restriction.Id );
		restriction.Kind = Text( json, "kind" );
		restriction.SteamId = Text( json, "steamId" );
		restriction.Name = Text( json, "name" );
		restriction.Reason = Text( json, "reason" );
		restriction.ActorSteamId = Text( json, "actorSteamId" );
		restriction.ActorName = Text( json, "actorName" );
		restriction.CreatedTicks = Long( json, "created" );
		restriction.ExpiresTicks = Long( json, "expires" );
		restriction.Ip = Bool( json, "ip" );
		restriction.Policy = Bool( json, "policy" );
		restriction.Edits = Edits( json, "edits" );
		return restriction;
	}

	public static SuperuserMenuRecord Record( JsonObject json )
	{
		var record = new SuperuserMenuRecord();
		record.Id = Text( json, "id" );
		record.ShortId = ShortId( json, record.Id );
		record.Kind = Text( json, "kind" );
		record.Reason = Text( json, "reason" );
		record.ActorName = Text( json, "actorName" );
		record.ActorSteamId = Text( json, "actorSteamId" );
		record.CreatedTicks = Long( json, "created" );
		record.ExpiresTicks = Long( json, "expires" );
		record.State = Text( json, "state" );
		record.Points = Int( json, "points" );
		record.Ip = Bool( json, "ip" );
		record.Policy = Bool( json, "policy" );
		record.Edits = Edits( json, "edits" );
		return record;
	}

	static string ShortId( JsonObject json, string id )
	{
		var shortId = Text( json, "shortId" );
		if ( shortId != "" || string.IsNullOrEmpty( id ) ) return shortId;
		return id.Length > SuperuserModerationRecord.ShortIdLength ? id.Substring( 0, SuperuserModerationRecord.ShortIdLength ) : id;
	}

	public static List<SuperuserMenuEdit> Edits( JsonObject json, string name )
	{
		var edits = new List<SuperuserMenuEdit>();
		if ( json is null || json[name] is not JsonArray array ) return edits;
		for ( int i = 0; i < array.Count && i < SuperuserModerationRecord.MaximumEdits; i++ )
		{
			if ( array[i] is not JsonObject item ) continue;
			var edit = new SuperuserMenuEdit();
			edit.Field = Text( item, "field" );
			edit.From = Text( item, "from" );
			edit.To = Text( item, "to" );
			edit.ActorName = Text( item, "actorName" );
			edit.AtTicks = Long( item, "at" );
			edits.Add( edit );
		}
		return edits;
	}

	public static SuperuserMenuProfile Profile( JsonObject json )
	{
		var profile = new SuperuserMenuProfile();
		profile.SteamId = Text( json, "steamId" );
		profile.Known = Bool( json, "known" );
		profile.Name = Text( json, "name" );
		profile.Names = Texts( json, "names" );
		profile.Rank = Text( json, "rank" );
		profile.RankTitle = Text( json, "rankTitle" );
		profile.RankEndsTicks = Long( json, "rankEnds" );
		profile.Online = Bool( json, "online" );
		profile.Ping = Int( json, "ping" );
		profile.FamilyOwner = Text( json, "familyOwner" );
		profile.FamilyOwnerName = Text( json, "familyOwnerName" );
		profile.FirstSeenTicks = Long( json, "firstSeen" );
		profile.LastSeenTicks = Long( json, "lastSeen" );
		profile.Sessions = Int( json, "sessions" );
		profile.PlaytimeMinutes = Long( json, "playtimeMinutes" );
		if ( json["restrictions"] is JsonArray restrictions )
			for ( int i = 0; i < restrictions.Count && i < 2; i++ )
				if ( restrictions[i] is JsonObject record ) profile.Restrictions.Add( Record( record ) );
		profile.WarningPoints = Int( json, "warningPoints" );
		profile.HistoryCount = Int( json, "historyCount" );
		profile.NotesCount = Int( json, "notesCount" );
		profile.LinkedCount = Int( json, "linkedCount" );
		profile.AddressCount = Int( json, "addressCount" );
		profile.EvasionScore = Int( json, "evasionScore" );
		profile.EvasionThreshold = Int( json, "evasionThreshold" );
		profile.Actions = Texts( json, "actions" );
		profile.Refused = Text( json, "refused" );
		return profile;
	}

	public static SuperuserMenuLinked Linked( JsonObject json )
	{
		var linked = new SuperuserMenuLinked();
		linked.SteamId = Text( json, "steamId" );
		linked.Name = Text( json, "name" );
		linked.Why = Text( json, "why" );
		linked.Banned = Bool( json, "banned" );
		return linked;
	}

	public static SuperuserMenuEvidence Evidence( JsonObject json )
	{
		var evidence = new SuperuserMenuEvidence();
		evidence.Signal = Text( json, "signal" );
		evidence.Points = Int( json, "points" );
		evidence.Detail = Text( json, "detail" );
		return evidence;
	}

	public static SuperuserMenuReport Report( JsonObject json )
	{
		var report = new SuperuserMenuReport();
		report.Id = Text( json, "id" );
		report.ShortId = Text( json, "shortId" );
		report.ReporterSteamId = Text( json, "reporterSteamId" );
		report.ReporterName = Text( json, "reporterName" );
		report.TargetSteamId = Text( json, "targetSteamId" );
		report.TargetName = Text( json, "targetName" );
		report.Text = Text( json, "text" );
		report.CreatedTicks = Long( json, "created" );
		return report;
	}

	public static SuperuserMenuRank Rank( JsonObject json )
	{
		var rank = new SuperuserMenuRank();
		rank.Id = Text( json, "id" );
		rank.Title = Text( json, "title" );
		rank.Immunity = Int( json, "immunity" );
		rank.EffectiveImmunity = Int( json, "effectiveImmunity" );
		rank.Parents = Texts( json, "parents" );
		rank.Members = Int( json, "members" );
		rank.Allowed = Texts( json, "allowed" );
		rank.Denied = Texts( json, "denied" );
		rank.BanLimit = Text( json, "banLimit" );
		rank.GagLimit = Text( json, "gagLimit" );
		return rank;
	}

	public static SuperuserMenuRankMember Member( JsonObject json )
	{
		var member = new SuperuserMenuRankMember();
		member.SteamId = Text( json, "steamId" );
		member.Name = Text( json, "name" );
		member.Rank = Text( json, "rank" );
		member.ExpiresTicks = Long( json, "expires" );
		member.Direct = Int( json, "direct" );
		member.Allowed = Texts( json, "allowed" );
		member.Denied = Texts( json, "denied" );
		return member;
	}

	public static SuperuserMenuPermission Permission( JsonObject json )
	{
		var permission = new SuperuserMenuPermission();
		permission.Key = Text( json, "key" );
		permission.Title = Text( json, "title" );
		permission.Category = Text( json, "category" );
		permission.Description = Text( json, "description" );
		permission.Module = Text( json, "module" );
		permission.Effect = Text( json, "effect" );
		return permission;
	}

	public static SuperuserMenuModule Module( JsonObject json )
	{
		var module = new SuperuserMenuModule();
		module.Id = Text( json, "id" );
		module.Title = Text( json, "title" );
		module.Version = Text( json, "version" );
		module.Author = Text( json, "author" );
		module.Running = Bool( json, "running" );
		module.Problem = Text( json, "problem" );
		module.Description = Text( json, "description" );
		module.Source = Text( json, "source" );
		module.Enabled = Bool( json, "enabled" );
		module.Requires = Texts( json, "requires" );
		module.Added = Text( json, "added" );
		module.Commands = Texts( json, "commands" );
		module.Permissions = Texts( json, "permissions" );
		module.Sections = Texts( json, "sections" );
		module.Errors = Texts( json, "errors" );
		module.Website = Text( json, "website" );
		return module;
	}

	/// <summary>A command as the host described it; null when it can't be made (an argument this menu doesn't know).</summary>
	public static SuperuserCommandDescriptor Command( JsonObject json )
	{
		try
		{
			var policy = Bool( json, "changes" ) ? SuperuserExecutionPolicy.ChangesState : SuperuserExecutionPolicy.ReadOnly;
			var command = new SuperuserCommandDescriptor( Text( json, "name" ), Text( json, "permission" ), Text( json, "description" ), policy );
			foreach ( var alias in Texts( json, "aliases" ) ) command.Alias( alias );
			if ( json["arguments"] is JsonArray arguments )
				for ( int i = 0; i < arguments.Count && i < SuperuserCommandDescriptor.MaximumArguments; i++ )
					if ( arguments[i] is JsonObject argument ) command.Argument( Argument( argument ) );
			return command;
		}
		catch ( Exception )
		{
			return null;
		}
	}

	static SuperuserArgumentDescriptor Argument( JsonObject json )
	{
		var name = Text( json, "name" );
		var description = Text( json, "description" );
		string kind = Text( json, "kind" );
		SuperuserArgumentDescriptor argument;
		switch ( kind )
		{
			case "integer": argument = SuperuserArgumentDescriptor.Integer( name, description ); break;
			case "number": argument = SuperuserArgumentDescriptor.Number( name, description ); break;
			case "boolean": argument = SuperuserArgumentDescriptor.Boolean( name, description ); break;
			case "choice": argument = SuperuserArgumentDescriptor.Choice( name, description, Texts( json, "choices" ) ); break;
			case "duration": argument = SuperuserArgumentDescriptor.Duration( name, description ); break;
			case "player": argument = SuperuserArgumentDescriptor.Player( name, description, Target( Text( json, "target" ) ) ); break;
			default: argument = Bool( json, "remainder" ) ? SuperuserArgumentDescriptor.Remainder( name, description ) : SuperuserArgumentDescriptor.Text( name, description ); break;
		}

		if ( kind == "text" && json["choices"] is JsonArray options && options.Count > 0 )
			argument.SuggestText( Texts( json, "choices" ) );
		if ( Bool( json, "bounded" ) ) argument.Between( Number( json, "min" ), Number( json, "max" ) );
		if ( Bool( json, "optional" ) ) argument.Optional();
		return argument;
	}

	static double Number( JsonObject json, string name )
	{
		if ( json[name] is not JsonValue value ) return 0;
		try
		{
			return value.GetValue<double>();
		}
		catch ( Exception )
		{
			return 0;
		}
	}

	static SuperuserTargetPolicy Target( string policy )
	{
		switch ( policy )
		{
			case "online": return SuperuserTargetPolicy.OnlinePlayer;
			case "punitive-online": return SuperuserTargetPolicy.PunitiveOnlinePlayer;
			case "punitive-any": return SuperuserTargetPolicy.PunitiveAnyPlayer;
		}

		return SuperuserTargetPolicy.AnyPlayer;
	}

	/// <summary>Fills a log page from the host's answer ({"ok","count","pages","items"} or {"ok":false,"problem"}).</summary>
	public static void LogPage( SuperuserMenuLogPage page, JsonObject answer )
	{
		if ( !Bool( answer, "ok" ) )
		{
			page.State = "failed";
			page.Problem = Text( answer, "problem" );
			return;
		}

		page.Entries.Clear();
		if ( answer["items"] is JsonArray items )
			for ( int i = 0; i < items.Count && i < SuperuserMenuLogPage.PageSize; i++ )
				if ( items[i] is JsonObject json ) page.Entries.Add( LogEntry( json ) );
		page.Pages = Math.Max( 1, Int( answer, "pages" ) );
		page.State = "ok";
		page.Problem = "";
	}

	static SuperuserMenuLogEntry LogEntry( JsonObject json )
	{
		var entry = new SuperuserMenuLogEntry();
		entry.Id = Text( json, "id" );
		entry.AtTicks = Long( json, "at" );
		entry.ActorSteamId = Text( json, "actorSteamId" );
		entry.ActorName = Text( json, "actorName" );
		entry.TargetSteamId = Text( json, "targetSteamId" );
		entry.TargetName = Text( json, "targetName" );
		entry.Command = Text( json, "command" );
		entry.Text = Text( json, "text" );
		entry.Outcome = Text( json, "outcome" );
		entry.Message = Text( json, "message" );
		return entry;
	}
}

/// <summary>
/// A stand-in for the host while the host side is being built: fills the menu's data with the players actually
/// connected plus a few made up, a fixed set of problems, activity, commands, settings and modules, and answers
/// requests after a moment (an unknown command fails, as the host would refuse it). Every machine that loads it is an
/// admin with every permission. A development fixture: it never ships (it lives outside Assets/) and is published into
/// a test session with Game.Scripting.LoadFiles; the host-backed feed outranks it (<see cref="Priority"/>).
/// </summary>
public sealed class SuperuserMenuFakeData : SuperuserMenuFeed
{
	const float AnswerSeconds = 0.35f;
	const float PlayersSeconds = 1f;
	const long TicksPerMinute = 600000000L;

	List<SuperuserMenuPlayer> _madeUp = new List<SuperuserMenuPlayer>();
	SuperuserMenuFakeLogs _logs = new SuperuserMenuFakeLogs();
	SuperuserMenuFakePlayers _people = new SuperuserMenuFakePlayers();
	SuperuserMenuFakeRanks _ranks = new SuperuserMenuFakeRanks();
	SuperuserMenuFakeModules _modules = new SuperuserMenuFakeModules();
	bool _filled;
	int _connections = -1;
	float _playersAt = -100f;
	string _gravity = "800";

	public override int Priority() => 1;

	public override void Update( object data )
	{
		var menu = data as SuperuserMenuData;
		if ( menu is null ) return;
		if ( !_filled )
		{
			_filled = true;
			Fill( menu );
		}
		if ( RealTime.Now - _playersAt >= PlayersSeconds )
		{
			_playersAt = RealTime.Now;
			var count = Connection.All.Count;
			if ( count != _connections )
			{
				_connections = count;
				FillPlayers( menu );
				menu.Changed();
			}
		}
		Answer( menu );
		if ( _filled ) _logs.AnswerPages( menu );
		AnswerPages( menu );
	}

	// Pages a moment old get their answer from the made-up lists; a list it doesn't know fails, as the host would
	void AnswerPages( SuperuserMenuData menu )
	{
		var pages = menu.Pages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.Sent ) continue;
			// The commands come from the catalog this machine holds, at once (as the host feed does)
			if ( page.Query.List == SuperuserMenuCommandPages.List )
			{
				page.Sent = true;
				SuperuserMenuCommandPages.Fill( menu, page );
				menu.Answered( page );
				continue;
			}
			if ( RealTime.Now - page.AskedAt < AnswerSeconds ) continue;
			page.Sent = true;
			string list = page.Query.List;
			if ( SuperuserMenuFakePlayers.Answers( list ) ) _people.Answer( menu, page );
			else if ( !_ranks.AnswerPage( page ) && !_modules.AnswerPage( menu, page ) )
			{
				page.State = "failed";
				page.Problem = "The stand-in feed has no '" + list + "' list.";
			}

			menu.Answered( page );
		}
	}

	void Fill( SuperuserMenuData menu )
	{
		var now = System.DateTime.UtcNow.Ticks;
		menu.SetAccess( true, true, null );
		var server = menu.Server();
		server.Name = "Superuser test server";
		server.Map = Game.ActiveScene is null ? "" : Game.ActiveScene.Name;
		server.MaxPlayers = 32;
		server.StartedTicks = now - 154 * TicksPerMinute;
		server.Version = "0.1.0";
		MakePlayers( now );
		MakeProblems( menu.Problems() );
		MakeActivity( menu.Activity(), now );
		MakeCommands( menu.Commands() );
		MakeSettings( menu.Settings() );
		MakeModules( menu.Modules() );
		MakeCommandInfo( menu );
		_logs.Fill( menu, now );
		_ranks.Fill( menu );
		_modules.Fill( menu );
		menu.Changed();
	}

	// Requests a moment old get their answer: a known command works, anything else is refused
	void Answer( SuperuserMenuData menu )
	{
		var requests = menu.Requests();
		for ( int i = 0; i < requests.Count; i++ )
		{
			var request = requests[i];
			request.Sent = true;
			if ( request.State != "pending" || RealTime.Now - request.AskedAt < AnswerSeconds ) continue;
			var line = request.Command;
			var space = line.IndexOf( ' ' );
			var name = (space < 0 ? line : line.Substring( 0, space )).ToLowerInvariant();
			var switched = _modules.Answer( menu, line );
			if ( switched != "" )
			{
				var flipped = switched.StartsWith( "ok:" );
				AddActivity( menu.Activity(), System.DateTime.UtcNow.Ticks, "You", (flipped ? "ran /" : "tried /") + line, "/" + line, flipped ? "ok" : "failed", true );
				menu.Answer( request.Request, flipped, switched.Substring( 3 ) );
				continue;
			}
			// Rank definitions and grants are the made-up ranks' own (they answer "ok:" or "no:" and the text)
			var ranked = _ranks.Answer( menu, line );
			if ( ranked != "" )
			{
				var done = ranked.StartsWith( "ok:" );
				AddActivity( menu.Activity(), System.DateTime.UtcNow.Ticks, "You", (done ? "ran /" : "tried /") + line, "/" + line, done ? "ok" : "failed", true );
				menu.Answer( request.Request, done, ranked.Substring( 3 ) );
				continue;
			}
			var command = Find( menu, name );
			if ( command is not null ) name = command.Name;
			var parsed = command is null ? null : Parse( menu, command, line );
			var error = parsed is null ? "Unknown command: " + name : parsed.IsSuccess ? "" : parsed.Error;
			request.Undo = error == "" ? UndoFor( menu, name, parsed.Arguments ) : "";
			var known = error == "" && (name != "set" || Set( menu, line ));
			if ( error == "" && !known ) error = "No setting has that key.";
			// One made-up moderation store carries out the player commands (its answer, or null for others); the logs
			// keep an audit line for each and carry out the audit command
			var said = known ? _people.Apply( menu, line ) : null;
			var answer = known && said is null ? _logs.Apply( menu, line ) : "";
			var refused = said is not null ? _people.Failed : answer != "" && _logs.LastFailed;
			if ( said is not null )
			{
				var target = line.Split( ' ' )[1];
				_logs.Logged( menu, line, target, _people.NameOf( target ), said, refused );
			}
			if ( known && refused )
			{
				known = false;
				error = said ?? answer;
				request.Undo = "";
			}
			if ( known && said is not null && _people.Warned != "" ) request.Undo = "unwarn " + parsed.Arguments.Player( "target" ) + " " + _people.Warned;
			if ( known ) Effect( menu, request, name, parsed.Arguments );
			AddActivity( menu.Activity(), System.DateTime.UtcNow.Ticks, "You", known ? "ran /" + line : "tried /" + line, "/" + line, known ? "ok" : "failed", true );
			menu.Answer( request.Request, known, known ? (said ?? (answer != "" ? answer : "Done: /" + line)) : error );
		}
	}

	// "set <key> <value>": the setting takes the value (any value, as text)
	static bool Set( SuperuserMenuData menu, string line )
	{
		var first = line.IndexOf( ' ' );
		var second = first < 0 ? -1 : line.IndexOf( ' ', first + 1 );
		if ( second < 0 ) return false;
		var key = line.Substring( first + 1, second - first - 1 );
		var settings = menu.Settings();
		for ( int i = 0; i < settings.Count; i++ )
		{
			if ( settings[i].Key != key ) continue;
			settings[i].Value = line.Substring( second + 1 ).Trim();
			return true;
		}
		return false;
	}

	static SuperuserCommandDescriptor Find( SuperuserMenuData menu, string name )
	{
		var commands = menu.Commands();
		for ( int i = 0; i < commands.Count; i++ )
			if ( commands[i].Answers( name ) ) return commands[i];
		return null;
	}

	// The arguments read as the host reads them: bad arguments, unknown and offline players fail the same way
	static SuperuserParseResult Parse( SuperuserMenuData menu, SuperuserCommandDescriptor command, string line )
	{
		var tokens = SuperuserTokenizer.Tokenize( line );
		if ( !tokens.IsSuccess ) return new SuperuserParseResult( null, tokens.Error, new List<SuperuserPlayerCandidate>() );
		var arguments = tokens.Tokens;
		arguments.RemoveAt( 0 );
		var candidates = new List<SuperuserPlayerCandidate>();
		var players = menu.Players();
		for ( int i = 0; i < players.Count; i++ ) candidates.Add( new SuperuserPlayerCandidate( players[i].SteamId, players[i].Name ) );
		return SuperuserArgumentParser.Parse( command, arguments, candidates );
	}

	// What would put it back, as the host will say: the opposite command, or the value it replaced
	string UndoFor( SuperuserMenuData menu, string name, SuperuserArguments values )
	{
		var target = values.Has( "target" ) ? values.Player( "target" ) : "";
		var player = FindPlayer( menu, target );
		switch ( name )
		{
			case "ban": return "unban " + target;
			case "gag": return "ungag " + target;
			case "ungag": return "gag " + target;
			case "rank": return player is null ? "" : "rank " + target + " " + player.Rank;
			case "noclip": return "noclip " + target + (values.Boolean( "on" ) ? " false" : " true");
			case "gravity": return "gravity " + _gravity;
			case "set": return SettingUndo( menu, values.Text( "key" ) );
		}
		return "";
	}

	static string SettingUndo( SuperuserMenuData menu, string key )
	{
		var settings = menu.Settings();
		for ( int i = 0; i < settings.Count; i++ )
			if ( settings[i].Key == key ) return "set " + key + " " + settings[i].Value;
		return "";
	}

	static SuperuserMenuPlayer FindPlayer( SuperuserMenuData menu, string steamId )
	{
		var players = menu.Players();
		for ( int i = 0; i < players.Count; i++ )
			if ( players[i].SteamId == steamId ) return players[i];
		return null;
	}

	// What the command changes here, and the tables listings answer with
	void Effect( SuperuserMenuData menu, SuperuserMenuResult request, string name, SuperuserArguments values )
	{
		var player = values.Has( "target" ) ? FindPlayer( menu, values.Player( "target" ) ) : null;
		if ( name == "gag" && player is not null ) player.Gagged = true;
		if ( name == "ungag" && player is not null ) player.Gagged = false;
		if ( name == "gravity" ) _gravity = values.Number( "value" ).ToString();
		if ( name == "rank" && player is not null )
		{
			player.Rank = values.Text( "rank" );
			player.RankTitle = player.Rank.Substring( 0, 1 ).ToUpperInvariant() + player.Rank.Substring( 1 );
		}
		if ( name == "who" ) ListPlayers( menu, request );
		if ( name == "flags" ) ListFlags( menu, request, values.Has( "target" ) ? values.Player( "target" ) : "" );
	}

	static void ListPlayers( SuperuserMenuData menu, SuperuserMenuResult request )
	{
		request.Columns = new List<string> { "Player", "Rank", "Ping", "Voice" };
		var players = menu.Players();
		for ( int i = 0; i < players.Count; i++ )
		{
			var player = players[i];
			var row = new SuperuserTableRow();
			row.Key = player.SteamId;
			row.Cells = new List<string> { player.Name, player.RankTitle, player.Ping + " ms", player.Gagged ? "Gagged" : "Speaking" };
			row.SteamIds = new List<string> { player.SteamId, "", "", "" };
			row.Tones = new List<string> { "", "", player.Ping > 120 ? "warn" : "", player.Gagged ? "error" : "muted" };
			row.SortKeys = new List<string> { "", "", $"{player.Ping:00000}", "" };
			request.Rows.Add( row );
		}
	}

	static void ListFlags( SuperuserMenuData menu, SuperuserMenuResult request, string steamId )
	{
		request.Columns = new List<string> { "Player", "Check", "Action", "When" };
		AddFlag( request, steamId, "76561198000000104", "Moe", "Aim statistics", "Alert", "warn", "4 min ago" );
		AddFlag( request, steamId, "76561198000000102", "Milhouse", "Spawn flood", "Blocked", "error", "11 min ago" );
		AddFlag( request, steamId, "76561198000000104", "Moe", "Movement", "Dry run", "muted", "38 min ago" );
	}

	static void AddFlag( SuperuserMenuResult request, string only, string steamId, string name, string check, string action, string tone, string when )
	{
		if ( only != "" && only != steamId ) return;
		var row = new SuperuserTableRow();
		row.Key = steamId + check;
		row.Cells = new List<string> { name, check, action, when };
		row.SteamIds = new List<string> { steamId, "", "", "" };
		row.Tones = new List<string> { "", "", tone, "muted" };
		request.Rows.Add( row );
	}

	// The connected players first (the local one an owner when hosting), then the made-up ones
	void FillPlayers( SuperuserMenuData menu )
	{
		var players = menu.Players();
		players.Clear();
		var now = System.DateTime.UtcNow.Ticks;
		foreach ( var connection in Connection.All )
		{
			if ( players.Count >= 64 ) break;
			var player = new SuperuserMenuPlayer();
			player.SteamId = connection.SteamId.ToString();
			player.Name = connection.DisplayName;
			player.IsStaff = connection.IsHost;
			player.Rank = connection.IsHost ? "owner" : "user";
			player.RankTitle = connection.IsHost ? "Owner" : "User";
			player.Ping = (int)connection.Ping;
			player.JoinedTicks = now;
			players.Add( player );
		}
		for ( int i = 0; i < _madeUp.Count; i++ ) players.Add( _madeUp[i] );
		menu.Server().Players = players.Count;
		_people.Fill( menu );
		menu.ListChanged( "players" );
	}

	void MakePlayers( long now )
	{
		AddMadeUp( "76561198000000101", "Lisa", "moderator", "Moderator", true, 41, now - 72 * TicksPerMinute );
		AddMadeUp( "76561198000000102", "Milhouse", "user", "User", false, 88, now - 35 * TicksPerMinute );
		AddMadeUp( "76561198000000103", "Edna", "admin", "Admin", true, 23, now - 128 * TicksPerMinute );
		AddMadeUp( "76561198000000104", "Moe", "user", "User", false, 132, now - 9 * TicksPerMinute );
		AddMadeUp( "76561198000000105", "Apu Nahasapeemapetilon", "user", "User", false, 57, now - 3 * TicksPerMinute );
		_madeUp[3].Gagged = true;
	}

	void AddMadeUp( string steamId, string name, string rank, string rankTitle, bool staff, int ping, long joined )
	{
		var player = new SuperuserMenuPlayer();
		player.SteamId = steamId;
		player.Name = name;
		player.Rank = rank;
		player.RankTitle = rankTitle;
		player.IsStaff = staff;
		player.Ping = ping;
		player.JoinedTicks = joined;
		_madeUp.Add( player );
	}

	static void MakeProblems( List<SuperuserMenuProblem> problems )
	{
		var damaged = new SuperuserMenuProblem();
		damaged.Id = "storage.bans.backup";
		damaged.Severity = "red";
		damaged.Title = "Bans were read from the backup copy";
		damaged.Detail = "The newest copy was damaged. The last ban change before 14:02 may be missing.";
		damaged.Section = "bans";
		problems.Add( damaged );
		var reports = new SuperuserMenuProblem();
		reports.Id = "reports.waiting";
		reports.Severity = "amber";
		reports.Title = "2 reports waiting";
		reports.Detail = "Oldest: Moe reported by Milhouse 6 min ago.";
		reports.Section = "players";
		reports.Key = "76561198000000104";
		problems.Add( reports );
	}

	static void MakeActivity( List<SuperuserMenuActivity> activity, long now )
	{
		AddActivity( activity, now - 2 * TicksPerMinute, "Lisa", "gagged Moe for 30 min: mic spam", "/gag Moe 30m mic spam", "ok", false );
		AddActivity( activity, now - 11 * TicksPerMinute, "Edna", "warned Milhouse: prop spam", "/warn Milhouse prop spam", "ok", false );
		AddActivity( activity, now - 26 * TicksPerMinute, "Server", "Apu joined for the first time", "", "", false );
		AddActivity( activity, now - 41 * TicksPerMinute, "Edna", "couldn't kick Lisa: equal rank", "/kick Lisa", "failed", false );
		AddActivity( activity, now - 63 * TicksPerMinute, "Lisa", "banned 76561198000000777 for 1 day: ban evasion", "/ban 76561198000000777 1d ban evasion", "ok", false );
	}

	static void AddActivity( List<SuperuserMenuActivity> activity, long at, string actor, string text, string command, string outcome, bool newest )
	{
		var entry = new SuperuserMenuActivity();
		entry.AtTicks = at;
		entry.Actor = actor;
		entry.ActorSteamId = actor == "Lisa" ? "76561198000000101" : actor == "Edna" ? "76561198000000103" : "";
		entry.Text = text;
		entry.Command = command;
		entry.Outcome = outcome;
		if ( newest ) activity.Insert( 0, entry );
		else activity.Add( entry );
		if ( activity.Count > 50 ) activity.RemoveAt( activity.Count - 1 );
	}

	static void MakeCommands( List<SuperuserCommandDescriptor> commands )
	{
		var change = SuperuserExecutionPolicy.ChangesState;
		var online = SuperuserTargetPolicy.PunitiveOnlinePlayer;
		var anyone = SuperuserTargetPolicy.PunitiveAnyPlayer;
		commands.Add( new SuperuserCommandDescriptor( "kick", "admin.kick", "Disconnects a player with a reason.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to kick.", online ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "ban", "admin.ban", "Bans a player, online or not, for a time or for good.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ban.", anyone ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long (30m, 2h, 7d, perm)." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "unban", "admin.unban", "Lifts a ban.", change )
			.Argument( SuperuserArgumentDescriptor.Text( "steamid", "The banned SteamID." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "warn", "admin.warn", "Warns a player; warnings add up to the escalation rules.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to warn.", anyone ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why (they see it)." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "gag", "admin.gag", "Stops a player's voice reaching anyone.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to gag.", online ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "ungag", "admin.gag", "Lets a gagged player speak again.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ungag.", SuperuserTargetPolicy.OnlinePlayer ) ) );
		commands.Add( new SuperuserCommandDescriptor( "unwarn", "admin.players.unwarn", "Removes one of a player's warnings; it stays in their history.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose warning.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Text( "warning", "The warning's id, from their history." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "note", "admin.players.note", "Adds a private staff note to a player's history; they aren't told.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose history.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "text", "The note." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "announce", "admin.announce", "Shows a message to everyone, in chat and centre screen.", change )
			.Argument( SuperuserArgumentDescriptor.Remainder( "message", "What to say." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "rank", "admin.ranks.manage", "Gives a player a rank, optionally for a time.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose rank.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Choice( "rank", "The rank.", new List<string> { "user", "moderator", "admin" } ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "For how long (temporary ranks)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "set", "admin.settings.edit", "Changes a setting.", change )
			.Argument( SuperuserArgumentDescriptor.Text( "key", "The setting's key." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "value", "Its new value." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "audit", "admin.security.manage", "Exports the audit log to the server's data folder (owners).", change )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "export.", new List<string> { "export" } ) )
			.Argument( SuperuserArgumentDescriptor.Text( "value", "The range to export (24h, 7d, 30d, all)." ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "who", "admin.players.view", "Lists the players online with their ranks.", SuperuserExecutionPolicy.ReadOnly ) );
		commands.Add( new SuperuserCommandDescriptor( "flags", "canticheat.flags.view", "Lists recent CAnticheat flags, for everyone or one player.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose flags (everyone's when left out).", SuperuserTargetPolicy.AnyPlayer ).Optional() ) );
		commands.Add( new SuperuserCommandDescriptor( "gravity", "gameplay.gravity", "Sets the world's gravity.", change )
			.Argument( SuperuserArgumentDescriptor.Number( "value", "Downward pull in units per second squared." ).Between( -2000, 4000 ) ) );
		commands.Add( new SuperuserCommandDescriptor( "noclip", "gameplay.noclip", "Lets a player fly through walls, or stops it.", change )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who.", SuperuserTargetPolicy.OnlinePlayer ) )
			.Argument( SuperuserArgumentDescriptor.Boolean( "on", "On or off." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "slots", "gameplay.slots", "Sets how many players may join.", change )
			.Argument( SuperuserArgumentDescriptor.Integer( "count", "Most players at once." ).Between( 1, 128 ) ) );
	}

	// Which module each command comes from, and which ones the menu asks about first (they can't be undone)
	static void MakeCommandInfo( SuperuserMenuData menu )
	{
		AddInfo( menu, "kick", "", "always" );
		AddInfo( menu, "ban", "", "perm" );
		AddInfo( menu, "flags", "canticheat", "" );
		AddInfo( menu, "gravity", "gameplay", "" );
		AddInfo( menu, "noclip", "gameplay", "" );
		AddInfo( menu, "slots", "gameplay", "" );
	}

	static void AddInfo( SuperuserMenuData menu, string name, string module, string confirm )
	{
		var info = new SuperuserMenuCommandInfo();
		info.Name = name;
		info.Module = module;
		info.Confirm = confirm;
		menu.SetCommandInfo( info );
	}

	static void MakeSettings( List<SuperuserMenuSetting> settings )
	{
		AddSetting( settings, "moderation.equal_rank", "Staff can act on equal rank", "Moderation", "bool", "false", 0f, 1f );
		AddSetting( settings, "moderation.warn_gag_at", "Warnings before a gag", "Moderation", "number", "3", 1f, 10f );
		AddSetting( settings, "moderation.warn_ban_at", "Warnings before a temporary ban", "Moderation", "number", "5", 1f, 20f );
		AddSetting( settings, "audit.retention_days", "Days of audit log kept", "Audit", "integer", "180", 7f, 3650f );
		AddSetting( settings, "evasion.alert_score", "Ban evasion alert score", "Ban evasion", "number", "40", 0f, 100f );
		AddSetting( settings, "evasion.allow", "Never scored for ban evasion", "Ban evasion", "list", "76561198000000103,76561198000000150", 0f, 0f );
	}

	static void AddSetting( List<SuperuserMenuSetting> settings, string key, string title, string group, string kind, string value, float min, float max )
	{
		var setting = new SuperuserMenuSetting();
		setting.Key = key;
		setting.Title = title;
		setting.Group = group;
		setting.Kind = kind;
		setting.Value = value;
		setting.Default = value;
		setting.Min = min;
		setting.Max = max;
		settings.Add( setting );
	}

	static void MakeModules( List<SuperuserMenuModule> modules )
	{
		AddModule( modules, "canticheat", "CAnticheat", true );
		AddModule( modules, "gameplay", "Gameplay settings", true );
		AddModule( modules, "playercommands", "Player commands", true );
		AddModule( modules, "propprotection", "Prop protection", false );
		AddModule( modules, "prefixes", "Prefixes", true );
		AddModule( modules, "maps", "Maps", true );
	}

	static void AddModule( List<SuperuserMenuModule> modules, string id, string title, bool running )
	{
		var module = new SuperuserMenuModule();
		module.Id = id;
		module.Title = title;
		module.Version = "1.0";
		module.Author = "chomnr";
		module.Running = running;
		modules.Add( module );
	}
}

/// <summary>
/// The fake feed's logs (<see cref="SuperuserMenuFakeData"/>): made-up audit and event lines, their pages answered
/// after a moment by filtering them as the host would, the retention setting and the export command, and an audit line for
/// every command the fake moderation store (<see cref="SuperuserMenuFakePlayers"/>) carries out, so the Logs section
/// can be tried without the host.
/// </summary>
public sealed class SuperuserMenuFakeLogs
{
	const long TicksPerMinute = 600000000L;
	const float AnswerSeconds = 0.3f;
	const int MostEntries = 2000;
	const int MadeUpLines = 60;

	List<SuperuserMenuLogEntry> _audit = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _connections = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _kills = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _spawns = new List<SuperuserMenuLogEntry>();
	List<SuperuserMenuLogEntry> _tools = new List<SuperuserMenuLogEntry>();
	List<string> _reasons = new List<string> { "ban evasion", "cheating: aimbot", "prop spam", "mic spam", "racism in voice", "griefing builds", "exploiting the physgun", "harassing players" };
	int _nextId = 1;
	int _seed = 12345;

	/// <summary>Whether the last <see cref="Apply"/> refused its command.</summary>
	public bool LastFailed { get; private set; }

	/// <summary>Fills the menu's log kinds and audit store; called once.</summary>
	public void Fill( SuperuserMenuData menu, long now )
	{
		var kinds = menu.LogKinds();
		kinds.Add( "audit" );
		kinds.Add( "connections" );
		kinds.Add( "kills" );
		kinds.Add( "spawns" );
		kinds.Add( "tools" );
		menu.SetOwner( menu.IsAdmin() );
		MakeAudit( now );
		MakeEvents( now );
		var store = menu.AuditStore();
		store.RetentionDays = 180;
		store.OldestTicks = _audit.Count > 0 ? _audit[_audit.Count - 1].AtTicks : 0;
		store.Bytes = _audit.Count * 214L;
	}

	void MakeAudit( long now )
	{
		var commands = new List<string> { "ban", "gag", "kick", "warn", "unban", "note", "rank", "set" };
		var outcomes = new List<string> { "success", "success", "success", "success", "denied", "nochange", "failed", "", "notfound", "storage" };
		for ( int i = 0; i < MadeUpLines; i++ )
		{
			var target = i % SuperuserMenuFakePlayers.MadeUpCount();
			var lisa = Next( 2 ) == 0;
			var command = commands[Next( commands.Count )];
			var outcome = outcomes[Next( outcomes.Count )];
			var entry = Line( now - (long)(i * 53 + 1) * TicksPerMinute, lisa ? "76561198000000101" : "76561198000000103", lisa ? "Lisa" : "Edna",
				SuperuserMenuFakePlayers.MadeUpId( target ), SuperuserMenuFakePlayers.MadeUpName( target ), command, _reasons[Next( _reasons.Count )], outcome );
			entry.Message = outcome == "success" ? "Done." : outcome == "" ? "" : Refusal( outcome );
			_audit.Add( entry );
		}
	}

	static string Refusal( string outcome )
	{
		switch ( outcome )
		{
			case "denied": return "You can't act on someone of equal or higher rank.";
			case "nochange": return "Nothing to change.";
			case "notfound": return "No player by that name.";
			case "storage": return "The change couldn't be saved; nothing was changed.";
		}
		return "It failed on the server.";
	}

	void MakeEvents( long now )
	{
		var weapons = new List<string> { "the pistol", "the crowbar", "the shotgun", "a prop", "the SMG" };
		var models = new List<string> { "models/props_c17/oildrum001.vmdl", "models/sbox_props/wooden_crate/wooden_crate.vmdl", "models/citizen_props/chair01.vmdl" };
		var tools = new List<string> { "Weld", "Rope", "Balloon", "Thruster", "Remover" };
		for ( int i = 0; i < MadeUpLines; i++ )
		{
			var at = now - (long)(i * 7 + 1) * TicksPerMinute;
			var a = i % SuperuserMenuFakePlayers.MadeUpCount();
			var b = (i * 7 + 3) % SuperuserMenuFakePlayers.MadeUpCount();
			var aId = SuperuserMenuFakePlayers.MadeUpId( a );
			var bId = SuperuserMenuFakePlayers.MadeUpId( b );
			_connections.Add( Line( at, aId, SuperuserMenuFakePlayers.MadeUpName( a ), "", "", "", i % 3 == 0 ? "left" : "joined", "" ) );
			_kills.Add( Line( at, aId, SuperuserMenuFakePlayers.MadeUpName( a ), bId, SuperuserMenuFakePlayers.MadeUpName( b ), "", "killed with " + weapons[Next( weapons.Count )], "" ) );
			var model = models[Next( models.Count )];
			_spawns.Add( Line( at, aId, SuperuserMenuFakePlayers.MadeUpName( a ), "", model, "", "spawned a prop", "" ) );
			_tools.Add( Line( at, aId, SuperuserMenuFakePlayers.MadeUpName( a ), "", "prop", "", "used " + tools[Next( tools.Count )], "" ) );
		}
	}

	SuperuserMenuLogEntry Line( long at, string actorId, string actor, string targetId, string target, string command, string text, string outcome )
	{
		var entry = new SuperuserMenuLogEntry();
		entry.Id = "e" + (_nextId++);
		entry.AtTicks = at;
		entry.ActorSteamId = actorId;
		entry.ActorName = actor;
		entry.TargetSteamId = targetId;
		entry.TargetName = target;
		entry.Command = command;
		entry.Text = text;
		entry.Outcome = outcome;
		return entry;
	}

	// A small fixed sequence, so the made-up data is the same every run
	int Next( int below )
	{
		_seed = (int)(((long)_seed * 1103515245L + 12345L) & 0x7fffffffL);
		return below <= 1 ? 0 : (_seed >> 8) % below;
	}

	/// <summary>Answers the log pages asked for a moment ago; true when any was answered.</summary>
	public bool AnswerPages( SuperuserMenuData menu )
	{
		var answered = false;
		var pages = menu.LogPages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.State != "pending" || RealTime.Now - page.AskedAt < AnswerSeconds ) continue;
			FillPage( page );
			menu.LogAnswered( page );
			answered = true;
		}
		return answered;
	}

	void FillPage( SuperuserMenuLogPage page )
	{
		var query = page.Query;
		var source = Source( query.Kind );
		page.Entries.Clear();
		if ( source is null )
		{
			page.State = "failed";
			page.Problem = "The server keeps no " + query.Kind + " log.";
			return;
		}
		var first = query.Page * SuperuserMenuLogPage.PageSize;
		var matched = 0;
		for ( int i = 0; i < source.Count; i++ )
		{
			if ( !Matches( source[i], query ) ) continue;
			if ( matched >= first && page.Entries.Count < SuperuserMenuLogPage.PageSize ) page.Entries.Add( source[i] );
			matched++;
		}
		page.Pages = Math.Max( 1, (matched + SuperuserMenuLogPage.PageSize - 1) / SuperuserMenuLogPage.PageSize );
		page.State = "ok";
	}

	List<SuperuserMenuLogEntry> Source( string kind )
	{
		switch ( kind )
		{
			case "audit": return _audit;
			case "connections": return _connections;
			case "kills": return _kills;
			case "spawns": return _spawns;
			case "tools": return _tools;
		}
		return null;
	}

	static bool Matches( SuperuserMenuLogEntry entry, SuperuserMenuLogQuery query )
	{
		if ( query.Command != "" && entry.Command != query.Command ) return false;
		if ( query.Outcome != "" && SuperuserMenuLogQuery.OutcomeGroup( entry.Outcome ) != query.Outcome ) return false;
		return Names( entry.ActorSteamId, entry.ActorName, query.Actor ) && Names( entry.TargetSteamId, entry.TargetName, query.Target );
	}

	static bool Names( string steamId, string name, string wanted )
		=> wanted == "" || steamId == wanted || name.IndexOf( wanted, System.StringComparison.OrdinalIgnoreCase ) >= 0;

	/// <summary>
	/// The audit export and the retention setting (set audit.retention_days) applied to the made-up store; "" for any
	/// other command. <see cref="LastFailed"/> says whether it was refused.
	/// </summary>
	public string Apply( SuperuserMenuData menu, string line )
	{
		LastFailed = false;
		var words = line.Split( ' ' );
		var name = words[0].ToLowerInvariant();
		var first = words.Length > 1 ? words[1] : "";
		var retention = name == "set" && first == SuperuserLogsStore.RetentionKey;
		if ( name != "audit" && !retention ) return "";
		var rest = words.Length > 2 ? line.Substring( line.IndexOf( ' ', name.Length + 1 ) + 1 ).Trim() : "";
		var answer = Audit( menu, retention ? "retention" : first, rest );
		Logged( menu, line, "", "", answer, LastFailed );
		return answer;
	}

	/// <summary>An audit line for a command run by this admin ("ban 7656… 7d reason") with its answer, newest first.</summary>
	public void Logged( SuperuserMenuData menu, string line, string targetId, string targetName, string answer, bool failed )
	{
		var space = line.IndexOf( ' ' );
		var name = (space < 0 ? line : line.Substring( 0, space )).ToLowerInvariant();
		var after = space < 0 ? "" : line.Substring( space + 1 ).Trim();
		var rest = targetId != "" && after.StartsWith( targetId ) ? after.Substring( targetId.Length ).Trim() : after;
		var entry = Line( System.DateTime.UtcNow.Ticks, Connection.Local is null ? "" : Connection.Local.SteamId.ToString(), "You",
			targetId, targetName != "" ? targetName : targetId, name, rest, failed ? "failed" : "success" );
		entry.Message = answer;
		_audit.Insert( 0, entry );
		if ( _audit.Count > MostEntries ) _audit.RemoveAt( _audit.Count - 1 );
		menu.ForgetLogs();
	}

	string Audit( SuperuserMenuData menu, string action, string value )
	{
		var store = menu.AuditStore();
		if ( action == "retention" )
		{
			var days = 0;
			for ( int i = 0; i < value.Length && i < 5; i++ )
				days = value[i] >= '0' && value[i] <= '9' ? days * 10 + (value[i] - '0') : -100000;
			if ( value == "" || value.Length > 4 || days < store.MinimumDays || days > store.MaximumDays )
			{
				LastFailed = true;
				return "Keep the audit log " + store.MinimumDays + " to " + store.MaximumDays + " days.";
			}
			store.RetentionDays = days;
			return "The audit log keeps " + days + " days.";
		}
		if ( action == "export" )
		{
			var today = System.DateTime.UtcNow;
			store.LastExport = $"superuser/exports/audit-{today.Year}-{today.Month:00}-{today.Day:00}.json";
			return "Exported the audit log (" + (value == "" ? "all" : value) + ") to " + store.LastExport + ".";
		}
		LastFailed = true;
		return "Use /audit export <24h|7d|30d|all>.";
	}
}

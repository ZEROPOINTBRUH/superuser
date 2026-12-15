/// <summary>
/// The fake feed's one moderation store (<see cref="SuperuserMenuFakeData"/>): every player it knows beyond who is
/// connected, with a moderation history per player, players who left lately, a banned family-share lender, an alt with
/// a ban-evasion score and its evidence, anticheat flags, and an owner nobody may act on. It decorates the online rows,
/// answers the players' pages (players, recent, profile, history, notes, linked, evidence, addresses, CAnticheat's
/// canticheat.flags) and the Bans section's restrictions (the bans and gags in force, from the same records): 20 a page,
/// filtered by the search. It carries out kick, ban, unban, gag, ungag, warn, unwarn and note on those records the way
/// the host would (a ban or a kick of someone online makes them leave), then asks its held pages again.
/// </summary>
public sealed class SuperuserMenuFakePlayers
{
	const long TicksPerMinute = 600000000L;
	const long TicksPerSecond = 10000000L;
	const int MostRecords = 200;
	const int MadeUpBans = 18;
	const int PageSize = 20;
	const string IpPermission = "admin.players.ip";

	// Every player it knows by Steam ID (a profile head as the model), their records (oldest first), their links,
	// evidence, flags and addresses, and who left (newest first)
	Dictionary<string, SuperuserMenuProfile> _people = new Dictionary<string, SuperuserMenuProfile>();
	Dictionary<string, List<SuperuserMenuRecord>> _records = new Dictionary<string, List<SuperuserMenuRecord>>();
	Dictionary<string, List<SuperuserMenuLinked>> _linked = new Dictionary<string, List<SuperuserMenuLinked>>();
	Dictionary<string, List<SuperuserMenuEvidence>> _evidence = new Dictionary<string, List<SuperuserMenuEvidence>>();
	// CAnticheat's own list ("canticheat.flags", keyed "player:<steamid>"): items are JsonObjects as the module sends them
	Dictionary<string, List<JsonObject>> _flags = new Dictionary<string, List<JsonObject>>();
	Dictionary<string, List<string>> _addresses = new Dictionary<string, List<string>>();
	List<SuperuserMenuPlayer> _online = new List<SuperuserMenuPlayer>();
	List<string> _left = new List<string>();
	int _nextRecord = 1;
	int _seed = 12345;
	bool _made;

	// Made-up players with a ban or gag (Steam IDs 76561198000001000 + i), shared with the logs (consts: a static array
	// in a script class throws in its type initializer on hotload)
	const string MadeUpNames = "Otto,Cletus,Gil,Hans,Disco Stu,Sideshow Mel,Duffman,Lenny,Carl,Wiggum,Lou,Troy,Lionel,Patty,Selma,Dolph,Kirk,Luann";
	const int MadeUpPlayers = 18;
	const string Reasons = "ban evasion,cheating: aimbot,prop spam,mic spam,racism in voice,griefing builds,exploiting the physgun,harassing players";
	const int ReasonCount = 8;

	/// <summary>The name of made-up player <paramref name="i"/> (any number; they repeat).</summary>
	public static string MadeUpName( int i ) => MadeUpNames.Split( ',' )[i % MadeUpPlayers];

	/// <summary>The Steam ID of made-up player <paramref name="i"/> (any number; they repeat).</summary>
	public static string MadeUpId( int i ) => (76561198000001000L + i % MadeUpPlayers).ToString();

	/// <summary>How many made-up players there are.</summary>
	public static int MadeUpCount() => MadeUpPlayers;

	/// <summary>Whether the last <see cref="Apply"/> was refused.</summary>
	public bool Failed { get; private set; }

	/// <summary>The id of the warning the last <see cref="Apply"/> made ("" for anything else): its Undo removes it.</summary>
	public string Warned { get; private set; } = "";

	/// <summary>After the feed listed who is connected: who left goes, the made-up online ones join, and every row is decorated.</summary>
	public void Fill( SuperuserMenuData menu )
	{
		if ( !_made ) Make( System.DateTime.UtcNow.Ticks );
		var players = menu.Players();
		for ( int i = players.Count - 1; i >= 0; i-- )
			if ( _left.Contains( players[i].SteamId ) ) players.RemoveAt( i );
		for ( int i = 0; i < _online.Count; i++ )
			if ( !_left.Contains( _online[i].SteamId ) && !Listed( players, _online[i].SteamId ) ) players.Add( _online[i] );
		var self = Self();
		for ( int i = 0; i < players.Count; i++ ) Decorate( menu, players[i], true, self );
		menu.Server().Players = players.Count;
	}

	static string Self() => Connection.Local is null ? "" : Connection.Local.SteamId.ToString();

	static bool Listed( List<SuperuserMenuPlayer> players, string steamId )
	{
		for ( int i = 0; i < players.Count; i++ )
			if ( players[i].SteamId == steamId ) return true;
		return false;
	}

	// A row as the host would send it to this admin: prefix, warnings, gag and ban, flags, and what they may do to the player
	void Decorate( SuperuserMenuData menu, SuperuserMenuPlayer row, bool online, string self )
	{
		var person = Person( row.SteamId, row.Name );
		row.RankEndsTicks = person.RankEndsTicks;
		if ( online && person.Rank == "" )
		{
			person.Rank = row.Rank;
			person.RankTitle = row.RankTitle;
		}
		if ( online )
		{
			person.Online = true;
			person.Ping = row.Ping;
		}
		var now = System.DateTime.UtcNow.Ticks;
		row.Online = online;
		row.Prefix = Prefix( person.Rank );
		row.Warnings = menu.Has( SuperuserPermissions.History ) ? Count( row.SteamId, "warn", false ) : -1;
		var gag = online ? Active( row.SteamId, "gag", now ) : null;
		var ban = Active( row.SteamId, "ban", now );
		row.Gagged = gag is not null;
		row.GagEndsTicks = gag is null ? 0 : gag.ExpiresTicks;
		row.GagBy = gag is null ? "" : gag.ActorName;
		row.GagReason = gag is null ? "" : gag.Reason;
		row.Banned = ban is not null;
		row.BanEndsTicks = ban is null ? 0 : ban.ExpiresTicks;
		row.BanBy = ban is null ? "" : ban.ActorName;
		row.BanReason = ban is null ? "" : ban.Reason;
		row.Flag = Flagged( person );
		row.Refused = Refusal( person, self );
		Allowed( row.Actions, online, row.Gagged, row.Banned, row.Refused );
	}

	string Flagged( SuperuserMenuProfile person )
	{
		var flags = _flags.ContainsKey( person.SteamId ) ? _flags[person.SteamId].Count : 0;
		var score = person.EvasionScore >= 40 ? "Ban-evasion score " + person.EvasionScore : "";
		var flagged = flags > 0 ? flags + (flags == 1 ? " anticheat flag" : " anticheat flags") : "";
		return score != "" && flagged != "" ? score + ", " + flagged : score + flagged;
	}

	static string Prefix( string rank )
	{
		if ( rank == "owner" ) return "[OWNER]";
		if ( rank == "admin" ) return "[ADMIN]";
		if ( rank == "moderator" ) return "[MOD]";
		return "";
	}

	// The local admin is an owner: nobody acts on themselves, and owners never act on each other
	static string Refusal( SuperuserMenuProfile person, string self )
	{
		if ( person.SteamId == self ) return "That's you.";
		if ( person.Rank == "owner" ) return "Owners can't act on each other.";
		return "";
	}

	static void Allowed( List<string> actions, bool online, bool gagged, bool banned, string refused )
	{
		actions.Clear();
		if ( refused != "" ) return;
		if ( online ) actions.Add( "kick" );
		if ( online ) actions.Add( gagged ? "ungag" : "gag" );
		actions.Add( "warn" );
		actions.Add( banned ? "unban" : "ban" );
		if ( online ) actions.Add( "screenshot" );
		actions.Add( "screenshots" );
		actions.Add( "note" );
	}

	SuperuserMenuProfile Person( string steamId, string name )
	{
		if ( _people.ContainsKey( steamId ) ) return _people[steamId];
		var person = new SuperuserMenuProfile();
		person.SteamId = steamId;
		person.Name = name ?? "";
		person.Known = person.Name != "";
		var now = System.DateTime.UtcNow.Ticks;
		person.FirstSeenTicks = person.Known ? now : 0;
		person.LastSeenTicks = person.FirstSeenTicks;
		person.Sessions = person.Known ? 1 : 0;
		_people[steamId] = person;
		_records[steamId] = new List<SuperuserMenuRecord>();
		return person;
	}

	/// <summary>Whether <paramref name="list"/> is one of the players' lists it answers.</summary>
	public static bool Answers( string list )
	{
		return list == "players" || list == "recent" || list == "profile" || list == "history" || list == "notes"
			|| list == "linked" || list == "evidence" || list == "canticheat.flags" || list == "addresses" || list == "restrictions";
	}

	/// <summary>The name it knows for a Steam ID ("" for nobody it knows).</summary>
	public string NameOf( string steamId )
	{
		if ( !_made ) Make( System.DateTime.UtcNow.Ticks );
		return _people.ContainsKey( steamId ) ? _people[steamId].Name : "";
	}

	/// <summary>Answers one page of a players' list as the host would for this admin.</summary>
	public void Answer( SuperuserMenuData menu, SuperuserMenuPage page )
	{
		if ( !_made ) Make( System.DateTime.UtcNow.Ticks );
		var query = page.Query;
		var items = new List<object>();
		var problem = Collect( menu, query, items );
		page.Items.Clear();
		page.State = problem == "" ? "ok" : "failed";
		page.Problem = problem;
		page.Count = problem == "" ? items.Count : 0;
		page.Pages = Math.Max( 1, (page.Count + PageSize - 1) / PageSize );
		if ( problem != "" ) return;
		var first = Math.Min( query.Page, page.Pages - 1 ) * PageSize;
		for ( int i = first; i < items.Count && i < first + PageSize; i++ ) page.Items.Add( items[i] );
	}

	// Every item of the list that matches (the page is cut after); "" or why it is refused
	string Collect( SuperuserMenuData menu, SuperuserMenuQuery query, List<object> items )
	{
		var list = query.List;
		if ( list == "players" || list == "recent" ) return Players( menu, list == "recent", query.Search, items );
		if ( list == "restrictions" ) return Restrictions( query, items );
		var key = list == "canticheat.flags" && query.Key.StartsWith( "player:" ) ? query.Key.Substring( 7 ) : query.Key;
		if ( !SuperuserSteamIdText.IsId( key ) ) return "That isn't a Steam ID.";
		var person = Person( key, null );
		if ( list == "profile" )
		{
			items.Add( Head( menu, person ) );
			return "";
		}
		if ( list == "history" || list == "notes" )
		{
			if ( !menu.Has( SuperuserPermissions.History ) ) return "You need admin.players.history to read their history.";
			Records( person.SteamId, list == "notes", items );
			return "";
		}
		if ( list == "addresses" && !menu.Has( IpPermission ) ) return "You need admin.players.ip to see addresses.";
		var id = person.SteamId;
		if ( list == "linked" && _linked.ContainsKey( id ) )
			for ( int i = 0; i < _linked[id].Count; i++ ) items.Add( _linked[id][i] );
		if ( list == "evidence" && _evidence.ContainsKey( id ) )
			for ( int i = 0; i < _evidence[id].Count; i++ ) items.Add( _evidence[id][i] );
		if ( list == "canticheat.flags" && _flags.ContainsKey( id ) )
			for ( int i = 0; i < _flags[id].Count; i++ ) items.Add( _flags[id][i] );
		if ( list == "addresses" && _addresses.ContainsKey( id ) )
			for ( int i = 0; i < _addresses[id].Count; i++ ) items.Add( _addresses[id][i] );
		return "";
	}

	// The bans and gags in force, newest first, by kind (Key) and text (Search): the Bans section's list
	string Restrictions( SuperuserMenuQuery query, List<object> items )
	{
		var now = System.DateTime.UtcNow.Ticks;
		var found = new List<SuperuserMenuRestriction>();
		// By key: Breen can't read a KeyValuePair
		foreach ( var steamId in _records.Keys.ToList() )
		{
			var records = _records[steamId];
			for ( int i = 0; i < records.Count; i++ )
			{
				var record = records[i];
				if ( record.Kind != "ban" && record.Kind != "gag" ) continue;
				Refresh( record, now );
				if ( record.State != "active" || (query.Key != "" && record.Kind != query.Key) ) continue;
				var restriction = Restriction( _people[steamId], record );
				if ( Shows( restriction, query.Search ) ) found.Add( restriction );
			}
		}
		// Newest first (a short insertion sort: a list of script objects can't take a lambda sort)
		for ( int i = 1; i < found.Count; i++ )
		{
			var item = found[i];
			var at = i;
			while ( at > 0 && found[at - 1].CreatedTicks < item.CreatedTicks )
			{
				found[at] = found[at - 1];
				at--;
			}
			found[at] = item;
		}
		for ( int i = 0; i < found.Count; i++ ) items.Add( found[i] );
		return "";
	}

	static SuperuserMenuRestriction Restriction( SuperuserMenuProfile person, SuperuserMenuRecord record )
	{
		var restriction = new SuperuserMenuRestriction();
		restriction.Id = record.Id;
		restriction.Kind = record.Kind;
		restriction.SteamId = person.SteamId;
		restriction.Name = person.Name;
		restriction.Reason = record.Reason == "" ? "No reason given" : record.Reason;
		restriction.ActorSteamId = record.ActorSteamId;
		restriction.ActorName = record.ActorName;
		restriction.CreatedTicks = record.CreatedTicks;
		restriction.ExpiresTicks = record.ExpiresTicks;
		return restriction;
	}

	static bool Shows( SuperuserMenuRestriction restriction, string search )
	{
		if ( string.IsNullOrEmpty( search ) ) return true;
		var ignore = System.StringComparison.OrdinalIgnoreCase;
		return restriction.Name.IndexOf( search, ignore ) >= 0 || restriction.SteamId.IndexOf( search, ignore ) >= 0
			|| restriction.Reason.IndexOf( search, ignore ) >= 0 || restriction.ActorName.IndexOf( search, ignore ) >= 0;
	}

	// Online in join order, or who left newest first; matched by name or Steam ID
	string Players( SuperuserMenuData menu, bool recent, string search, List<object> items )
	{
		var match = (search ?? "").ToLowerInvariant();
		if ( !recent )
		{
			var players = menu.Players();
			for ( int i = 0; i < players.Count; i++ )
				if ( Matches( players[i].Name, players[i].SteamId, match ) ) items.Add( players[i] );
			return "";
		}
		var self = Self();
		for ( int i = 0; i < _left.Count; i++ )
		{
			var person = _people[_left[i]];
			if ( !Matches( person.Name, person.SteamId, match ) ) continue;
			var row = new SuperuserMenuPlayer();
			row.SteamId = person.SteamId;
			row.Name = person.Name;
			row.Rank = person.Rank;
			row.RankTitle = person.RankTitle;
			row.LeftTicks = person.LastSeenTicks;
			Decorate( menu, row, false, self );
			items.Add( row );
		}
		return "";
	}

	static bool Matches( string name, string steamId, string match )
	{
		return match == "" || (name ?? "").ToLowerInvariant().Contains( match ) || steamId.Contains( match );
	}

	// The head as the host would send it to this admin: identity, state, restrictions in force, counts and actions
	SuperuserMenuProfile Head( SuperuserMenuData menu, SuperuserMenuProfile person )
	{
		var now = System.DateTime.UtcNow.Ticks;
		var head = new SuperuserMenuProfile();
		head.SteamId = person.SteamId;
		head.Known = person.Known;
		head.Name = person.Name;
		head.Names.AddRange( person.Names );
		head.Rank = person.Rank == "" ? "user" : person.Rank;
		head.RankTitle = person.RankTitle == "" ? "User" : person.RankTitle;
		head.RankEndsTicks = person.RankEndsTicks;
		head.Prefix = Prefix( head.Rank );
		head.Online = person.Online && !_left.Contains( person.SteamId );
		head.Ping = person.Ping;
		head.FamilyOwner = person.FamilyOwner;
		head.FamilyOwnerName = person.FamilyOwnerName;
		head.FirstSeenTicks = person.FirstSeenTicks;
		head.LastSeenTicks = head.Online ? now : person.LastSeenTicks;
		head.Sessions = person.Sessions;
		head.PlaytimeMinutes = person.PlaytimeMinutes;
		var ban = Active( person.SteamId, "ban", now );
		var gag = Active( person.SteamId, "gag", now );
		if ( ban is not null ) head.Restrictions.Add( ban );
		if ( gag is not null ) head.Restrictions.Add( gag );
		Counts( menu, person, head );
		head.Refused = Refusal( person, Self() );
		Allowed( head.Actions, head.Online, gag is not null, ban is not null, head.Refused );
		return head;
	}

	void Counts( SuperuserMenuData menu, SuperuserMenuProfile person, SuperuserMenuProfile head )
	{
		var history = menu.Has( SuperuserPermissions.History );
		head.HistoryCount = history ? Count( person.SteamId, "note", true ) : -1;
		head.NotesCount = history ? Count( person.SteamId, "note", false ) : -1;
		head.WarningPoints = history ? Points( person.SteamId ) : -1;
		head.LinkedCount = _linked.ContainsKey( person.SteamId ) ? _linked[person.SteamId].Count : 0;
		head.AddressCount = !menu.Has( IpPermission ) ? -1 : _addresses.ContainsKey( person.SteamId ) ? _addresses[person.SteamId].Count : 0;
		head.EvasionScore = person.EvasionScore;
	}

	// History (everything but notes) or the notes, newest first
	void Records( string steamId, bool notes, List<object> items )
	{
		var records = _records[steamId];
		var now = System.DateTime.UtcNow.Ticks;
		for ( int i = records.Count - 1; i >= 0; i-- )
		{
			Refresh( records[i], now );
			if ( (records[i].Kind == "note") == notes ) items.Add( records[i] );
		}
	}

	static void Refresh( SuperuserMenuRecord record, long now )
	{
		if ( record.Kind != "ban" && record.Kind != "gag" || record.State == "lifted" ) return;
		record.State = record.ExpiresTicks == 0 || record.ExpiresTicks > now ? "active" : "expired";
	}

	SuperuserMenuRecord Active( string steamId, string kind, long now )
	{
		if ( !_records.ContainsKey( steamId ) ) return null;
		var records = _records[steamId];
		for ( int i = records.Count - 1; i >= 0; i-- )
		{
			Refresh( records[i], now );
			if ( records[i].Kind == kind && records[i].State == "active" ) return records[i];
		}
		return null;
	}

	// How many records of kind (or, with other, of every kind but it)
	int Count( string steamId, string kind, bool other )
	{
		if ( !_records.ContainsKey( steamId ) ) return 0;
		var records = _records[steamId];
		var count = 0;
		for ( int i = 0; i < records.Count; i++ )
			if ( (records[i].Kind == kind) != other && records[i].State != "lifted" ) count++;
		return count;
	}

	int Points( string steamId )
	{
		var records = _records[steamId];
		var points = 0;
		for ( int i = 0; i < records.Count; i++ )
			if ( records[i].Kind == "warn" ) points += records[i].Points;
		return points;
	}

	/// <summary>
	/// Carries out a player command ("ban 7656… 7d reason") on the records: the answer's text, or null for a command
	/// that isn't about a player. <see cref="Failed"/> says whether it was refused. After a change the players' lists
	/// are marked changed, as the host's push would.
	/// </summary>
	public string Apply( SuperuserMenuData menu, string line )
	{
		Failed = false;
		Warned = "";
		var parts = line.Split( ' ' );
		if ( parts.Length < 2 || !SuperuserSteamIdText.IsId( parts[1] ) ) return null;
		if ( !_made ) Make( System.DateTime.UtcNow.Ticks );
		var verb = parts[0].ToLowerInvariant();
		var takesLength = verb == "ban" || verb == "gag";
		var length = takesLength && parts.Length > 2 ? SuperuserDuration.Parse( parts[2] ) : null;
		var reason = Rest( parts, takesLength ? 3 : 2 );
		var person = Person( parts[1], null );
		var name = person.Name != "" ? person.Name : person.SteamId;
		var text = Act( verb, person, name, length, reason );
		if ( text is null || Failed ) return text;
		Fill( menu );
		var lists = new string[] { "players", "recent", "profile", "history", "notes", "restrictions" };
		for ( int i = 0; i < lists.Length; i++ ) menu.ListChanged( lists[i] );
		return text;
	}

	static string Rest( string[] parts, int from )
	{
		var text = "";
		for ( int i = from; i < parts.Length; i++ ) text += (text == "" ? "" : " ") + parts[i];
		return text.Trim();
	}

	string Act( string verb, SuperuserMenuProfile person, string name, SuperuserDuration length, string reason )
	{
		var refused = Refusal( person, Self() );
		var now = System.DateTime.UtcNow.Ticks;
		var online = person.Online && !_left.Contains( person.SteamId );
		if ( refused != "" && verb != "note" ) return Refuse( "Not allowed: " + refused );
		if ( verb == "kick" )
		{
			if ( !online ) return Refuse( name + " isn't online." );
			Record( person.SteamId, "kick", reason, 0, now );
			Leave( person, now );
			return "Kicked " + name + ".";
		}
		if ( verb == "ban" )
		{
			if ( Active( person.SteamId, "ban", now ) is not null ) return Refuse( name + " is already banned." );
			if ( length is null ) return Refuse( "Give a length: 30m, 2h, 1d, 7d or perm." );
			Record( person.SteamId, "ban", reason, length.IsPermanent ? 0 : now + length.Seconds * TicksPerSecond, now );
			if ( online ) Leave( person, now );
			return "Banned " + name + (length.IsPermanent ? " permanently." : " for " + Words( length ) + ".");
		}
		if ( verb == "gag" )
		{
			// Anyone, online or not, as the host's gag takes any player
			if ( Active( person.SteamId, "gag", now ) is not null ) return Refuse( name + " is already gagged." );
			Record( person.SteamId, "gag", reason, length is null || length.IsPermanent ? 0 : now + length.Seconds * TicksPerSecond, now );
			return "Gagged " + name + (length is null || length.IsPermanent ? " until lifted." : " for " + Words( length ) + ".");
		}
		return Other( verb, person, name, reason, now );
	}

	// A length in words: "30 min", "2 hours", "7 days"
	static string Words( SuperuserDuration length )
	{
		var minutes = length.Seconds / 60;
		if ( minutes < 60 ) return minutes + " min";
		if ( minutes < 1440 ) return minutes / 60 + (minutes / 60 == 1 ? " hour" : " hours");
		return minutes / 1440 + (minutes / 1440 == 1 ? " day" : " days");
	}

	string Other( string verb, SuperuserMenuProfile person, string name, string reason, long now )
	{
		if ( verb == "unban" || verb == "ungag" )
		{
			var ban = verb == "unban";
			var active = Active( person.SteamId, ban ? "ban" : "gag", now );
			if ( active is null ) return Refuse( name + (ban ? " isn't banned." : " isn't gagged.") );
			active.State = "lifted";
			return (ban ? "Unbanned " : "Ungagged ") + name + ".";
		}
		if ( verb == "warn" )
		{
			if ( reason == "" ) return Refuse( "A warning needs a reason." );
			var warning = Record( person.SteamId, "warn", reason, 0, now );
			warning.Points = 1;
			Warned = warning.Id;
			return "Warned " + name + ".";
		}
		if ( verb == "unwarn" ) return Unwarn( person, name, reason );
		if ( verb == "note" )
		{
			if ( reason == "" ) return Refuse( "A note needs some text." );
			Record( person.SteamId, "note", reason, 0, now );
			return "Note added to " + name + ".";
		}
		return null;
	}

	// "unwarn <steamid> <warning id> [reason]": the warning stops counting, its record stays
	string Unwarn( SuperuserMenuProfile person, string name, string rest )
	{
		var space = rest.IndexOf( ' ' );
		var id = space < 0 ? rest : rest.Substring( 0, space );
		var records = _records.ContainsKey( person.SteamId ) ? _records[person.SteamId] : new List<SuperuserMenuRecord>();
		for ( int i = 0; i < records.Count; i++ )
		{
			if ( records[i].Id != id || records[i].Kind != "warn" ) continue;
			if ( records[i].State == "lifted" ) return Refuse( "That warning was already removed." );
			records[i].State = "lifted";
			return "Removed a warning from " + name + ".";
		}
		return Refuse( name + " has no warning " + id + "." );
	}

	string Refuse( string text )
	{
		Failed = true;
		return text;
	}

	void Leave( SuperuserMenuProfile person, long now )
	{
		person.Online = false;
		person.LastSeenTicks = now;
		_left.Remove( person.SteamId );
		_left.Insert( 0, person.SteamId );
	}

	SuperuserMenuRecord Record( string steamId, string kind, string reason, long expires, long now )
	{
		var record = new SuperuserMenuRecord();
		record.Id = "r" + _nextRecord++;
		record.Kind = kind;
		record.Reason = reason;
		record.ActorName = "You";
		record.ActorSteamId = Self();
		record.CreatedTicks = now;
		record.ExpiresTicks = expires;
		record.State = kind == "ban" || kind == "gag" ? "active" : "";
		// Kept oldest first, whenever it was made (the made-up past is added out of order)
		var records = _records[steamId];
		var at = records.Count;
		while ( at > 0 && records[at - 1].CreatedTicks > now ) at--;
		records.Insert( at, record );
		if ( records.Count > MostRecords ) records.RemoveAt( 0 );
		return record;
	}

	// The made-up world: who is online beyond the feed's own, who left, and everyone's past
	void Make( long now )
	{
		_made = true;
		var day = 1440 * TicksPerMinute;
		// Lisa's rank is temporary: 80 minutes left
		Known( "76561198000000101", "Lisa", "moderator", "Moderator", now - 400 * day, 212, 9400 ).RankEndsTicks = now + 80 * TicksPerMinute;
		Known( "76561198000000102", "Milhouse", "user", "User", now - 30 * day, 18, 1260 );
		Known( "76561198000000103", "Edna", "admin", "Admin", now - 700 * day, 530, 22100 );
		Known( "76561198000000104", "Moe", "user", "User", now - 90 * day, 64, 3900 );
		Known( "76561198000000105", "Apu Nahasapeemapetilon", "user", "User", now - 2 * day, 2, 95 );
		var frink = Known( "76561198000000106", "Frink", "owner", "Owner", now - 900 * day, 610, 30500 );
		_online.Add( Online( frink, 35, now - 51 * TicksPerMinute ) );
		MakeHistory( now );
		MakeLeft( now );
		MakeLinks( now );
		MakeBans( now );
	}

	SuperuserMenuProfile Known( string steamId, string name, string rank, string title, long first, int sessions, long minutes )
	{
		var person = Person( steamId, name );
		person.Rank = rank;
		person.RankTitle = title;
		person.FirstSeenTicks = first;
		person.Sessions = sessions;
		person.PlaytimeMinutes = minutes;
		person.Online = true;
		var addresses = new List<string>();
		addresses.Add( "203.0.113." + steamId.Substring( steamId.Length - 2 ) );
		addresses.Add( "198.51.100." + steamId.Substring( steamId.Length - 2 ) );
		_addresses[steamId] = addresses;
		return person;
	}

	static SuperuserMenuPlayer Online( SuperuserMenuProfile person, int ping, long joined )
	{
		var row = new SuperuserMenuPlayer();
		row.SteamId = person.SteamId;
		row.Name = person.Name;
		row.Rank = person.Rank;
		row.RankTitle = person.RankTitle;
		row.IsStaff = person.Rank != "user";
		row.Ping = ping;
		row.JoinedTicks = joined;
		person.Ping = ping;
		return row;
	}

	SuperuserMenuRecord Past( string steamId, string kind, string reason, string actor, long created, long expires )
	{
		var record = Record( steamId, kind, reason, expires, created );
		record.ActorName = actor;
		record.ActorSteamId = actor == "Lisa" ? "76561198000000101" : actor == "Edna" ? "76561198000000103" : "";
		if ( kind == "warn" ) record.Points = 1;
		return record;
	}

	void MakeHistory( long now )
	{
		var day = 1440 * TicksPerMinute;
		Past( "76561198000000102", "warn", "prop spam", "Edna", now - 11 * TicksPerMinute, 0 );
		Past( "76561198000000102", "warn", "spawning props on spawn", "Lisa", now - 3 * day, 0 );
		Past( "76561198000000102", "note", "Means well, keeps forgetting the prop limit.", "Lisa", now - 3 * day, 0 );
		// Moe: a long past (more than one page), an expired ban, notes over a page, and a gag in force now
		var reasons = new string[] { "mic spam", "insults in voice", "prop spam", "blocking the spawn", "rdm" };
		for ( int i = 0; i < 24; i++ )
			Past( "76561198000000104", i % 3 == 0 ? "kick" : "warn", reasons[i % 5], i % 2 == 0 ? "Lisa" : "Edna", now - (80 - i * 3) * day, 0 );
		Past( "76561198000000104", "ban", "repeated rdm", "Edna", now - 20 * day, now - 19 * day );
		for ( int i = 0; i < 22; i++ )
			Past( "76561198000000104", "note", i == 21 ? "Calms down after a warning; gag before banning." : "Checked in after report " + (i + 1) + ".", i % 2 == 0 ? "Edna" : "Lisa", now - (60 - i * 2) * day, 0 );
		Past( "76561198000000104", "gag", "mic spam", "Lisa", now - 2 * TicksPerMinute, now + 28 * TicksPerMinute );
	}

	// A page and more of bans and gags on players who aren't around (some run out soon, some are permanent), and
	// Milhouse's gag that ends in 40 s
	void MakeBans( long now )
	{
		Past( "76561198000000102", "gag", "crying in voice", "Server", now - 20 * TicksPerMinute, now + 40 * TicksPerSecond );
		for ( int i = 0; i < MadeUpBans; i++ )
		{
			var created = now - (i + 2) * 7 * 60 * TicksPerMinute;
			var days = Next( 4 );
			var expires = days == 0 ? 0 : now + (days * 24 * 60 - i * 17) * TicksPerMinute;
			var person = Person( MadeUpId( i ), MadeUpName( i ) );
			person.LastSeenTicks = created;
			Past( person.SteamId, Next( 5 ) == 0 ? "gag" : "ban", Reasons.Split( ',' )[Next( ReasonCount )], Next( 2 ) == 0 ? "Lisa" : "Edna", created, expires );
		}
	}

	// A small fixed sequence, so the made-up data is the same every run
	int Next( int below )
	{
		_seed = (int)(((long)_seed * 1103515245L + 12345L) & 0x7fffffffL);
		return below <= 1 ? 0 : (_seed >> 8) % below;
	}

	// Who left lately: a banned lender, a warned regular, a kicked spammer and a quiet one
	void MakeLeft( long now )
	{
		var day = 1440 * TicksPerMinute;
		var snake = Gone( Known( "76561198000000777", "Snake", "user", "User", now - 12 * day, 9, 410 ), now - 70 * TicksPerMinute );
		snake.Names.Add( "Jailbird" );
		Past( snake.SteamId, "kick", "aimbot suspicion", "Lisa", now - 72 * TicksPerMinute, 0 );
		Past( snake.SteamId, "ban", "ban evasion", "Lisa", now - 63 * TicksPerMinute, now - 63 * TicksPerMinute + day );
		var kearney = Gone( Known( "76561198000000107", "Kearney", "user", "User", now - 40 * day, 31, 2200 ), now - 12 * TicksPerMinute );
		Past( kearney.SteamId, "warn", "killing new players", "Edna", now - 5 * day, 0 );
		Past( kearney.SteamId, "warn", "killing new players", "Lisa", now - 2 * day, 0 );
		Past( kearney.SteamId, "warn", "prop pushing", "Lisa", now - 30 * TicksPerMinute, 0 );
		var nelson = Gone( Known( "76561198000000108", "Nelson", "user", "User", now - 6 * day, 4, 180 ), now - 40 * TicksPerMinute );
		Past( nelson.SteamId, "kick", "chat spam", "Edna", now - 40 * TicksPerMinute, 0 );
		Gone( Known( "76561198000000109", "Jimbo", "user", "User", now - 200 * day, 77, 5100 ), now - 190 * TicksPerMinute );
		_left.Add( kearney.SteamId );
		_left.Add( nelson.SteamId );
		_left.Add( snake.SteamId );
		_left.Add( "76561198000000109" );
	}

	static SuperuserMenuProfile Gone( SuperuserMenuProfile person, long left )
	{
		person.Online = false;
		person.LastSeenTicks = left;
		return person;
	}

	// Apu plays on a copy lent by Snake (banned): linked, scored for ban evasion, flagged by the anticheat
	void MakeLinks( long now )
	{
		var apu = _people["76561198000000105"];
		apu.FamilyOwner = "76561198000000777";
		apu.FamilyOwnerName = "Snake";
		apu.Names.Add( "apu" );
		apu.Names.Add( "Snake2" );
		apu.EvasionScore = 72;
		_linked[apu.SteamId] = new List<SuperuserMenuLinked> { Link( "76561198000000777", "Snake", "Family-share owner", true ) };
		var evidence = new List<SuperuserMenuEvidence>();
		evidence.Add( Evidence( "Family-share owner banned", 50, "Snake (76561198000000777) banned 63 min ago: ban evasion" ) );
		evidence.Add( Evidence( "Joined soon after a ban", 12, "First join 2 days after Snake's earlier kick" ) );
		evidence.Add( Evidence( "Name like a banned account's", 10, "Earlier name \"Snake2\" is 83% like \"Snake\"" ) );
		_evidence[apu.SteamId] = evidence;
		var flags = new List<JsonObject>();
		flags.Add( Flag( 2, apu, "aim", "Aim statistics", "Snap rate 4.1 standard deviations over the server's", now - 4 * TicksPerMinute, "log" ) );
		flags.Add( Flag( 1, apu, "shot", "Shot validation", "Hit through a wall at 38 m (trace blocked)", now - 6 * TicksPerMinute, "block" ) );
		_flags[apu.SteamId] = flags;
		var moe = _people["76561198000000104"];
		moe.EvasionScore = 15;
		_linked[moe.SteamId] = new List<SuperuserMenuLinked> { Link( "76561198000000110", "Barney", "Same client token", false ) };
		_evidence[moe.SteamId] = new List<SuperuserMenuEvidence> { Evidence( "Same client token as a linked account", 15, "Barney (76561198000000110) used this machine 9 days ago" ) };
	}

	static SuperuserMenuLinked Link( string steamId, string name, string why, bool banned )
	{
		var link = new SuperuserMenuLinked();
		link.SteamId = steamId;
		link.Name = name;
		link.Why = why;
		link.Banned = banned;
		return link;
	}

	static SuperuserMenuEvidence Evidence( string signal, int points, string detail )
	{
		var evidence = new SuperuserMenuEvidence();
		evidence.Signal = signal;
		evidence.Points = points;
		evidence.Detail = detail;
		return evidence;
	}

	// A flag as CAnticheat sends it: {id, check, checkTitle, steamId, name, at (unix s), reason, strikes, action, dryRun, evidence}
	static JsonObject Flag( int id, SuperuserMenuProfile person, string check, string title, string reason, long ticks, string action )
	{
		var flag = new JsonObject();
		flag["id"] = JsonValue.Create( id );
		flag["check"] = JsonValue.Create( check );
		flag["checkTitle"] = JsonValue.Create( title );
		flag["steamId"] = JsonValue.Create( person.SteamId );
		flag["name"] = JsonValue.Create( person.Name );
		flag["at"] = JsonValue.Create( (ticks - 621355968000000000L) / TicksPerSecond );
		flag["reason"] = JsonValue.Create( reason );
		flag["strikes"] = JsonValue.Create( 1 );
		flag["action"] = JsonValue.Create( action );
		flag["dryRun"] = JsonValue.Create( false );
		flag["evidence"] = JsonValue.Create( true );
		return flag;
	}
}

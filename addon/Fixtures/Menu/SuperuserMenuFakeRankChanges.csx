/// <summary>
/// The fake feed's rank commands applied to its made-up ranks and members (<see cref="SuperuserMenuFakeRanks"/>), each
/// answered "ok:&lt;text&gt;" or "no:&lt;text&gt;" in the host's words, plus the resolver's rule for what a rank does with a
/// key. Only for trying the screens; the host decides for real.
/// </summary>
public static class SuperuserMenuFakeRankChanges
{
	const long TicksPerSecond = 10000000L;
	const int MostRanks = 64;
	const int MostMembers = 4000;

	// rank <steamid> <rank> [length]
	public static string Rank( List<SuperuserMenuRank> ranks, List<SuperuserMenuRankMember> members, List<SuperuserMenuPlayer> players, string[] words )
	{
		if ( words.Length < 3 || !SuperuserSteamId.IsValid( words[1] ) ) return "no:Use: rank <steamid> <rank> [length].";
		var rank = words[2].ToLowerInvariant();
		if ( Find( ranks, rank ) is null ) return "no:There is no rank '" + rank + "'.";
		long expires = 0;
		if ( words.Length > 3 )
		{
			var length = SuperuserDuration.Parse( words[3] );
			if ( length is null ) return "no:'" + words[3] + "' isn't a length.";
			if ( !length.IsPermanent ) expires = System.DateTime.UtcNow.Ticks + length.Seconds * TicksPerSecond;
		}
		var member = Member( members, players, words[1] );
		member.Rank = rank;
		member.ExpiresTicks = rank == "player" ? 0 : expires;
		return "ok:" + (member.Name != "" ? member.Name : member.SteamId) + " is now " + rank + ".";
	}

	// group <create|delete|immunity|parents|allow|deny|unset|limit> <rank> …
	public static string Group( List<SuperuserMenuRank> ranks, string[] words )
	{
		if ( words.Length < 3 ) return "no:Use: group <change> <rank> ….";
		var how = words[1];
		var id = words[2].ToLowerInvariant();
		if ( how == "create" ) return Create( ranks, words, id );
		var rank = Find( ranks, id );
		if ( rank is null || id == "owner" ) return "no:Group does not exist.";
		if ( how == "delete" ) return Delete( ranks, rank );
		if ( words.Length < 4 ) return "no:Use: group " + how + " <rank> <value>.";
		if ( how == "immunity" ) return Immunity( rank, words[3] );
		if ( how == "parents" ) return Parents( ranks, rank, words[3] );
		if ( how == "allow" || how == "deny" || how == "unset" ) return Entry( rank.Allowed, rank.Denied, how, words[3], "Group '" + id + "'" );
		if ( how == "limit" && words.Length == 5 ) return Limit( rank, words[3], words[4] );
		return "no:Unknown group change '" + how + "'.";
	}

	static string Create( List<SuperuserMenuRank> ranks, string[] words, string id )
	{
		if ( !SuperuserKey.IsValid( id ) || id == "owner" ) return "no:Group id '" + id + "' must be a lowercase key other than 'owner'.";
		if ( Find( ranks, id ) is not null ) return "no:Group '" + id + "' is missing or already exists.";
		var rank = new SuperuserMenuRank();
		rank.Id = id;
		rank.Title = id.Substring( 0, 1 ).ToUpperInvariant() + id.Substring( 1 );
		if ( words.Length > 3 && Immunity( rank, words[3] ).StartsWith( "no:" ) ) return "no:Immunity must be 0-99.";
		if ( words.Length > 4 && words[4] != "none" ) rank.Parents.AddRange( words[4].Split( ',' ) );
		var at = 0;
		while ( at < ranks.Count && at < MostRanks && ranks[at].Immunity >= rank.Immunity && ranks[at].Id != "player" ) at++;
		ranks.Insert( at, rank );
		return "ok:Created group '" + id + "'.";
	}

	static string Delete( List<SuperuserMenuRank> ranks, SuperuserMenuRank rank )
	{
		var used = rank.Id == "player" || rank.Members > 0;
		var at = -1;
		for ( int i = 0; i < ranks.Count && i < MostRanks; i++ )
		{
			if ( ranks[i].Parents.Contains( rank.Id ) ) used = true;
			if ( ranks[i].Id == rank.Id ) at = i;
		}
		if ( used ) return "no:Cannot delete player or a referenced group; remove explicit references first.";
		ranks.RemoveAt( at );
		return "ok:Deleted group '" + rank.Id + "'.";
	}

	static string Immunity( SuperuserMenuRank rank, string text )
	{
		var value = 0;
		if ( text.Length < 1 || text.Length > 2 || !SuperuserSteamId.IsDigits( text ) ) return "no:Immunity must be 0-99.";
		for ( int i = 0; i < text.Length; i++ ) value = value * 10 + (text[i] - '0');
		rank.Immunity = value;
		return "ok:" + rank.Id + " has immunity " + value + ".";
	}

	static string Parents( List<SuperuserMenuRank> ranks, SuperuserMenuRank rank, string list )
	{
		var next = list == "none" ? new List<string>() : new List<string>( list.Split( ',' ) );
		for ( int i = 0; i < next.Count && i < 16; i++ )
			if ( Find( ranks, next[i] ) is null || next[i] == "owner" || next[i] == rank.Id ) return "no:Group '" + rank.Id + "' can't inherit '" + next[i] + "'.";
		rank.Parents.Clear();
		rank.Parents.AddRange( next );
		return "ok:" + rank.Id + " inherits " + (next.Count == 0 ? "nothing" : list) + ".";
	}

	static string Limit( SuperuserMenuRank rank, string kind, string length )
	{
		if ( kind != "ban" && kind != "gag" ) return "no:A limit needs a group, a ban or gag, and a length.";
		var value = length == "none" ? "" : length;
		if ( value != "" && SuperuserDuration.Parse( value ) is null ) return "no:'" + length + "' isn't a length.";
		if ( kind == "ban" ) rank.BanLimit = value;
		else rank.GagLimit = value;
		return "ok:" + rank.Id + " " + kind + " limit: " + (value == "" ? "none" : value) + ".";
	}

	// allow, deny or unset one key on a rank's or a player's entries
	static string Entry( List<string> allowed, List<string> denied, string how, string key, string who )
	{
		if ( !SuperuserKey.IsValid( key ) ) return "no:'" + key + "' isn't a known permission.";
		allowed.Remove( key );
		denied.Remove( key );
		if ( how == "allow" ) allowed.Add( key );
		if ( how == "deny" ) denied.Add( key );
		return "ok:" + who + " " + (how == "unset" ? "no longer sets" : how + "s") + " '" + key + "'.";
	}

	// user <allow|deny|unset> <steamid> <key>
	public static string User( List<SuperuserMenuRankMember> members, List<SuperuserMenuPlayer> players, string[] words )
	{
		if ( words.Length != 4 || !SuperuserSteamId.IsValid( words[2] ) ) return "no:Use: user <allow|deny|unset> <steamid> <permission>.";
		var how = words[1];
		if ( how != "allow" && how != "deny" && how != "unset" ) return "no:Use allow, deny or unset.";
		var member = Member( members, players, words[2] );
		return Entry( member.Allowed, member.Denied, how, words[3], member.Name != "" ? member.Name : member.SteamId );
	}

	/// <summary>The resolver's answer, worded as the host words it, starting "Allowed: " or "Denied: ".</summary>
	public static string Explain( List<SuperuserMenuRank> ranks, List<SuperuserMenuRankMember> members, string steamId, string key )
	{
		var member = FindMember( members, steamId );
		var rankId = member is null ? "player" : member.Rank;
		if ( rankId == "owner" ) return "Allowed: Owners have every permission.";
		if ( member is not null && member.Allowed.Contains( key ) ) return $"Allowed: Allowed '{key}' for this player directly.";
		if ( member is not null && member.Denied.Contains( key ) ) return $"Denied: Denied '{key}' for this player directly.";
		var rank = Find( ranks, rankId );
		var effect = rank is null ? "" : Effect( ranks, rank, key );
		if ( effect == "deny" ) return $"Denied: Group '{rankId}' denies '{key}'.";
		if ( effect.StartsWith( "deny:" ) ) return $"Denied: Group '{effect.Substring( 5 )}' denies '{key}'.";
		if ( effect == "allow" ) return $"Allowed: Group '{rankId}' grants '{key}'.";
		if ( effect.StartsWith( "allow:" ) ) return $"Allowed: Group '{effect.Substring( 6 )}' grants '{key}'.";
		return $"Denied: No group grants '{key}'.";
	}

	/// <summary>What <paramref name="rank"/> does with <paramref name="key"/>: "allow"/"deny" itself, "allow:x"/"deny:x" inherited (a deny anywhere wins), "".</summary>
	public static string Effect( List<SuperuserMenuRank> ranks, SuperuserMenuRank rank, string key )
	{
		if ( rank.Allowed.Contains( key ) ) return "allow";
		if ( rank.Denied.Contains( key ) ) return "deny";
		var stack = new List<string>( rank.Parents );
		var seen = new HashSet<string> { rank.Id };
		var allowedBy = "";
		for ( int step = 0; stack.Count > 0 && step < MostRanks; step++ )
		{
			var id = stack[0];
			stack.RemoveAt( 0 );
			if ( !seen.Add( id ) ) continue;
			var parent = Find( ranks, id );
			if ( parent is null ) continue;
			if ( parent.Denied.Contains( key ) ) return "deny:" + id;
			if ( allowedBy == "" && parent.Allowed.Contains( key ) ) allowedBy = id;
			for ( int p = 0; p < parent.Parents.Count && p < 16; p++ ) stack.Add( parent.Parents[p] );
		}
		return allowedBy == "" ? "" : "allow:" + allowedBy;
	}

	/// <summary>Members per rank counted again (after a change).</summary>
	public static void Count( List<SuperuserMenuRank> ranks, List<SuperuserMenuRankMember> members )
	{
		for ( int r = 0; r < ranks.Count && r < MostRanks; r++ )
		{
			var count = 0;
			if ( ranks[r].Id != "player" )
				for ( int m = 0; m < members.Count && m < MostMembers; m++ ) if ( members[m].Rank == ranks[r].Id ) count++;
			ranks[r].Members = count;
		}
	}

	/// <summary>Fills <paramref name="page"/> with its slice of <paramref name="matches"/>.</summary>
	public static void Fill( SuperuserMenuPage page, List<object> matches )
	{
		page.Items.Clear();
		var first = page.Query.Page * SuperuserMenuPage.PageSize;
		for ( int i = first; i < matches.Count && i < first + SuperuserMenuPage.PageSize; i++ ) page.Items.Add( matches[i] );
		page.Count = matches.Count;
		page.Pages = Math.Max( 1, (matches.Count + SuperuserMenuPage.PageSize - 1) / SuperuserMenuPage.PageSize );
		page.State = "ok";
		page.Problem = "";
	}

	public static SuperuserMenuRank Find( List<SuperuserMenuRank> ranks, string id )
	{
		for ( int i = 0; i < ranks.Count && i < MostRanks; i++ ) if ( ranks[i].Id == id ) return ranks[i];
		return null;
	}

	public static SuperuserMenuRankMember FindMember( List<SuperuserMenuRankMember> members, string steamId )
	{
		for ( int i = 0; i < members.Count && i < MostMembers; i++ ) if ( members[i].SteamId == steamId ) return members[i];
		return null;
	}

	// The player's entry, made when the server had none (named from the players online)
	static SuperuserMenuRankMember Member( List<SuperuserMenuRankMember> members, List<SuperuserMenuPlayer> players, string steamId )
	{
		var member = FindMember( members, steamId );
		if ( member is not null ) return member;
		member = new SuperuserMenuRankMember();
		member.SteamId = steamId;
		for ( int i = 0; i < players.Count && i < 256; i++ ) if ( players[i].SteamId == steamId ) member.Name = players[i].Name;
		members.Add( member );
		return member;
	}
}

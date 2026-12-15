/// <summary>
/// The fake feed's ranks (<see cref="SuperuserMenuFakeData"/>): the default ranks plus a custom one, a few members (one
/// temporary, one offline), direct permissions, and answers to the rank commands the Ranks section sends, refused in
/// the Core's words where the host would refuse: rank, group create/delete/immunity/parents/allow/deny/unset/limit,
/// user allow/deny/unset and explain. The listen host is an owner.
/// </summary>
public sealed class SuperuserMenuFakeRanks
{
	const long TicksPerHour = 36000000000L;
	const int MostRanks = 64;
	const int MostMembers = 4000;

	List<SuperuserMenuRank> _ranks = new List<SuperuserMenuRank>();
	List<SuperuserMenuRankMember> _members = new List<SuperuserMenuRankMember>();
	List<SuperuserMenuPermission> _keys = new List<SuperuserMenuPermission>();

	/// <summary>Makes the ranks, members and permission keys, says this player is an owner when hosting, and adds the rank commands.</summary>
	public void Fill( SuperuserMenuData menu )
	{
		var owner = !Networking.IsActive || Networking.IsHost;
		menu.SetOwner( owner );
		menu.SetImmunity( owner ? 100 : 0 );
		var ranks = _ranks;
		ranks.Add( Rank( "owner", "Owner", 100, "" ) );
		ranks.Add( Rank( "admin", "Admin", 50, "moderator" ) );
		ranks.Add( Rank( "moderator", "Moderator", 10, "player" ) );
		ranks.Add( Rank( "trusted", "Trusted", 5, "player" ) );
		ranks.Add( Rank( "player", "Player", 0, "" ) );
		Allow( ranks[4], "admin.help admin.results.own admin.players.report" );
		Allow( ranks[2], "admin.players.kick admin.players.warn admin.players.note admin.players.gag admin.players.ungag admin.reports.read admin.reports.handle" );
		Allow( ranks[1], "admin.players.ban admin.players.unban admin.players.history admin.evasion.review admin.settings.edit admin.prefixes.manage admin.ranks.manage" );
		Allow( ranks[3], "prefixes.own" );
		ranks[2].BanLimit = "1d";
		ranks[2].GagLimit = "1d";
		Keys( _keys );
		MakeMembers();
		Commands( menu.Commands() );
	}

	static SuperuserMenuRank Rank( string id, string title, int immunity, string parent )
	{
		var rank = new SuperuserMenuRank();
		rank.Id = id;
		rank.Title = title;
		rank.Immunity = immunity;
		if ( parent != "" ) rank.Parents.Add( parent );
		return rank;
	}

	static void Allow( SuperuserMenuRank rank, string keys )
	{
		var split = keys.Split( ' ' );
		for ( int i = 0; i < split.Length; i++ ) rank.Allowed.Add( split[i] );
	}

	void MakeMembers()
	{
		var now = System.DateTime.UtcNow.Ticks;
		foreach ( var connection in Connection.All )
			if ( connection.IsHost ) Member( _members, connection.SteamId.ToString(), connection.DisplayName, "owner", 0 );
		Member( _members, "76561198000000101", "Lisa", "moderator", 0 );
		Member( _members, "76561198000000103", "Edna", "admin", 0 );
		Member( _members, "76561198000000106", "Barney", "moderator", now + 50 * TicksPerHour );
		Member( _members, "76561198000000107", "Otto", "trusted", 0 );
		var moe = Member( _members, "76561198000000104", "Moe", "player", 0 );
		moe.Denied.Add( "admin.players.report" );
		var milhouse = Member( _members, "76561198000000102", "Milhouse", "player", 0 );
		milhouse.Allowed.Add( "prefixes.own" );
		SuperuserMenuFakeRankChanges.Count( _ranks, _members );
	}

	static SuperuserMenuRankMember Member( List<SuperuserMenuRankMember> members, string steamId, string name, string rank, long expires )
	{
		var member = new SuperuserMenuRankMember();
		member.SteamId = steamId;
		member.Name = name;
		member.Rank = rank;
		member.ExpiresTicks = expires;
		members.Add( member );
		return member;
	}

	static void Keys( List<SuperuserMenuPermission> keys )
	{
		Key( keys, "admin.help", "See your commands and how to use them." );
		Key( keys, "admin.results.own", "See the outcome of your own commands." );
		Key( keys, "admin.players.report", "Report another player to staff." );
		Key( keys, "admin.players.kick", "Remove a player from the server." );
		Key( keys, "admin.players.warn", "Warn a player; enough warnings punish on their own." );
		Key( keys, "admin.players.note", "Leave notes on a player for staff." );
		Key( keys, "admin.players.gag", "Stop a player's voice reaching anyone." );
		Key( keys, "admin.players.ungag", "Lift a player's gag." );
		Key( keys, "admin.players.ban", "Ban a player, online or not." );
		Key( keys, "admin.players.unban", "Lift a player's ban." );
		Key( keys, "admin.players.history", "See a player's bans, gags, warnings and notes." );
		Key( keys, "admin.reports.read", "See the reports players file." );
		Key( keys, "admin.reports.handle", "Claim and resolve reports." );
		Key( keys, "admin.limits.bypass", "Give bans and gags longer than the rank's limits." );
		Key( keys, "admin.evasion.review", "Review players flagged for ban evasion." );
		Key( keys, "admin.evasion.bypass", "Never scored for ban evasion." );
		Key( keys, "admin.audit.read", "See every staff action, not just your own." );
		Key( keys, "admin.permissions.explain", "Check other players' access." );
		Key( keys, "admin.security.manage", "Change security settings." );
		Key( keys, "admin.settings.edit", "Change every server setting." );
		Key( keys, "admin.prefixes.manage", "Create prefixes and give them out." );
		Key( keys, "admin.ranks.manage", "Give and take ranks below your own." );
		Key( keys, "admin.modules.manage", "Turn modules on and off." );
		var module = Key( keys, "prefixes.own", "Wear a prefix of your own." );
		module.Module = "prefixes";
	}

	static SuperuserMenuPermission Key( List<SuperuserMenuPermission> keys, string key, string description )
	{
		var permission = new SuperuserMenuPermission();
		permission.Key = key;
		permission.Description = description;
		keys.Add( permission );
		return permission;
	}

	static void Commands( List<SuperuserCommandDescriptor> commands )
	{
		var change = SuperuserExecutionPolicy.ChangesState;
		commands.Add( new SuperuserCommandDescriptor( "group", "admin.ranks.manage", "Define ranks (owners): create, delete, immunity, parents, allow, deny, unset, limit.", change )
			.Argument( SuperuserArgumentDescriptor.Remainder( "change", "What to change." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "user", "admin.ranks.manage", "Allow, deny or unset a permission for one player (owners).", change )
			.Argument( SuperuserArgumentDescriptor.Remainder( "change", "allow|deny|unset <player> <permission>." ) ) );
		commands.Add( new SuperuserCommandDescriptor( "explain", "admin.permissions.explain", "Whether a player has a permission, and why.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose access.", SuperuserTargetPolicy.AnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Text( "permission", "The permission key." ) ) );
	}

	/// <summary>
	/// Answers <paramref name="line"/> when it is a rank command: "ok:&lt;text&gt;" or "no:&lt;text&gt;"; "" when it isn't one
	/// (the fake feed answers it as before). A change marks the rank lists changed.
	/// </summary>
	public string Answer( SuperuserMenuData menu, string line )
	{
		var words = line.Split( ' ' );
		if ( words.Length < 2 ) return "";
		var verb = words[0].ToLowerInvariant();
		var answer = "";
		if ( verb == "rank" ) answer = SuperuserMenuFakeRankChanges.Rank( _ranks, _members, menu.Players(), words );
		else if ( verb == "group" ) answer = SuperuserMenuFakeRankChanges.Group( _ranks, words );
		else if ( verb == "user" ) answer = SuperuserMenuFakeRankChanges.User( _members, menu.Players(), words );
		else if ( verb == "explain" && words.Length == 3 ) return "ok:" + SuperuserMenuFakeRankChanges.Explain( _ranks, _members, words[1], words[2] );
		if ( answer.StartsWith( "ok:" ) )
		{
			SuperuserMenuFakeRankChanges.Count( _ranks, _members );
			menu.ListChanged( "ranks" );
			menu.ListChanged( "rank" );
			menu.ListChanged( "members" );
			menu.ListChanged( "user" );
			menu.ListChanged( "permissions" );
			menu.ListChanged( "granted" );
		}
		return answer;
	}

	/// <summary>Answers a page of ranks, rank, members, user, permissions or granted; false for any other list.</summary>
	public bool AnswerPage( SuperuserMenuPage page )
	{
		var list = page.Query.List;
		var key = page.Query.Key;
		var search = page.Query.Search.ToLowerInvariant();
		var matches = new List<object>();
		if ( list == "ranks" ) for ( int i = 0; i < _ranks.Count; i++ ) matches.Add( _ranks[i] );
		else if ( list == "rank" || list == "user" ) One( list, key, matches );
		else if ( list == "members" ) Members( key, search, matches );
		else if ( list == "permissions" || list == "granted" ) Permissions( list, key, search, matches );
		else return false;
		SuperuserMenuFakeRankChanges.Fill( page, matches );
		return true;
	}

	void One( string list, string key, List<object> matches )
	{
		if ( list == "rank" )
		{
			var rank = SuperuserMenuFakeRankChanges.Find( _ranks, key );
			if ( rank is not null ) matches.Add( rank );
			return;
		}
		var member = SuperuserMenuFakeRankChanges.FindMember( _members, key );
		if ( member is null )
		{
			member = new SuperuserMenuRankMember();
			member.SteamId = key;
		}
		matches.Add( member );
	}

	void Members( string rank, string search, List<object> matches )
	{
		for ( int i = 0; i < _members.Count && i < MostMembers; i++ )
		{
			var member = _members[i];
			member.Direct = member.Allowed.Count + member.Denied.Count;
			if ( rank != "" && member.Rank != rank ) continue;
			if ( rank == "" && member.Rank == "player" && member.Direct == 0 ) continue;
			if ( search != "" && !member.Name.ToLowerInvariant().Contains( search ) && !member.SteamId.Contains( search ) ) continue;
			matches.Add( member );
		}
	}

	// Every key (with what the rank does with it, when one is asked about), or only those the rank grants or denies
	void Permissions( string list, string rankId, string search, List<object> matches )
	{
		var rank = SuperuserMenuFakeRankChanges.Find( _ranks, rankId );
		for ( int i = 0; i < _keys.Count; i++ )
		{
			var key = _keys[i];
			if ( search != "" && !key.Key.Contains( search ) ) continue;
			var effect = rank is null ? "" : SuperuserMenuFakeRankChanges.Effect( _ranks, rank, key.Key );
			if ( list == "granted" && effect == "" ) continue;
			var row = new SuperuserMenuPermission();
			row.Key = key.Key;
			row.Description = key.Description;
			row.Module = key.Module;
			row.Effect = effect;
			matches.Add( row );
		}
	}
}

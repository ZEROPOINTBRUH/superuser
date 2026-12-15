/// <summary>
/// Every prefix plus who wears which: a prefix per group and per player, set by staff. A player's own prefix beats
/// every group prefix; otherwise the group with the highest immunity that has a prefix wins (ties by group id).
/// </summary>
public sealed class SuperuserPrefixCatalog
{
	public const int MaximumPrefixes = 64;
	public const int MaximumGroupAssignments = 128;
	public const int MaximumUserAssignments = 1024;

	Dictionary<string, SuperuserPrefix> _prefixes = new Dictionary<string, SuperuserPrefix>();
	Dictionary<string, string> _groups = new Dictionary<string, string>();
	Dictionary<string, string> _users = new Dictionary<string, string>();

	public SuperuserPrefix Find( string id ) => id is not null && _prefixes.ContainsKey( id ) ? _prefixes[id] : null;

	/// <summary>Every prefix, ordered by id (a copy).</summary>
	public List<SuperuserPrefix> Prefixes()
	{
		var ids = _prefixes.Keys.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var prefixes = new List<SuperuserPrefix>();
		foreach ( var id in ids ) prefixes.Add( _prefixes[id] );
		return prefixes;
	}

	/// <summary>The prefix assigned to a group, or null.</summary>
	public string GroupPrefix( string groupId ) => groupId is not null && _groups.ContainsKey( groupId ) ? _groups[groupId] : null;

	/// <summary>The prefix assigned to a player directly, or null.</summary>
	public string UserPrefix( string steamId ) => steamId is not null && _users.ContainsKey( steamId ) ? _users[steamId] : null;

	/// <summary>Group id to prefix id (a copy).</summary>
	public Dictionary<string, string> Groups() => new Dictionary<string, string>( _groups );

	/// <summary>Steam ID to prefix id (a copy).</summary>
	public Dictionary<string, string> Users() => new Dictionary<string, string>( _users );

	/// <summary>Adds a prefix or replaces the one with its id.</summary>
	public void Save( SuperuserPrefix prefix )
	{
		if ( prefix is null ) throw new Exception( "No prefix to save." );
		if ( !_prefixes.ContainsKey( prefix.Id ) && _prefixes.Count >= MaximumPrefixes ) throw new Exception( $"A server can have at most {MaximumPrefixes} prefixes." );
		_prefixes[prefix.Id] = prefix;
	}

	/// <summary>Deletes a prefix and every assignment that used it; false when there was none.</summary>
	public bool Delete( string id )
	{
		if ( Find( id ) is null ) return false;
		_prefixes.Remove( id );
		RemoveValue( _groups, id );
		RemoveValue( _users, id );
		return true;
	}

	/// <summary>Gives a group (or "owner" for every owner) a prefix; a null prefix id clears it.</summary>
	public void AssignGroup( string groupId, string prefixId )
	{
		if ( !SuperuserKey.IsValid( groupId ) ) throw new Exception( $"'{groupId}' isn't a group id." );
		Assign( _groups, groupId, prefixId, MaximumGroupAssignments );
	}

	/// <summary>Gives a player their own prefix; a null prefix id clears it.</summary>
	public void AssignUser( string steamId, string prefixId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		Assign( _users, steamId, prefixId, MaximumUserAssignments );
	}

	/// <summary>
	/// The prefix a player wears: their own, else that of their highest-immunity group that has one (ties by group
	/// id), else null. <c>groupImmunity</c> holds every group that applies to the player (inherited ones too, and
	/// "owner" at the owner level for owners).
	/// </summary>
	public SuperuserPrefix Resolve( string steamId, Dictionary<string, int> groupImmunity )
	{
		var own = UserPrefix( steamId );
		if ( own is not null ) return Find( own );
		string best = null;
		var bestImmunity = int.MinValue;
		if ( groupImmunity is null ) return null;
		foreach ( var group in groupImmunity.Keys )
		{
			if ( !_groups.ContainsKey( group ) ) continue;
			var immunity = groupImmunity[group];
			var better = immunity > bestImmunity || (immunity == bestImmunity && string.CompareOrdinal( group, best ) < 0);
			if ( !better ) continue;
			best = group;
			bestImmunity = immunity;
		}

		return best is null ? null : Find( _groups[best] );
	}

	void Assign( Dictionary<string, string> map, string key, string prefixId, int maximum )
	{
		if ( prefixId is null )
		{
			map.Remove( key );
			return;
		}

		if ( Find( prefixId ) is null ) throw new Exception( $"There is no prefix called '{prefixId}'." );
		if ( !map.ContainsKey( key ) && map.Count >= maximum ) throw new Exception( "Too many prefix assignments." );
		map[key] = prefixId;
	}

	static void RemoveValue( Dictionary<string, string> map, string value )
	{
		var keys = new List<string>();
		foreach ( var key in map.Keys )
			if ( map[key] == value ) keys.Add( key );
		foreach ( var key in keys ) map.Remove( key );
	}
}

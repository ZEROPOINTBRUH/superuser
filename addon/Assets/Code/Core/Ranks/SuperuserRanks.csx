/// <summary>
/// Every group and stored player, at one revision. Call <see cref="Validate"/> after building or loading it, and again
/// after every edit: a successful validation that follows an edit raises <see cref="Revision"/> by one, so a saved or
/// sent copy can tell it is out of date. A
/// <see cref="SuperuserRankResolver"/> works on its own copy, so edit these ranks freely and make a new resolver to
/// apply the edit.
/// </summary>
public sealed class SuperuserRanks
{
	public const int MaximumGroups = 64;
	public const int MaximumUsers = 4000;
	public const int MaximumDefaulted = 4096;

	/// <summary>The group every player is in, stored or not.</summary>
	public const string PlayerGroup = "player";

	public long Revision { get; private set; }

	Dictionary<string, SuperuserGroup> _groups = new Dictionary<string, SuperuserGroup>();
	Dictionary<string, SuperuserRankUser> _users = new Dictionary<string, SuperuserRankUser>();
	Dictionary<string, List<string>> _ancestors;
	HashSet<string> _defaulted = new HashSet<string>();
	bool _validated;
	long _validatedChanges;

	// Groups and players added or removed: with the edits counted inside them, tells an edit from none
	long _reshapes;
	long _validatedReshapes;

	public SuperuserRanks( long revision )
	{
		if ( revision < 0 ) throw new Exception( "The ranks revision can't be negative." );
		Revision = revision;
	}

	/// <summary>
	/// Whether a module permission's default grant was already applied on this server (applied once, the first time a
	/// module registered the key, so an owner's later revoke sticks).
	/// </summary>
	public bool IsDefaulted( string permission ) => permission is not null && _defaulted.Contains( permission );

	/// <summary>How many default grants are remembered.</summary>
	public int DefaultedCount => _defaulted.Count;

	/// <summary>Records that a permission's default grant was applied. Throws on a malformed key or past the cap.</summary>
	public void MarkDefaulted( string permission )
	{
		if ( !SuperuserKey.IsValid( permission ) ) throw new Exception( $"Permission '{permission}' must be a lowercase key." );
		if ( _defaulted.Contains( permission ) ) return;
		if ( _defaulted.Count >= MaximumDefaulted ) throw new Exception( $"At most {MaximumDefaulted} default grants are remembered." );
		_defaulted.Add( permission );
		_reshapes++;
	}

	/// <summary>The permissions whose default grant was applied (a copy, sorted).</summary>
	public List<string> Defaulted()
	{
		var keys = _defaulted.ToList();
		keys.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return keys;
	}

	public void AddGroup( SuperuserGroup group )
	{
		if ( group is null || _groups.ContainsKey( group.Id ) ) throw new Exception( $"Group '{group?.Id}' is missing or already exists." );
		if ( _groups.Count >= MaximumGroups ) throw new Exception( $"At most {MaximumGroups} groups." );
		_groups[group.Id] = group;
		_ancestors = null;
		_reshapes++;
	}

	/// <summary>
	/// Deletes a group. Refused (the reason, else null) for `player`, an unknown group, and a group in use: a player is
	/// in it (or goes back to it when a temporary rank ends) or another group inherits it. Owner-only, see
	/// <see cref="SuperuserRankResolver.MayEditRanks"/>.
	/// </summary>
	public string RemoveGroup( string id )
	{
		if ( id is null || !_groups.ContainsKey( id ) ) return "Group does not exist.";
		var used = id == PlayerGroup;
		foreach ( var group in _groups.Values )
			if ( group.Parents().Contains( id ) ) used = true;
		foreach ( var user in _users.Values )
			if ( user.Groups().Contains( id ) || user.Restore().Contains( id ) ) used = true;
		if ( used ) return "Cannot delete player or a referenced group; remove explicit references first.";
		_groups.Remove( id );
		_ancestors = null;
		_reshapes++;
		return null;
	}

	public void AddUser( SuperuserRankUser user )
	{
		if ( user is null || _users.ContainsKey( user.SteamId ) ) throw new Exception( $"Player '{user?.SteamId}' is missing or already stored." );
		if ( _users.Count >= MaximumUsers ) throw new Exception( $"At most {MaximumUsers} stored players." );
		_users[user.SteamId] = user;
		_ancestors = null;
		_reshapes++;
	}

	/// <summary>A group by id, or null.</summary>
	public SuperuserGroup Group( string id ) => id is not null && _groups.ContainsKey( id ) ? _groups[id] : null;

	/// <summary>A stored player by Steam ID, or null (they are only in `player`).</summary>
	public SuperuserRankUser User( string steamId ) => steamId is not null && _users.ContainsKey( steamId ) ? _users[steamId] : null;

	/// <summary>Every group, in the order added (a copy).</summary>
	public List<SuperuserGroup> Groups() => _groups.Values.ToList();

	/// <summary>Every stored player, in the order added (a copy).</summary>
	public List<SuperuserRankUser> Users() => _users.Values.ToList();

	/// <summary>Stored players whose temporary rank has ended at <c>now</c>, at most <c>most</c> of them, soonest first.</summary>
	public List<SuperuserRankUser> Ended( long now, int most )
	{
		var ended = new List<SuperuserRankUser>();
		foreach ( var user in _users.Values )
			if ( user.IsTemporary && user.Until <= now ) ended.Add( user );
		ended.Sort( ( a, b ) => a.Until.CompareTo( b.Until ) );
		return ended.Take( Math.Max( 0, most ) ).ToList();
	}

	/// <summary>
	/// Checks the whole graph: `player` exists, every parent, membership and group a temporary rank goes back to names a
	/// group, and no group inherits itself. Returns null when valid, else the first problem in plain words.
	/// </summary>
	public string Validate()
	{
		_ancestors = null;
		if ( !_groups.ContainsKey( PlayerGroup ) ) return $"The '{PlayerGroup}' group is missing.";
		foreach ( var group in _groups.Values )
			foreach ( var parent in group.Parents() )
				if ( !_groups.ContainsKey( parent ) ) return $"Group '{group.Id}' inherits '{parent}', which doesn't exist.";
		foreach ( var user in _users.Values )
		{
			foreach ( var groupId in user.Groups() )
				if ( !_groups.ContainsKey( groupId ) ) return $"Player {user.SteamId} is in '{groupId}', which doesn't exist.";
			foreach ( var groupId in user.Restore() )
				if ( !_groups.ContainsKey( groupId ) ) return $"Player {user.SteamId} goes back to '{groupId}', which doesn't exist.";
		}

		var ancestors = new Dictionary<string, List<string>>();
		foreach ( var group in _groups.Values )
		{
			var walked = Walk( group.Id );
			if ( walked is null ) return $"Group '{group.Id}' inherits itself through its parents.";
			ancestors[group.Id] = walked;
		}

		_ancestors = ancestors;
		var changes = Changes();
		if ( _validated && (changes != _validatedChanges || _reshapes != _validatedReshapes) ) Revision++;
		_validated = true;
		_validatedChanges = changes;
		_validatedReshapes = _reshapes;
		return null;
	}

	/// <summary>A group and everything it inherits (a copy). Throws before <see cref="Validate"/> has succeeded or for an unknown group.</summary>
	public List<string> Ancestors( string groupId )
	{
		if ( _ancestors is null ) throw new Exception( "Validate the ranks first." );
		if ( groupId is null || !_ancestors.ContainsKey( groupId ) ) throw new Exception( $"There is no group '{groupId}'." );
		return _ancestors[groupId].ToList();
	}

	// Every edit inside a group or player adds to this; adding or removing one counts in _reshapes
	long Changes()
	{
		long changes = 0;
		foreach ( var group in _groups.Values ) changes += group.Changes;
		foreach ( var user in _users.Values ) changes += user.Changes;
		return changes;
	}

	// The group and everything it inherits, breadth first with an explicit queue; null when the group reaches itself
	List<string> Walk( string start )
	{
		var seen = new HashSet<string> { start };
		var queue = new List<string> { start };
		for ( var next = 0; next < queue.Count && next < MaximumGroups; next++ )
		{
			foreach ( var parent in _groups[queue[next]].Parents() )
			{
				if ( parent == start ) return null;
				if ( seen.Add( parent ) ) queue.Add( parent );
			}
		}

		return queue;
	}
}

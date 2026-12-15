/// <summary>
/// A player's stored rank data: the groups they belong to (everyone is also in `player`) and direct entries. The groups
/// can be temporary: at <see cref="Until"/> they become the groups held before (<see cref="Restore"/>).
/// </summary>
public sealed class SuperuserRankUser
{
	public const int MaximumGroups = 16;

	public string SteamId { get; private set; }
	public SuperuserPermissionEntries Permissions { get; private set; }

	/// <summary>When the groups stop being theirs (UTC Unix seconds); 0 when they hold them for good.</summary>
	public long Until { get; private set; }

	List<string> _groups = new List<string>();
	List<string> _restore = new List<string>();

	/// <summary>How many times the groups or entries changed (for <see cref="SuperuserRanks.Revision"/>).</summary>
	public int Changes => _joins + Permissions.Changes;

	int _joins;

	public SuperuserRankUser( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
		Permissions = new SuperuserPermissionEntries();
	}

	public SuperuserRankUser Join( string groupId )
	{
		if ( !SuperuserKey.IsValid( groupId ) || groupId == SuperuserGroup.OwnerId ) throw new Exception( $"Can't join group '{groupId}'." );
		if ( _groups.Contains( groupId ) ) return this;
		if ( _groups.Count >= MaximumGroups ) throw new Exception( $"A player can be in at most {MaximumGroups} groups." );
		_groups.Add( groupId );
		_joins++;
		return this;
	}

	public void Leave( string groupId )
	{
		if ( _groups.Remove( groupId ) ) _joins++;
	}

	/// <summary>The assigned groups, without the implicit `player` (a copy).</summary>
	public List<string> Groups() => _groups.ToList();

	/// <summary>Whether the groups are temporary (they end at <see cref="Until"/>).</summary>
	public bool IsTemporary => Until > 0;

	/// <summary>The groups they go back to at <see cref="Until"/> (a copy; empty when none, or when not temporary).</summary>
	public List<string> Restore() => _restore is null ? new List<string>() : _restore.ToList();

	/// <summary>
	/// The groups a new temporary rank for this player goes back to: the ones they hold now, or, when their rank is
	/// already temporary, the ones that one goes back to (a temporary rank is never the one to return to). Empty for null.
	/// </summary>
	public static List<string> ReturnTo( SuperuserRankUser user )
	{
		if ( user is null ) return new List<string>();
		return user.IsTemporary ? user.Restore() : user.Groups();
	}

	/// <summary>The groups are theirs until <c>until</c>, then <c>restore</c> again. Throws on a bad time or group list.</summary>
	public SuperuserRankUser Temporary( long until, List<string> restore )
	{
		if ( until <= 0 || until > SuperuserUtc.MaximumSeconds ) throw new Exception( "A temporary rank needs an end time." );
		if ( restore is null || restore.Count > MaximumGroups ) throw new Exception( $"A temporary rank goes back to at most {MaximumGroups} groups." );
		var groups = new List<string>();
		foreach ( var groupId in restore )
		{
			if ( !SuperuserKey.IsValid( groupId ) || groupId == SuperuserGroup.OwnerId ) throw new Exception( $"Can't go back to group '{groupId}'." );
			if ( !groups.Contains( groupId ) ) groups.Add( groupId );
		}

		if ( Until == until && _restore is not null && _restore.SequenceEqual( groups ) ) return this;
		Until = until;
		_restore = groups;
		_joins++;
		return this;
	}

	/// <summary>The groups are theirs for good (no end, nothing to go back to).</summary>
	public void Permanent()
	{
		// _restore is null on users loaded before a hotload added it
		if ( Until == 0 && (_restore is null || _restore.Count == 0) ) return;
		Until = 0;
		_restore = new List<string>();
		_joins++;
	}
}

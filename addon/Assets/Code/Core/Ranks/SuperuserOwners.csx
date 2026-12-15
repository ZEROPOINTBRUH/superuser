/// <summary>
/// The Steam IDs with owner authority: every known permission, immunity 100. Read from superuser/owners.json; the host
/// of a listen server is added at runtime. The last owner can't be removed.
/// </summary>
public sealed class SuperuserOwners
{
	public const int MaximumOwners = 128;
	public const int OwnerImmunity = 100;

	HashSet<string> _ids = new HashSet<string>();

	public int Count => _ids.Count;

	public bool Contains( string steamId ) => steamId is not null && _ids.Contains( steamId );

	public void Add( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		if ( !_ids.Contains( steamId ) && _ids.Count >= MaximumOwners ) throw new Exception( $"At most {MaximumOwners} owners." );
		_ids.Add( steamId );
	}

	/// <summary>Removes an owner; refuses to remove the last one (recovery is by editing owners.json on the host).</summary>
	public void Remove( string steamId )
	{
		if ( _ids.Contains( steamId ) && _ids.Count == 1 ) throw new Exception( "The last owner can't be removed." );
		_ids.Remove( steamId );
	}

	/// <summary>The owners in ordinal order (a copy).</summary>
	public List<string> Ids()
	{
		var ids = _ids.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return ids;
	}
}

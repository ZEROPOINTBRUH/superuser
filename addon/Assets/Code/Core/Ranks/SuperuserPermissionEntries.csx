/// <summary>Exact permission keys set to allow or deny on one group or player. Keys are matched exactly: no wildcards.</summary>
public sealed class SuperuserPermissionEntries
{
	public const int MaximumEntries = 256;

	Dictionary<string, SuperuserPermissionEffect> _entries = new Dictionary<string, SuperuserPermissionEffect>();

	public int Count => _entries.Count;

	/// <summary>How many times an entry was set (for <see cref="SuperuserRanks.Revision"/>).</summary>
	public int Changes { get; private set; }

	/// <summary>Sets a key's effect; Unset removes the entry. Throws on a malformed key or past the entry limit.</summary>
	public void Set( string permission, SuperuserPermissionEffect effect )
	{
		if ( !SuperuserKey.IsValid( permission ) ) throw new Exception( $"Permission '{permission}' must be a lowercase key." );
		Changes++;
		if ( effect == SuperuserPermissionEffect.Unset )
		{
			_entries.Remove( permission );
			return;
		}

		if ( !_entries.ContainsKey( permission ) && _entries.Count >= MaximumEntries )
			throw new Exception( $"More than {MaximumEntries} permission entries." );
		_entries[permission] = effect;
	}

	public SuperuserPermissionEffect Effect( string permission )
		=> _entries.ContainsKey( permission ) ? _entries[permission] : SuperuserPermissionEffect.Unset;

	/// <summary>The keys with an entry, in the order they were set (a copy; sorting is left to displays, it is costly in scripts).</summary>
	public List<string> Keys() => _entries.Keys.ToList();
}

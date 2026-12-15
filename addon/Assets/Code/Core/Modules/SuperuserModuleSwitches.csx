/// <summary>Which modules an owner turned on or off (superuser/modules.json), and what happens to modules seen for the first time.</summary>
public sealed class SuperuserModuleSwitches
{
	public const int MaximumModules = 256;

	Dictionary<string, bool> _enabled = new Dictionary<string, bool>();

	/// <summary>A module seen for the first time starts on (true, the default) or waits for an owner (false).</summary>
	public bool EnableNewModules { get; set; } = true;

	/// <summary>Whether the module should run; a module never switched follows <see cref="EnableNewModules"/>.</summary>
	public bool IsEnabled( string id ) => _enabled.ContainsKey( id ) ? _enabled[id] : EnableNewModules;

	public bool IsKnown( string id ) => _enabled.ContainsKey( id );

	/// <summary>Records a module's switch; throws past the limit or on a malformed id.</summary>
	public void Set( string id, bool enabled )
	{
		if ( !SuperuserKey.IsValid( id ) ) throw new Exception( $"Module id '{id}' must be a lowercase key." );
		if ( !_enabled.ContainsKey( id ) && _enabled.Count >= MaximumModules ) throw new Exception( $"At most {MaximumModules} modules." );
		_enabled[id] = enabled;
	}

	/// <summary>Every switched module id, in ordinal order.</summary>
	public List<string> Ids()
	{
		var ids = _enabled.Keys.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return ids;
	}
}

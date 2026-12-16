/// <summary>Keep the host's spelling for removals. A rule covering many assets may only be removed as a rule.</summary>
public sealed class SuperuserPropBlocks
{
	string _kind;
	Dictionary<string, string> _stored = new Dictionary<string, string>();
	List<string> _rules = new List<string>();
	public List<string> Entries { get; private set; } = new List<string>();

	public SuperuserPropBlocks( string kind ) { _kind = kind; }

	public void Read( string value )
	{
		Entries.Clear();
		_stored.Clear();
		_rules = SuperuserPropProtectionBlocklist.Parse( value );
		foreach ( var part in value.Split( ',', ';', '\n' ) )
		{
			var entry = part.Trim();
			if ( entry == "" ) continue;
			Entries.Add( entry );
			_stored[Identity( entry )] = entry;
		}
	}

	public string Identity( string key )
	{
		if ( _kind == "tools" ) return SuperuserPropProtectionBlocklist.ToolKey( key );
		return SuperuserPropProtectionBlocklist.Path( key );
	}

	public string Stored( string key )
	{
		if ( _stored.Count == 0 ) return "";
		var id = Identity( key );
		return _stored.ContainsKey( id ) ? _stored[id] : "";
	}

	public bool Covered( string key )
	{
		if ( _kind == "tools" ) return false;
		return _kind == "entities" ? SuperuserPropProtectionBlocklist.BlocksPrefab( _rules, key ) : SuperuserPropProtectionBlocklist.Blocks( _rules, key );
	}
}

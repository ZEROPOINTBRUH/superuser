/// <summary>
/// Who is frozen or jailed, saved in the module file playercommands.held so holds outlast a module restart, a script
/// reload and a server restart: {"version":1,"map":"facepunch.flatgrass","held":[{"id":"7656…","mode":"b","at":[…]}]}.
/// The map tells whether the saved positions still mean anything (after a map change they don't).
/// </summary>
public sealed class SuperuserPlayerCommandsHolds
{
	public const int Version = 1;
	public const int MaximumHolds = 128;
	public const int MaximumMapLength = 128;

	public string Map { get; private set; }

	List<SuperuserPlayerCommandsHoldRecord> _records = new List<SuperuserPlayerCommandsHoldRecord>();

	public SuperuserPlayerCommandsHolds( string map )
	{
		if ( map is null || map.Length > MaximumMapLength ) throw new Exception( $"The map name is at most {MaximumMapLength} characters." );
		Map = map;
	}

	public int Count => _records.Count;

	/// <summary>Every saved hold, in the order added (a copy).</summary>
	public List<SuperuserPlayerCommandsHoldRecord> All() => _records.ToList();

	/// <summary>Adds a hold; throws when the player is already in or the list is full.</summary>
	public void Add( SuperuserPlayerCommandsHoldRecord record )
	{
		if ( _records.Count >= MaximumHolds ) throw new Exception( $"At most {MaximumHolds} players can be held." );
		foreach ( var other in _records )
			if ( other.SteamId == record.SteamId ) throw new Exception( $"{record.SteamId} is held twice." );
		_records.Add( record );
	}

	public JsonObject Write()
	{
		var data = new JsonObject();
		data["version"] = JsonValue.Create( Version );
		data["map"] = JsonValue.Create( Map );
		var held = new JsonArray();
		foreach ( var record in _records ) held.Add( record.Write() );
		data["held"] = held;
		return data;
	}

	/// <summary>Reads saved holds; throws on anything malformed and on a version this code doesn't know.</summary>
	public static SuperuserPlayerCommandsHolds Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "version,map,held", "holds" );
		var version = SuperuserJson.Long( data, "version", "holds" );
		if ( version != Version ) throw new Exception( $"holds: version {version} isn't one this Superuser reads ({Version})." );
		var holds = new SuperuserPlayerCommandsHolds( SuperuserJson.Text( data, "map", MaximumMapLength, "holds" ) );
		var held = SuperuserJson.Array( data, "held", MaximumHolds, "holds" );
		for ( var i = 0; i < held.Count; i++ )
			holds.Add( SuperuserPlayerCommandsHoldRecord.Read( SuperuserJson.Item( held, i, "holds" ), $"holds: item {i + 1}" ) );
		return holds;
	}
}

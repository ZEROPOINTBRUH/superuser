/// <summary>
/// One saved hold: a player's Steam ID, how they are held ("f" frozen, "j" jailed, "b" both) and nine positions in
/// tenths of a unit: the freeze spot, the cell's floor and where they stood before the jail (x, y, z each). No
/// positions means the hold isn't placed yet (it came from another map): the player is held where they are next seen.
/// </summary>
public sealed class SuperuserPlayerCommandsHoldRecord
{
	public const int Values = 9;

	/// <summary>The farthest a saved position may be from the origin, in tenths of a unit (a million units).</summary>
	public const long Reach = 10000000;

	public string SteamId { get; private set; }
	public string Mode { get; private set; }

	List<long> _tenths;

	/// <summary>Throws when the Steam ID, the mode or a position isn't valid.</summary>
	public SuperuserPlayerCommandsHoldRecord( string steamId, string mode, List<long> tenths )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a Steam ID." );
		if ( mode != "f" && mode != "j" && mode != "b" ) throw new Exception( $"'{mode}' isn't a hold (f, j or b)." );
		if ( tenths is null || (tenths.Count != Values && tenths.Count != 0) ) throw new Exception( $"A hold needs {Values} position values, or none." );
		foreach ( var value in tenths )
			if ( value > Reach || value < -Reach ) throw new Exception( "A held position is out of reach." );
		SteamId = steamId;
		Mode = mode;
		_tenths = tenths.ToList();
	}

	public bool Frozen => Mode == "f" || Mode == "b";
	public bool Jailed => Mode == "j" || Mode == "b";

	/// <summary>Whether the positions are known; false for a hold carried over from another map.</summary>
	public bool Placed => _tenths.Count == Values;

	/// <summary>Position value <c>index</c> (0-8) in tenths of a unit.</summary>
	public long Tenths( int index ) => _tenths[index];

	public JsonObject Write()
	{
		var data = new JsonObject();
		data["id"] = JsonValue.Create( SteamId );
		data["mode"] = JsonValue.Create( Mode );
		var at = new JsonArray();
		foreach ( var value in _tenths ) at.Add( JsonValue.Create( value ) );
		data["at"] = at;
		return data;
	}

	/// <summary>Reads a saved hold; throws on anything malformed.</summary>
	public static SuperuserPlayerCommandsHoldRecord Read( JsonObject data, string where )
	{
		SuperuserJson.Fields( data, "id,mode,at", where );
		var at = SuperuserJson.Array( data, "at", Values, where );
		var tenths = new List<long>();
		for ( var i = 0; i < at.Count; i++ )
		{
			if ( at[i] is not JsonValue ) throw new Exception( $"{where}: position {i + 1} must be a whole number." );
			try
			{
				tenths.Add( at[i].GetValue<long>() );
			}
			catch ( Exception )
			{
				throw new Exception( $"{where}: position {i + 1} must be a whole number." );
			}
		}

		return new SuperuserPlayerCommandsHoldRecord( SuperuserJson.Text( data, "id", 20, where ), SuperuserJson.Text( data, "mode", 1, where ), tenths );
	}
}

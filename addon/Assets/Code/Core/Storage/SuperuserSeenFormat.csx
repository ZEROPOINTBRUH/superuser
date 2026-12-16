/// <summary>
/// The seen players file's data (kind "players", schema 2, superuser/players.a.json and .b.json):
/// {"players":[{"id","name","names":[…],"first","last","sessions","playtime","addresses":[…],"addressTimes":[…]}]},
/// names and addresses newest first. Schema 1 files (without "addressTimes") still read and inherit "last". A session
/// under way is saved as ended at the save (its playtime so far counted).
/// </summary>
public static class SuperuserSeenFormat
{
	public const string Kind = "players";
	public const int Schema = 2;

	const string Schema1Fields = "id,name,names,first,last,sessions,playtime,addresses";
	const string Schema2Fields = "id,name,names,first,last,sessions,playtime,addresses,addressTimes";
	public static JsonObject Write( SuperuserSeenBook book, long now )
	{
		var players = new JsonArray();
		foreach ( var player in book.All() ) players.Add( WritePlayer( player, now ) );

		var data = new JsonObject();
		data["players"] = players;
		return data;
	}

	/// <summary>Snapshots a session without ending it or adding its time to the live record twice.</summary>
	public static JsonObject WritePlayer( SuperuserSeenPlayer player, long now )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( player.SteamId );
		json["name"] = JsonValue.Create( player.Name );
		json["names"] = SuperuserJson.TextArray( player.Names() );
		json["first"] = JsonValue.Create( player.First );
		json["last"] = JsonValue.Create( player.Last );
		json["sessions"] = JsonValue.Create( (long)player.Sessions );
		json["playtime"] = JsonValue.Create( player.Playtime + (player.Since > 0 && now > player.Since ? now - player.Since : 0) );
		json["addresses"] = SuperuserJson.TextArray( player.Addresses() );
		json["addressTimes"] = LongArray( player.AddressTimes() );
		return json;
	}

	public static SuperuserSeenBook Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "players", "players" );
		var book = new SuperuserSeenBook();
		var players = SuperuserJson.Array( data, "players", SuperuserSeenBook.MaximumPlayers, "players" );
		for ( var i = 0; i < players.Count; i++ ) book.Add( ReadPlayer( SuperuserJson.Item( players, i, $"player {i + 1}" ), $"player {i + 1}" ) );
		return book;
	}

	/// <summary>Reads a player snapshot, accepting older records without per-address timestamps.</summary>
	public static SuperuserSeenPlayer ReadPlayer( JsonObject json, string where )
	{
		var hasTimes = json.ContainsKey( "addressTimes" );
		SuperuserJson.Fields( json, hasTimes ? Schema2Fields : Schema1Fields, where );
		var sessions = SuperuserJson.Long( json, "sessions", where );
		if ( sessions < 0 || sessions > int.MaxValue ) throw new Exception( $"{where}: 'sessions' is out of range." );
		var player = new SuperuserSeenPlayer( SuperuserJson.Text( json, "id", 20, where ),
			SuperuserJson.Text( json, "name", SuperuserSeenPlayer.MaximumNameLength, where ), SuperuserJson.Long( json, "first", where ),
			SuperuserJson.Long( json, "last", where ), (int)sessions, SuperuserJson.Long( json, "playtime", where ) );
		var names = SuperuserJson.Texts( json, "names", SuperuserSeenPlayer.KeptNames, SuperuserSeenPlayer.MaximumNameLength, where );
		var addresses = SuperuserJson.Texts( json, "addresses", SuperuserSeenPlayer.KeptAddresses, SuperuserSeenPlayer.MaximumAddressLength, where );
		List<long> times = null;
		if ( hasTimes )
		{
			times = SuperuserJson.Longs( json, "addressTimes", SuperuserSeenPlayer.KeptAddresses, where );
			if ( times.Count != addresses.Count ) throw new Exception( $"{where}: 'addressTimes' must match 'addresses'." );
		}

		player.Restore( names, addresses, times );
		return player;
	}

	static JsonArray LongArray( List<long> values )
	{
		var array = new JsonArray();
		for ( var i = 0; i < values.Count && i < SuperuserSeenPlayer.KeptAddresses; i++ ) array.Add( JsonValue.Create( values[i] ) );
		return array;
	}
}

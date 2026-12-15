/// <summary>
/// Strikes per player (Steam ID): each flag adds its check's strikes, and they wear off by one every
/// <c>decayMinutes</c> (0: never) so an old slip doesn't count forever. Times are UTC Unix seconds, so strikes keep
/// wearing off while the server is down and survive a restart (saved as
/// {"kind":"canticheat-strikes","schema":1,"players":[{"id","points","at"},…]}). At most <see cref="MostPlayers"/>
/// players; the one with the fewest strikes makes room.
/// </summary>
public sealed class CAnticheatStrikes
{
	public const int MostPlayers = 4096;
	public const string Kind = "canticheat-strikes";
	public const int Schema = 1;
	const int MostText = MostPlayers * 96;

	Dictionary<string, double> _points = new Dictionary<string, double>();
	Dictionary<string, double> _at = new Dictionary<string, double>();

	/// <summary>Goes up on every change (the saver writes when it moved).</summary>
	public int Version { get; private set; }

	/// <summary>The player's strikes at <paramref name="now"/>, after decay.</summary>
	public double Current( string steamId, double now, double decayMinutes )
	{
		if ( steamId is null || !_points.ContainsKey( steamId ) ) return 0;
		var points = _points[steamId];
		if ( decayMinutes <= 0 ) return points;
		var worn = Math.Max( 0.0, now - _at[steamId] ) / (decayMinutes * 60.0);
		return Math.Max( 0.0, points - worn );
	}

	/// <summary>Adds strikes (after decaying the old ones) and returns the new total.</summary>
	public double Add( string steamId, double points, double now, double decayMinutes )
	{
		if ( steamId is null ) return 0;
		var total = Current( steamId, now, decayMinutes ) + Math.Max( 0.0, points );
		if ( !_points.ContainsKey( steamId ) && _points.Count >= MostPlayers ) DropLeast( now, decayMinutes );
		_points[steamId] = total;
		_at[steamId] = now;
		Version++;
		return total;
	}

	/// <summary>Clears a player's strikes.</summary>
	public void Forgive( string steamId )
	{
		if ( steamId is null || !_points.ContainsKey( steamId ) ) return;
		_points.Remove( steamId );
		_at.Remove( steamId );
		Version++;
	}

	public int Count => _points.Count;

	void DropLeast( double now, double decayMinutes )
	{
		string least = null;
		var lowest = double.MaxValue;
		foreach ( var id in _points.Keys )
		{
			var points = Current( id, now, decayMinutes );
			if ( points >= lowest ) continue;
			lowest = points;
			least = id;
		}

		if ( least is not null ) Forgive( least );
	}

	/// <summary>The saved form at <paramref name="now"/>: only players with strikes left after decay, as they stand now.</summary>
	public string Write( double now, double decayMinutes )
	{
		var players = new JsonArray();
		foreach ( var id in _points.Keys )
		{
			var points = Current( id, now, decayMinutes );
			if ( points <= 0 ) continue;
			var row = new JsonObject();
			row["id"] = JsonValue.Create( id );
			row["points"] = JsonValue.Create( Math.Round( points * 1000.0 ) / 1000.0 );
			row["at"] = JsonValue.Create( Math.Round( now ) );
			players.Add( row );
		}

		var root = new JsonObject();
		root["kind"] = JsonValue.Create( Kind );
		root["schema"] = JsonValue.Create( Schema );
		root["players"] = players;
		return root.ToJsonString();
	}

	/// <summary>Reads saved strikes; throws (keeping nothing) when the text isn't strikes this version can read.</summary>
	public static CAnticheatStrikes Read( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MostText ) throw new Exception( "The strikes file is empty or too large." );
		var root = JsonNode.Parse( text ) as JsonObject;
		if ( root is null || root["kind"] is null || root["kind"].GetValue<string>() != Kind ) throw new Exception( "This isn't a CAnticheat strikes file." );
		var schema = root["schema"].GetValue<int>();
		if ( schema != Schema ) throw new Exception( $"The strikes file has schema {schema}; this version reads {Schema}." );
		var players = root["players"] as JsonArray;
		if ( players is null || players.Count > MostPlayers ) throw new Exception( "The strikes list is missing or too long." );
		var strikes = new CAnticheatStrikes();
		for ( int i = 0; i < players.Count; i++ )
		{
			var row = players[i] as JsonObject;
			if ( row is null ) throw new Exception( $"Strikes entry {i + 1} isn't an object." );
			var id = row["id"].GetValue<string>();
			var points = row["points"].GetValue<double>();
			if ( !SuperuserSteamId.IsDigits( id ) || id.Length > 20 || points < 0 || points > 1000000 ) throw new Exception( $"Strikes entry {i + 1} is out of range." );
			strikes._points[id] = points;
			strikes._at[id] = row["at"].GetValue<double>();
		}

		return strikes;
	}
}

/// <summary>
/// The highest playtime threshold (minutes) sPromote already acted on for each player, so a player a staff member moved
/// down is never promoted again by a rule they already passed. Saved as {"schema":1,"players":[{"id","minutes"}]}.
/// Engine-free.
/// </summary>
public sealed class SuperuserSPromoteApplied
{
	public const int Schema = 1;
	public const int MostPlayers = 4096;
	const int MostIdLength = 32;

	Dictionary<string, long> _minutes = new Dictionary<string, long>();

	public int Count => _minutes.Count;

	/// <summary>Bumped on every change: saved when it moved.</summary>
	public int Version { get; private set; }

	/// <summary>The threshold already acted on for a player; -1 for none.</summary>
	public long Of( string steamId ) => steamId is not null && _minutes.ContainsKey( steamId ) ? _minutes[steamId] : -1L;

	/// <summary>Remembers a threshold as acted on (only ever raised); false when the book is full.</summary>
	public bool Mark( string steamId, long minutes )
	{
		if ( Of( steamId ) >= minutes ) return true;
		if ( !_minutes.ContainsKey( steamId ) && _minutes.Count >= MostPlayers ) return false;
		_minutes[steamId] = minutes;
		Version++;
		return true;
	}

	public string Write()
	{
		var players = new JsonArray();
		foreach ( var id in _minutes.Keys )
		{
			var player = new JsonObject();
			player["id"] = JsonValue.Create( id );
			player["minutes"] = JsonValue.Create( _minutes[id] );
			players.Add( player );
		}

		var root = new JsonObject();
		root["schema"] = JsonValue.Create( Schema );
		root["players"] = players;
		return root.ToJsonString();
	}

	public static SuperuserSPromoteApplied Read( string text )
	{
		var where = "sPromote promotions";
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, "schema,players", where );
		if ( SuperuserJson.Long( root, "schema", where ) != (long)Schema ) throw new Exception( $"{where}: unknown schema." );
		var applied = new SuperuserSPromoteApplied();
		var list = SuperuserJson.Array( root, "players", MostPlayers, where );
		for ( var i = 0; i < list.Count; i++ )
		{
			var item = SuperuserJson.Item( list, i, where );
			applied.Mark( SuperuserJson.Text( item, "id", MostIdLength, where ), SuperuserJson.Long( item, "minutes", where ) );
		}

		applied.Version = 0;
		return applied;
	}
}

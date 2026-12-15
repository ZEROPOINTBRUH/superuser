/// <summary>
/// The warnings players haven't seen yet, by Steam ID, oldest first: a warning is added when given and removed once the
/// player's machine confirms it showed it, so a player warned while offline (or who left before it arrived) sees it
/// when they next join. Kept as {"players":[{"steamId","records":[…],"times":[…]}]} (Superuser's file warnings.inbox),
/// sized to fit one module file (<see cref="SuperuserModuleData.MaximumLength"/>): at most
/// <see cref="MaximumPerPlayer"/> a player, <see cref="MaximumPlayers"/> players and <see cref="MaximumTotal"/> warnings
/// (the oldest dropped first), each kept <see cref="MaximumAgeDays"/> days at most (a player who never comes back).
/// </summary>
public sealed class SuperuserWarningInbox
{
	public const int MaximumPlayers = 4000;
	public const int MaximumPerPlayer = 16;
	public const int MaximumTotal = 5000;
	public const int MaximumAgeDays = 90;
	const long Day = 86400;
	// The age check walks every player at most this often (seconds)
	const long ExpireEvery = 3600;
	const string Where = "warnings.inbox";

	// Players in the order they were added (for the file); their warnings and when each was added (UTC Unix seconds)
	List<string> _players = new List<string>();
	Dictionary<string, List<string>> _records = new Dictionary<string, List<string>>();
	Dictionary<string, List<long>> _times = new Dictionary<string, List<long>>();
	long _expiredAt;

	/// <summary>Goes up on every change (to tell whether it needs saving).</summary>
	public int Version { get; private set; }

	/// <summary>Players with warnings waiting.</summary>
	public int Count => _players.Count;

	/// <summary>Warnings waiting, all players together.</summary>
	public int Total { get; private set; }

	/// <summary>The warning ids waiting for a player, oldest first (a copy; empty for none).</summary>
	public List<string> For( string steamId )
	{
		return steamId is not null && _records.ContainsKey( steamId ) ? _records[steamId].ToList() : new List<string>();
	}

	/// <summary>
	/// Adds a warning given at <c>now</c> for a player, after dropping what is too old; when full, the oldest waiting
	/// warning (or, for a new player when every player place is taken, the player with the oldest) makes room. False
	/// when it was already there or the ids are malformed.
	/// </summary>
	public bool Add( string steamId, string recordId, long now )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) || !SuperuserModerationRecord.IsId( recordId ) ) return false;
		Expire( now );
		var known = _records.ContainsKey( steamId );
		if ( known && _records[steamId].Contains( recordId ) ) return false;
		if ( known && _records[steamId].Count >= MaximumPerPlayer ) RemoveAt( steamId, 0 );
		else if ( Total >= MaximumTotal ) DropOldest( steamId, false );
		if ( !_records.ContainsKey( steamId ) && _players.Count >= MaximumPlayers ) DropOldest( "", true );
		if ( !_records.ContainsKey( steamId ) )
		{
			_players.Add( steamId );
			_records[steamId] = new List<string>();
			_times[steamId] = new List<long>();
		}

		_records[steamId].Add( recordId );
		_times[steamId].Add( now );
		Total++;
		Version++;
		return true;
	}

	/// <summary>Drops warnings added more than <see cref="MaximumAgeDays"/> before <c>now</c> (checked hourly); true when any went.</summary>
	public bool Expire( long now )
	{
		// Also skips older times, as when the file is read back in its own order
		if ( now < _expiredAt + ExpireEvery ) return false;
		_expiredAt = now;
		var oldest = now - MaximumAgeDays * Day;
		var removed = false;
		foreach ( var steamId in _players.ToList() )
			while ( _times.ContainsKey( steamId ) && _times[steamId][0] < oldest )
			{
				RemoveAt( steamId, 0 );
				removed = true;
			}

		return removed;
	}

	/// <summary>Removes these warnings of a player; true when any was there.</summary>
	public bool Remove( string steamId, List<string> recordIds )
	{
		if ( steamId is null || recordIds is null ) return false;
		var removed = false;
		foreach ( var id in recordIds )
		{
			if ( !_records.ContainsKey( steamId ) ) break;
			var at = _records[steamId].IndexOf( id );
			if ( at < 0 ) continue;
			RemoveAt( steamId, at );
			removed = true;
		}

		return removed;
	}

	// The oldest warning of every player but `keep` ("" for none) goes, or with `player` all of that player's
	void DropOldest( string keep, bool player )
	{
		string found = null;
		foreach ( var steamId in _players )
			if ( steamId != keep && (found is null || _times[steamId][0] < _times[found][0]) ) found = steamId;
		found ??= _records.ContainsKey( keep ) ? keep : null;
		if ( found is null ) return;
		if ( !player )
		{
			RemoveAt( found, 0 );
			return;
		}

		while ( _records.ContainsKey( found ) ) RemoveAt( found, 0 );
	}

	// A player left with none goes
	void RemoveAt( string steamId, int at )
	{
		_records[steamId].RemoveAt( at );
		_times[steamId].RemoveAt( at );
		Total--;
		Version++;
		if ( _records[steamId].Count > 0 ) return;
		_players.Remove( steamId );
		_records.Remove( steamId );
		_times.Remove( steamId );
	}

	public JsonObject Write()
	{
		var players = new JsonArray();
		foreach ( var steamId in _players )
		{
			var player = new JsonObject();
			player["steamId"] = JsonValue.Create( steamId );
			player["records"] = SuperuserJson.TextArray( _records[steamId] );
			var times = new JsonArray();
			foreach ( var time in _times[steamId] ) times.Add( JsonValue.Create( time ) );
			player["times"] = times;
			players.Add( player );
		}

		var json = new JsonObject();
		json["players"] = players;
		return json;
	}

	/// <summary>Reads the file's object; throws naming the bad field.</summary>
	public static SuperuserWarningInbox Read( JsonObject json )
	{
		var where = Where;
		SuperuserJson.Fields( json, "players", where );
		var inbox = new SuperuserWarningInbox();
		var players = SuperuserJson.Array( json, "players", MaximumPlayers, where );
		for ( var i = 0; i < players.Count; i++ )
		{
			var at = $"{where} player {i + 1}";
			var player = SuperuserJson.Item( players, i, at );
			SuperuserJson.Fields( player, "steamId,records,times", at );
			var steamId = SuperuserJson.Text( player, "steamId", SuperuserKey.MaximumLength, at );
			var ids = SuperuserJson.Texts( player, "records", MaximumPerPlayer, SuperuserModerationRecord.MaximumIdLength, at );
			var times = SuperuserJson.Longs( player, "times", MaximumPerPlayer, at );
			if ( times.Count != ids.Count ) throw new Exception( $"{at}: 'times' must have one time per record." );
			for ( var r = 0; r < ids.Count; r++ )
			{
				var time = times[r];
				if ( inbox.Total >= MaximumTotal || time <= 0 || time > SuperuserUtc.MaximumSeconds || !inbox.Add( steamId, ids[r], time ) )
					throw new Exception( $"{at}: '{ids[r]}' is malformed, listed twice or over the limits." );
			}
		}

		inbox.Version = 0;
		return inbox;
	}
}

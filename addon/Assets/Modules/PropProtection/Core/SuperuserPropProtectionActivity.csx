/// <summary>Successful spawns survive the prop itself. Keep one minute by owner and fifteen minutes of anonymous totals, in UTC seconds.</summary>
public sealed class SuperuserPropProtectionActivity
{
	const int Minute = 60;
	const int History = 15 * Minute;
	const int MaximumOwnersPerSecond = 256;
	long[] _times = new long[History];
	int[] _spawns = new int[History];
	int[] _removed = new int[History];
	long[] _seconds = new long[Minute];
	Dictionary<string, int>[] _owners = new Dictionary<string, int>[Minute];

	/// <summary>One successful post-spawn batch, excluding blocked and refused objects.</summary>
	public void Spawned( long now, string owner, int count )
	{
		var slot = Second( now );
		_spawns[slot] += count;
		var index = (int)(now % Minute);
		var owners = _owners[index];
		if ( owners is null )
		{
			owners = new Dictionary<string, int>();
			_owners[index] = owners;
		}
		if ( _seconds[index] != now )
		{
			owners.Clear();
			_seconds[index] = now;
		}
		if ( owners.ContainsKey( owner ) ) owners[owner] += count;
		else if ( owners.Count < MaximumOwnersPerSecond ) owners[owner] = count;
	}

	/// <summary>Objects actually destroyed by a cleanup, not merely disowned or forgotten.</summary>
	public void Removed( long now, int count )
	{
		var slot = Second( now );
		_removed[slot] += count;
	}

	int Second( long now )
	{
		var slot = (int)(now % History);
		if ( _times[slot] != now )
		{
			_times[slot] = now;
			_spawns[slot] = 0;
			_removed[slot] = 0;
		}
		return slot;
	}

	/// <summary>Totals for the current second and the previous 59, including owners with no objects left.</summary>
	public void Recent( long now, Dictionary<string, int> into )
	{
		into.Clear();
		for ( var i = 0; i < Minute; i++ )
		{
			var owners = _owners[i];
			if ( owners is null || _seconds[i] <= now - Minute || _seconds[i] > now ) continue;
			foreach ( var id in owners.Keys ) into[id] = (into.ContainsKey( id ) ? into[id] : 0) + owners[id];
		}
	}

	// Invalidate the buckets, not the per-owner rate counters. Even another spawn in
	// this same second must start a fresh bucket.
	public void PurgeEvents()
	{
		for ( int i = 0; i < History; i++ ) _times[i] = -1;
	}

	/// <summary>Newest seconds with activity, with no owner information.</summary>
	public JsonArray Events( long now, int maximum )
	{
		var items = new JsonArray();
		for ( var age = 0; age < History && age <= now && items.Count < maximum; age++ )
		{
			var time = now - age;
			var slot = (int)(time % History);
			if ( _times[slot] != time || (_spawns[slot] == 0 && _removed[slot] == 0) ) continue;
			var item = new JsonObject();
			item["time"] = JsonValue.Create( (int)time );
			item["spawns"] = JsonValue.Create( _spawns[slot] );
			item["removed"] = JsonValue.Create( _removed[slot] );
			items.Add( item );
		}
		return items;
	}
}

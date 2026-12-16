/// <summary>
/// Players who left with props still in the world, and when: their props go once they've been away long enough. A
/// player who comes back is taken off the list.
/// </summary>
public sealed class SuperuserPropProtectionDepartures
{
	public const int MaximumDepartures = 4096;

	Dictionary<string, long> _leftAt = new Dictionary<string, long>();

	public int Count => _leftAt.Count;

	public bool IsAway( string steamId ) => steamId is not null && _leftAt.ContainsKey( steamId );

	/// <summary>Seconds (UTC) the player left at; 0 when they're not away.</summary>
	public long LeftAt( string steamId ) => IsAway( steamId ) ? _leftAt[steamId] : 0;

	/// <summary>Notes a departure. When the list is full the longest away is made due now, so nobody's props stay forever.</summary>
	public void Left( string steamId, long now )
	{
		if ( steamId is null ) return;
		if ( !_leftAt.ContainsKey( steamId ) && _leftAt.Count >= MaximumDepartures )
		{
			var oldest = Oldest();
			if ( oldest is not null ) _leftAt[oldest] = long.MinValue;
		}

		_leftAt[steamId] = now;
	}

	/// <summary>Who is away, at most <c>maximum</c> of them.</summary>
	public void Away( List<string> into, int maximum )
	{
		into.Clear();
		foreach ( var id in _leftAt.Keys )
		{
			if ( into.Count >= maximum ) return;
			into.Add( id );
		}
	}

	public void Returned( string steamId )
	{
		if ( steamId is not null ) _leftAt.Remove( steamId );
	}

	public bool Due( string id, long now, long seconds )
	{
		if ( seconds <= 0 || !IsAway( id ) ) return false;
		var left = _leftAt[id];
		return left == long.MinValue || now - left >= seconds;
	}

	// Keep a removal pending until the last batch so a returning owner can reclaim what remains.
	public string FirstDue( long now, long seconds )
	{
		if ( seconds > 0 )
			foreach ( var id in _leftAt.Keys )
				if ( Due( id, now, seconds ) ) return id;
		return null;
	}

	/// <summary>Those away at least <c>seconds</c> (none when seconds is 0 or less: never clean), taken off the list.</summary>
	public List<string> TakeDue( long now, long seconds )
	{
		var due = new List<string>();
		if ( seconds <= 0 || _leftAt.Count == 0 ) return due;
		foreach ( var id in _leftAt.Keys )
			if ( Due( id, now, seconds ) ) due.Add( id );

		foreach ( var id in due ) _leftAt.Remove( id );
		return due;
	}

	string Oldest()
	{
		string oldest = null;
		var at = long.MaxValue;
		foreach ( var id in _leftAt.Keys )
		{
			if ( _leftAt[id] >= at ) continue;
			at = _leftAt[id];
			oldest = id;
		}

		return oldest;
	}
}

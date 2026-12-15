/// <summary>
/// Counts events per key (a connection and a kind: "7f3c…|spawn") over a sliding window of seconds. Each key keeps at
/// most <see cref="MostHits"/> times (more than any limit a setting allows); at most <see cref="MostKeys"/> keys, the
/// idlest one makes room. Times are seconds on one clock that never goes back.
/// </summary>
public sealed class CAnticheatRate
{
	public const int MostKeys = 1024;
	public const int MostHits = 256;

	Dictionary<string, List<double>> _hits = new Dictionary<string, List<double>>();

	/// <summary>Records one event at <paramref name="now"/> and returns how many fell in the last <paramref name="window"/> seconds, this one included.</summary>
	public int Hit( string key, double now, double window )
	{
		if ( key is null ) return 0;
		if ( !_hits.ContainsKey( key ) )
		{
			if ( _hits.Count >= MostKeys ) DropIdlest();
			_hits[key] = new List<double>();
		}

		var times = _hits[key];
		Trim( times, now, window );
		if ( times.Count >= MostHits ) times.RemoveAt( 0 );
		times.Add( now );
		return times.Count;
	}

	/// <summary>How many events fell in the last <paramref name="window"/> seconds.</summary>
	public int Count( string key, double now, double window )
	{
		if ( key is null || !_hits.ContainsKey( key ) ) return 0;
		var times = _hits[key];
		Trim( times, now, window );
		return times.Count;
	}

	public void Forget( string key )
	{
		if ( key is not null ) _hits.Remove( key );
	}

	static void Trim( List<double> times, double now, double window )
	{
		var old = 0;
		while ( old < times.Count && now - times[old] > window ) old++;
		if ( old > 0 ) times.RemoveRange( 0, old );
	}

	void DropIdlest()
	{
		string idlest = null;
		var oldest = double.MaxValue;
		foreach ( var key in _hits.Keys )
		{
			var times = _hits[key];
			var last = times.Count == 0 ? double.MinValue : times[times.Count - 1];
			if ( last >= oldest ) continue;
			oldest = last;
			idlest = key;
		}

		if ( idlest is not null ) _hits.Remove( idlest );
	}
}

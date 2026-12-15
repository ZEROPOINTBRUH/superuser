/// <summary>
/// Per-connection request budgets: each key holds up to <c>capacity</c> tokens, refilled at <c>perSecond</c>; a request
/// spends its cost or is refused. Keys past <see cref="MaximumKeys"/> make room by dropping idle (full) buckets.
/// </summary>
public sealed class SuperuserRateLimiter
{
	public const int MaximumKeys = 1024;

	double _capacity;
	double _perSecond;
	Dictionary<string, double> _tokens = new Dictionary<string, double>();
	Dictionary<string, double> _times = new Dictionary<string, double>();

	public SuperuserRateLimiter( double capacity, double perSecond )
	{
		if ( !(capacity >= 1) || !(perSecond > 0) ) throw new Exception( "A rate limit needs a capacity of at least 1 and a positive refill." );
		_capacity = capacity;
		_perSecond = perSecond;
	}

	/// <summary>Spends <c>cost</c> tokens of <c>key</c>'s budget at <c>now</c> (seconds, never decreasing); false when it hasn't enough.</summary>
	public bool Allow( string key, double now, double cost )
	{
		if ( key is null ) return false;
		if ( !_tokens.ContainsKey( key ) )
		{
			if ( _tokens.Count >= MaximumKeys && !DropIdle( now ) ) return false;
			_tokens[key] = _capacity;
			_times[key] = now;
		}

		var tokens = Refilled( key, now );
		_times[key] = now;
		if ( tokens < cost )
		{
			_tokens[key] = tokens;
			return false;
		}

		_tokens[key] = tokens - cost;
		return true;
	}

	/// <summary>Whether <c>key</c> could spend <c>cost</c> at <c>now</c>, without spending it.</summary>
	public bool Has( string key, double now, double cost )
	{
		if ( key is null ) return false;
		return !_tokens.ContainsKey( key ) ? _capacity >= cost : Refilled( key, now ) >= cost;
	}

	/// <summary>Forgets a key (the player left).</summary>
	public void Forget( string key )
	{
		if ( key is null ) return;
		_tokens.Remove( key );
		_times.Remove( key );
	}

	double Refilled( string key, double now )
	{
		var elapsed = Math.Max( 0, now - _times[key] );
		return Math.Min( _capacity, _tokens[key] + elapsed * _perSecond );
	}

	bool DropIdle( double now )
	{
		var idle = new List<string>();
		foreach ( var key in _tokens.Keys )
			if ( Refilled( key, now ) >= _capacity ) idle.Add( key );
		foreach ( var key in idle ) Forget( key );
		return idle.Count > 0;
	}
}

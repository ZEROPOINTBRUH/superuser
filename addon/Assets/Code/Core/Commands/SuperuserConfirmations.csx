/// <summary>
/// Commands that ask before they act: the first run remembers what the caller asked for (a key naming it), and the
/// same request again within <see cref="KeptSeconds"/> goes ahead. One pending request per caller; a newer one
/// replaces it.
/// </summary>
public sealed class SuperuserConfirmations
{
	public const long KeptSeconds = 300;
	const int MaximumKept = 32;

	List<string> _callers = new List<string>();
	List<string> _keys = new List<string>();
	List<long> _times = new List<long>();

	/// <summary>Remembers that <c>caller</c> was asked to confirm <c>key</c> at <c>now</c>.</summary>
	public void Ask( string caller, string key, long now )
	{
		Drop( caller );
		if ( _callers.Count >= MaximumKept ) RemoveAt( 0 );
		_callers.Add( caller );
		_keys.Add( key );
		_times.Add( now );
	}

	/// <summary>Whether <c>caller</c> was asked to confirm exactly <c>key</c> within <see cref="KeptSeconds"/>; forgets it either way.</summary>
	public bool Take( string caller, string key, long now )
	{
		var index = _callers.IndexOf( caller );
		if ( index < 0 ) return false;
		var fits = _keys[index] == key && now >= _times[index] && now - _times[index] <= KeptSeconds;
		RemoveAt( index );
		return fits;
	}

	void Drop( string caller )
	{
		var index = _callers.IndexOf( caller );
		if ( index >= 0 ) RemoveAt( index );
	}

	void RemoveAt( int index )
	{
		_callers.RemoveAt( index );
		_keys.RemoveAt( index );
		_times.RemoveAt( index );
	}
}

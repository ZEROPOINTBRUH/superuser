/// <summary>
/// Rate limits automatic flag screenshots: at most one per player within their cooldown, and at most
/// <see cref="GlobalLimit"/> across the whole server in any <see cref="GlobalWindow"/>-second window. Bounds its
/// player table to <see cref="MostPlayers"/> entries so a churn of accounts never grows without limit.
/// </summary>
public sealed class CAnticheatScreenshotLimiter
{
	public const int GlobalLimit = 4;
	public const double GlobalWindow = 60;
	public const int MostPlayers = 1024;

	Dictionary<string, double> _playerAt = new Dictionary<string, double>();
	List<double> _global = new List<double>();
	List<string> _drop = new List<string>();

	/// <summary>Whether CAnticheat may ask <paramref name="steamId"/> for a screenshot at <paramref name="now"/>; spends nothing.</summary>
	public bool CanTake( string steamId, double now, double playerCooldown )
	{
		if ( string.IsNullOrEmpty( steamId ) ) return false;
		TrimGlobal( now );
		if ( _global.Count >= GlobalLimit ) return false;
		if ( playerCooldown > 0 && _playerAt.ContainsKey( steamId ) && now - _playerAt[steamId] < playerCooldown ) return false;
		return true;
	}

	/// <summary>Records that a screenshot was requested for <paramref name="steamId"/> at <paramref name="now"/>.</summary>
	public void Record( string steamId, double now, double playerCooldown )
	{
		if ( string.IsNullOrEmpty( steamId ) ) return;
		TrimGlobal( now );
		if ( _global.Count >= GlobalLimit ) _global.RemoveAt( 0 );
		_global.Add( now );
		if ( !_playerAt.ContainsKey( steamId ) && _playerAt.Count >= MostPlayers ) Prune( now, playerCooldown );
		_playerAt[steamId] = now;
	}

	/// <summary>How many flag screenshots were requested across all players in the last <see cref="GlobalWindow"/> seconds.</summary>
	public int GlobalCount( double now )
	{
		TrimGlobal( now );
		return _global.Count;
	}

	public int TrackedPlayers => _playerAt.Count;

	void TrimGlobal( double now )
	{
		var expired = 0;
		while ( expired < _global.Count && now - _global[expired] >= GlobalWindow ) expired++;
		if ( expired > 0 ) _global.RemoveRange( 0, expired );
	}

	void Prune( double now, double playerCooldown )
	{
		_drop.Clear();
		var keep = Math.Max( playerCooldown, GlobalWindow );
		foreach ( var key in _playerAt.Keys )
			if ( now - _playerAt[key] >= keep ) _drop.Add( key );
		for ( int i = 0; i < _drop.Count; i++ ) _playerAt.Remove( _drop[i] );
		if ( _playerAt.Count < MostPlayers ) return;
		string oldest = null;
		var oldestAt = double.MaxValue;
		foreach ( var key in _playerAt.Keys )
		{
			if ( _playerAt[key] >= oldestAt ) continue;
			oldestAt = _playerAt[key];
			oldest = key;
		}

		if ( oldest is not null ) _playerAt.Remove( oldest );
	}
}

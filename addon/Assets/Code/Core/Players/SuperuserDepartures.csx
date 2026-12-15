/// <summary>
/// The players who left this session, newest first: Steam ID, name and when they left, at most
/// <see cref="MaximumKept"/> (the oldest dropped). Kept in memory on the host for the session; a player who joins
/// again leaves the list. Player arguments can name them like online players (offline actions: ban, warn, note), and
/// /recent lists them. Connections are remembered from their arrival (<see cref="Arrived"/>), so a departure the
/// engine reports after forgetting the Steam ID is still known.
/// </summary>
public sealed class SuperuserDepartures
{
	public const int MaximumKept = 100;
	public const int PageSize = 20;
	const int MaximumConnections = 1024;

	List<string> _ids = new List<string>();
	List<string> _names = new List<string>();
	List<long> _times = new List<long>();
	// Whether each left while vanished (shown only to those who may find vanished players)
	List<bool> _hidden = new List<bool>();
	Dictionary<string, string> _connectionIds = new Dictionary<string, string>();
	Dictionary<string, string> _connectionNames = new Dictionary<string, string>();

	/// <summary>Goes up on every change.</summary>
	public int Version { get; private set; }

	public int Count => _ids.Count;

	/// <summary>A player connected (<c>key</c>: their connection's id): they are no longer a departed player.</summary>
	public void Arrived( string key, string steamId, string name )
	{
		if ( key is null || !SuperuserSteamId.IsValid( steamId ) ) return;
		if ( _connectionIds.Count >= MaximumConnections && !_connectionIds.ContainsKey( key ) ) return;
		_connectionIds[key] = steamId;
		_connectionNames[key] = name ?? "";
		Forget( steamId );
	}

	/// <summary>The Steam ID the connection <c>key</c> arrived with while it is connected; null otherwise.</summary>
	public string Connected( string key ) => key is not null && _connectionIds.ContainsKey( key ) ? _connectionIds[key] : null;

	/// <summary>The connection <c>key</c> left at <c>now</c> (<c>hidden</c>: while vanished): its player goes first in the list.</summary>
	public void Left( string key, long now, bool hidden )
	{
		if ( key is null || !_connectionIds.ContainsKey( key ) ) return;
		var steamId = _connectionIds[key];
		var name = _connectionNames[key];
		_connectionIds.Remove( key );
		_connectionNames.Remove( key );
		Forget( steamId );
		_ids.Insert( 0, steamId );
		_names.Insert( 0, name );
		_times.Insert( 0, now );
		_hidden.Insert( 0, hidden );
		if ( _ids.Count > MaximumKept )
		{
			_ids.RemoveAt( MaximumKept );
			_names.RemoveAt( MaximumKept );
			_times.RemoveAt( MaximumKept );
			_hidden.RemoveAt( MaximumKept );
		}

		Version++;
	}

	void Forget( string steamId )
	{
		var index = _ids.IndexOf( steamId );
		if ( index < 0 ) return;
		_ids.RemoveAt( index );
		_names.RemoveAt( index );
		_times.RemoveAt( index );
		_hidden.RemoveAt( index );
		Version++;
	}

	public string SteamId( int index ) => _ids[index];
	public string Name( int index ) => _names[index];

	/// <summary>When they left (UTC Unix seconds).</summary>
	public long Time( int index ) => _times[index];

	/// <summary>The departed player's name, or null when they aren't in the list.</summary>
	public string NameOf( string steamId )
	{
		var index = _ids.IndexOf( steamId ?? "" );
		return index < 0 ? null : _names[index];
	}

	/// <summary>The departed players as player arguments can name them (offline); those who left vanished only <c>withHidden</c>.</summary>
	public List<SuperuserPlayerCandidate> Candidates( bool withHidden )
	{
		var candidates = new List<SuperuserPlayerCandidate>();
		for ( var i = 0; i < _ids.Count; i++ )
			if ( withHidden || !_hidden[i] ) candidates.Add( SuperuserPlayerCandidate.Offline( _ids[i], _names[i] ) );
		return candidates;
	}

	/// <summary>
	/// "1. Ralph (7656…) left 3m ago" lines of one page (from 0), with a heading; for /recent. Players who left vanished
	/// are listed only <c>withHidden</c>.
	/// </summary>
	public List<string> Page( int page, long now, bool withHidden )
	{
		var shownIds = new List<int>();
		for ( var i = 0; i < _ids.Count; i++ )
			if ( withHidden || !_hidden[i] ) shownIds.Add( i );
		var pages = Math.Max( 1, (shownIds.Count + PageSize - 1) / PageSize );
		var shown = Math.Clamp( page, 0, pages - 1 );
		var lines = new List<string> { $"Recently disconnected: {shownIds.Count}, page {shown + 1} of {pages}" };
		for ( var n = shown * PageSize; n < shownIds.Count && n < (shown + 1) * PageSize; n++ )
		{
			var i = shownIds[n];
			lines.Add( $"{n + 1}. {_names[i]} ({_ids[i]}) left {SuperuserDuration.Span( now - _times[i] )} ago" );
		}

		return lines;
	}
}

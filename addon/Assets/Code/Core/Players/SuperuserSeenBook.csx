/// <summary>
/// Every player the host has seen, up to <see cref="MaximumPlayers"/> (the one seen longest ago makes room): names
/// for Steam IDs shown anywhere in the menu, and the identity half of a player's profile.
/// </summary>
public sealed class SuperuserSeenBook
{
	public const int MaximumPlayers = 1500;
	public const int DefaultAddressRetentionDays = 180;

	Dictionary<string, SuperuserSeenPlayer> _players = new Dictionary<string, SuperuserSeenPlayer>();

	public int Count => _players.Count;

	/// <summary>Goes up on every change (saving and the menu's pushes follow it).</summary>
	public int Version { get; private set; }

	public SuperuserSeenPlayer Player( string steamId ) => steamId is not null && _players.ContainsKey( steamId ) ? _players[steamId] : null;

	/// <summary>The last name seen for a Steam ID; "" when never seen.</summary>
	public string Name( string steamId )
	{
		var player = Player( steamId );
		return player is null ? "" : player.Name;
	}

	/// <summary>Every player (a copy, in no order).</summary>
	public List<SuperuserSeenPlayer> All() => _players.Values.ToList();

	/// <summary>A player joins at <paramref name="now"/>; a new one makes room first.</summary>
	public SuperuserSeenPlayer Join( string steamId, string name, string address, long now )
	{
		var player = Player( steamId );
		if ( player is null )
		{
			player = new SuperuserSeenPlayer( steamId, name, now, now, 0, 0 );
			Add( player );
		}

		player.Join( name, address, now );
		Version++;
		return player;
	}

	public void Leave( string steamId, long now )
	{
		var player = Player( steamId );
		if ( player is null ) return;
		player.Leave( now );
		Version++;
	}

	/// <summary>Drops IP addresses last seen more than <paramref name="retentionDays"/> days before <paramref name="now"/> across all seen players; returns how many went.</summary>
	public int PruneAddresses( long now, int retentionDays )
	{
		if ( retentionDays < 1 ) return 0;
		var removed = 0;
		var checkedCount = 0;
		foreach ( var player in _players.Values )
		{
			if ( ++checkedCount > MaximumPlayers ) break;
			removed += player.PruneAddresses( now, retentionDays );
		}

		if ( removed > 0 ) Version++;
		return removed;
	}
	/// <summary>Adds a player (loading, or a new one); the one seen longest ago goes when the book is full. Refuses a Steam ID already held.</summary>
	public void Add( SuperuserSeenPlayer player )
	{
		if ( _players.ContainsKey( player.SteamId ) ) throw new Exception( $"{player.SteamId} is listed twice." );
		if ( _players.Count >= MaximumPlayers ) _players.Remove( Oldest() );
		_players[player.SteamId] = player;
		Version++;
	}

	// The player seen longest ago who isn't playing now
	string Oldest()
	{
		string oldest = null;
		long last = long.MaxValue;
		foreach ( var player in _players.Values )
		{
			if ( player.Since > 0 || player.Last >= last ) continue;
			last = player.Last;
			oldest = player.SteamId;
		}

		return oldest ?? _players.Keys.First();
	}
}

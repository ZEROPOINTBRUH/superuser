/// <summary>
/// What the host remembers of one player across sessions: their name and earlier names, when they were first and last
/// seen, how many sessions and how long they played, and their last few addresses (shown only to staff with
/// admin.players.ip). Kept in <see cref="SuperuserSeenBook"/>.
/// </summary>
public sealed class SuperuserSeenPlayer
{
	public const int MaximumNameLength = 64;
	public const int MaximumAddressLength = 64;
	public const int KeptNames = 4;
	public const int KeptAddresses = 3;

	List<string> _names = new List<string>();
	List<string> _addresses = new List<string>();
	List<long> _addressTimes = new List<long>();

	public string SteamId { get; private set; }
	public string Name { get; private set; } = "";

	/// <summary>First and last seen (UTC Unix seconds; last seen moves while they play), sessions, playtime in seconds.</summary>
	public long First { get; private set; }
	public long Last { get; private set; }
	public int Sessions { get; private set; }
	public long Playtime { get; private set; }

	/// <summary>When the session under way began (UTC Unix seconds); 0 while they are away. Never saved.</summary>
	public long Since { get; private set; }

	public SuperuserSeenPlayer( string steamId, string name, long first, long last, int sessions, long playtime )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a Steam ID." );
		SteamId = steamId;
		Name = Clip( name, MaximumNameLength );
		First = Math.Max( 0, first );
		Last = Math.Max( First, last );
		Sessions = Math.Max( 0, sessions );
		Playtime = Math.Max( 0, playtime );
	}

	/// <summary>Earlier names, newest first (the current one not among them).</summary>
	public List<string> Names() => _names.ToList();

	/// <summary>Addresses, newest first.</summary>
	public List<string> Addresses() => _addresses.ToList();

	/// <summary>When each address was last seen (UTC Unix seconds), matching <see cref="Addresses"/>.</summary>
	public List<long> AddressTimes() => _addressTimes.ToList();

	/// <summary>A session begins: the name (an earlier one is kept), the address ("" when unknown) and the time.</summary>
	public void Join( string name, string address, long now )
	{
		Rename( name );
		RememberAddress( Clip( address, MaximumAddressLength ), now );
		Sessions++;
		Since = now;
		Last = Math.Max( Last, now );
	}

	/// <summary>The session under way ends at <paramref name="now"/>: its length joins the playtime.</summary>
	public void Leave( long now )
	{
		if ( Since > 0 && now > Since ) Playtime += now - Since;
		Since = 0;
		Last = Math.Max( Last, now );
	}

	/// <summary>Still playing at <paramref name="now"/> (last seen moves, playtime counts when they leave).</summary>
	public void Touch( long now )
	{
		Last = Math.Max( Last, now );
	}

	/// <summary>Drops addresses last seen more than <paramref name="retentionDays"/> days before <paramref name="now"/>; returns how many went.</summary>
	public int PruneAddresses( long now, int retentionDays )
	{
		if ( retentionDays < 1 || _addresses.Count == 0 ) return 0;
		var cutoff = now - retentionDays * SuperuserDuration.Day;
		var removed = 0;
		var start = Math.Min( _addresses.Count, KeptAddresses ) - 1;
		for ( var i = start; i >= 0; i-- )
		{
			if ( _addressTimes[i] >= cutoff ) continue;
			_addresses.RemoveAt( i );
			_addressTimes.RemoveAt( i );
			removed++;
		}

		return removed;
	}

	/// <summary>Loading: earlier names and addresses (newest first, as saved), with per-address timestamps (null for schema 1, falling back to <see cref="Last"/>).</summary>
	public void Restore( List<string> names, List<string> addresses, List<long> addressTimes )
	{
		for ( var i = names.Count - 1; i >= 0; i-- ) Remember( _names, Clip( names[i], MaximumNameLength ), KeptNames );
		for ( var i = addresses.Count - 1; i >= 0; i-- )
		{
			var seen = addressTimes is not null && i < addressTimes.Count ? addressTimes[i] : Last;
			RememberAddress( Clip( addresses[i], MaximumAddressLength ), seen );
		}
	}

	void RememberAddress( string address, long seen )
	{
		if ( address == "" ) return;
		var index = _addresses.IndexOf( address );
		if ( index >= 0 )
		{
			_addresses.RemoveAt( index );
			_addressTimes.RemoveAt( index );
		}

		_addresses.Insert( 0, address );
		_addressTimes.Insert( 0, Math.Max( 0L, seen ) );
		for ( var i = 0; i < KeptAddresses && _addresses.Count > KeptAddresses; i++ )
		{
			_addresses.RemoveAt( _addresses.Count - 1 );
			_addressTimes.RemoveAt( _addressTimes.Count - 1 );
		}
	}

	void Rename( string name )
	{
		var clipped = Clip( name, MaximumNameLength );
		if ( clipped == "" || clipped == Name ) return;
		if ( Name != "" ) Remember( _names, Name, KeptNames );
		_names.Remove( clipped );
		Name = clipped;
	}

	static void Remember( List<string> list, string value, int kept )
	{
		if ( value == "" ) return;
		list.Remove( value );
		list.Insert( 0, value );
		for ( var i = 0; i < kept && list.Count > kept; i++ ) list.RemoveAt( list.Count - 1 );
	}

	static string Clip( string text, int length )
	{
		var value = (text ?? "").Trim();
		return value.Length > length ? value.Substring( 0, length ) : value;
	}
}

/// <summary>
/// Joins the host saw, for the join flood check: per account, when it joined and left (a join soon after a leave is
/// a rejoin), and per public address, which accounts joined from it. Addresses are canonical
/// (<see cref="SuperuserNetworkHash.Address"/>) and only public ones count (<see cref="SuperuserNetworkHash.IsPublic"/>:
/// loopback, private, link-local and carrier-grade NAT addresses are shared by unrelated players), as for ban evasion.
/// Times are seconds on one clock; everything older than <see cref="Window"/> is forgotten. Bounded: at most
/// <see cref="MostKeys"/> accounts and addresses each, the idlest makes room, and <see cref="MostTimes"/> times a key.
/// </summary>
public sealed class CAnticheatJoinBook
{
	public const double Window = 600;
	public const int MostKeys = 1024;
	public const int MostTimes = 64;

	Dictionary<string, List<double>> _joins = new Dictionary<string, List<double>>();
	Dictionary<string, List<double>> _rejoins = new Dictionary<string, List<double>>();
	Dictionary<string, double> _leftAt = new Dictionary<string, double>();
	Dictionary<string, List<string>> _accounts = new Dictionary<string, List<string>>();
	Dictionary<string, List<double>> _accountsAt = new Dictionary<string, List<double>>();

	/// <summary>Records a join; <paramref name="rejoin"/> is the most seconds after a leave that make it a rejoin.</summary>
	public void Join( string account, string address, double now, double rejoin )
	{
		if ( string.IsNullOrEmpty( account ) ) return;
		Add( _joins, account, now );
		if ( _leftAt.ContainsKey( account ) )
		{
			if ( now - _leftAt[account] <= rejoin ) Add( _rejoins, account, now );
			_leftAt.Remove( account );
		}

		var canonical = SuperuserNetworkHash.Address( address );
		if ( !SuperuserNetworkHash.IsPublic( canonical ) ) return;
		if ( !_accounts.ContainsKey( canonical ) )
		{
			var idlest = _accounts.Count >= MostKeys ? Idlest( _accountsAt ) : null;
			if ( idlest is not null )
			{
				_accounts.Remove( idlest );
				_accountsAt.Remove( idlest );
			}

			_accounts[canonical] = new List<string>();
			_accountsAt[canonical] = new List<double>();
		}

		var accounts = _accounts[canonical];
		var times = _accountsAt[canonical];
		Trim( times, now, accounts );
		var known = accounts.IndexOf( account );
		if ( known >= 0 )
		{
			accounts.RemoveAt( known );
			times.RemoveAt( known );
		}
		else if ( accounts.Count >= MostTimes )
		{
			accounts.RemoveAt( 0 );
			times.RemoveAt( 0 );
		}

		accounts.Add( account );
		times.Add( now );
	}

	public void Leave( string account, double now )
	{
		if ( string.IsNullOrEmpty( account ) ) return;
		if ( !_leftAt.ContainsKey( account ) && _leftAt.Count >= MostKeys ) _leftAt.Clear();
		_leftAt[account] = now;
	}

	/// <summary>Joins of the account in the last <see cref="Window"/> seconds.</summary>
	public int Joins( string account, double now ) => Count( _joins, account, now );

	/// <summary>Rejoins (a join soon after leaving) of the account in the last <see cref="Window"/> seconds.</summary>
	public int Rejoins( string account, double now ) => Count( _rejoins, account, now );

	/// <summary>Different accounts that joined from this public address in the last <see cref="Window"/> seconds (0 for any other address).</summary>
	public int Accounts( string address, double now )
	{
		var canonical = SuperuserNetworkHash.Address( address );
		if ( !_accounts.ContainsKey( canonical ) ) return 0;
		Trim( _accountsAt[canonical], now, _accounts[canonical] );
		return _accounts[canonical].Count;
	}

	/// <summary>Whether an address counts at all (public, as for ban evasion).</summary>
	public static bool Counts( string address ) => SuperuserNetworkHash.IsPublic( SuperuserNetworkHash.Address( address ) );

	void Add( Dictionary<string, List<double>> book, string key, double now )
	{
		if ( !book.ContainsKey( key ) )
		{
			var idlest = book.Count >= MostKeys ? Idlest( book ) : null;
			if ( idlest is not null ) book.Remove( idlest );
			book[key] = new List<double>();
		}

		var times = book[key];
		Trim( times, now, null );
		if ( times.Count >= MostTimes ) times.RemoveAt( 0 );
		times.Add( now );
	}

	static int Count( Dictionary<string, List<double>> book, string key, double now )
	{
		if ( key is null || !book.ContainsKey( key ) ) return 0;
		var times = book[key];
		Trim( times, now, null );
		return times.Count;
	}

	// Drops times older than the window (and the accounts beside them)
	static void Trim( List<double> times, double now, List<string> beside )
	{
		var old = 0;
		while ( old < times.Count && now - times[old] > Window ) old++;
		if ( old == 0 ) return;
		times.RemoveRange( 0, old );
		if ( beside is not null ) beside.RemoveRange( 0, old );
	}

	// The key whose newest time is oldest (null when there is none)
	static string Idlest( Dictionary<string, List<double>> times )
	{
		string idlest = null;
		var oldest = double.MaxValue;
		foreach ( var key in times.Keys )
		{
			var list = times[key];
			var last = list.Count == 0 ? double.MinValue : list[list.Count - 1];
			if ( last >= oldest ) continue;
			oldest = last;
			idlest = key;
		}

		return idlest;
	}
}

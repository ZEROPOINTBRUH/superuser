/// <summary>
/// The banned accounts ban-evasion checks compare against, newest ban first, at most <see cref="MaximumAccounts"/>:
/// past that the oldest ban is left out, since the newest are the likeliest to be evaded. One account per Steam ID.
/// </summary>
public sealed class SuperuserEvasionBanList
{
	public const int MaximumAccounts = 5000;

	List<SuperuserEvasionBannedAccount> _accounts = new List<SuperuserEvasionBannedAccount>();
	Dictionary<string, SuperuserEvasionBannedAccount> _byId = new Dictionary<string, SuperuserEvasionBannedAccount>();

	public int Count => _accounts.Count;

	/// <summary>
	/// Adds an account, replacing one with the same Steam ID. Null when it is in the list, else why not (the list is
	/// full of newer bans).
	/// </summary>
	public string Add( SuperuserEvasionBannedAccount account )
	{
		if ( account is null ) return "The account is missing.";
		Remove( account.SteamId );
		var at = Position( account.BannedAt );
		if ( _accounts.Count >= MaximumAccounts )
		{
			if ( at >= _accounts.Count ) return $"{MaximumAccounts} newer bans are checked already; {account.SteamId}'s isn't.";
			var oldest = _accounts[_accounts.Count - 1];
			_accounts.RemoveAt( _accounts.Count - 1 );
			_byId.Remove( oldest.SteamId );
		}

		_accounts.Insert( at, account );
		_byId[account.SteamId] = account;
		return null;
	}

	/// <summary>Leaves an account out (its ban was lifted or expired).</summary>
	public void Remove( string steamId )
	{
		if ( steamId is null || !_byId.ContainsKey( steamId ) ) return;
		_byId.Remove( steamId );
		for ( var i = 0; i < _accounts.Count; i++ )
		{
			if ( _accounts[i].SteamId != steamId ) continue;
			_accounts.RemoveAt( i );
			return;
		}
	}

	/// <summary>The account banned under this Steam ID, or null.</summary>
	public SuperuserEvasionBannedAccount Account( string steamId ) => steamId is not null && _byId.ContainsKey( steamId ) ? _byId[steamId] : null;

	/// <summary>Every account, newest ban first (a copy: a check keeps it while the list changes).</summary>
	public List<SuperuserEvasionBannedAccount> Accounts() => _accounts.ToList();

	// Where a ban made at this time goes: after every newer or equally new one (binary search)
	int Position( long bannedAt )
	{
		var low = 0;
		var high = _accounts.Count;
		while ( low < high )
		{
			var middle = (low + high) / 2;
			if ( _accounts[middle].BannedAt >= bannedAt ) low = middle + 1;
			else high = middle;
		}

		return low;
	}
}

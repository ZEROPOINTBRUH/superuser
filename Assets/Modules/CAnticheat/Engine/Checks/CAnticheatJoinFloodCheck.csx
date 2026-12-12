/// <summary>
/// Join floods: one account joining over and over (rejoining right after leaving, to dodge a check, reset a state or
/// spam join notices), many accounts joining from one public address (a bot or alt farm), or one account connected
/// twice. Only public addresses count, as for ban evasion: households, LANs and carriers share private and CGNAT
/// addresses. The flag comes as the player joins; its action can only be to remove them.
/// </summary>
public sealed class CAnticheatJoinFloodCheck : CAnticheatCheck
{
	CAnticheatJoinBook _book = new CAnticheatJoinBook();
	Dictionary<Guid, string> _accounts = new Dictionary<Guid, string>();

	public override string Id() => "joinflood";
	public override string Title() => "Join floods";
	public override string Description() => "One account rejoining again and again, many accounts joining from one public address, or one account connected twice.";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "rejoins", "integer", "Rejoins in 10 min", "Joins by one account soon after leaving, in 10 minutes, before a flag.", 2, 50, "6", "4", "3", false );
		Setting( "rejoin", "integer", "Seconds that make a rejoin", "A join this soon after the same account left counts as a rejoin.", 5, 600, "60", "60", "120", true );
		Setting( "accounts", "integer", "Accounts per address in 10 min", "Different accounts joining from one public address in 10 minutes before a flag (families and cafés share one).", 2, 100, "10", "6", "4", false );
	}

	public override void OnJoin( Connection player )
	{
		if ( player is null ) return;
		var now = (double)RealTime.Now;
		var account = player.SteamId.ToString();
		if ( account != "0" && (_accounts.ContainsKey( player.Id ) || _accounts.Count < CAnticheatJoinBook.MostKeys) ) _accounts[player.Id] = account;
		var address = player.Address ?? "";
		_book.Join( account, address, now, Number( "rejoin" ) );
		if ( !Watching( player ) ) return;
		var twice = Connected( account );
		var rejoins = _book.Rejoins( account, now );
		var accounts = _book.Accounts( address, now );
		var facts = new CAnticheatFacts()
			.Add( "joins in 10 min", _book.Joins( account, now ) )
			.Add( "rejoins in 10 min", rejoins )
			.Add( "accounts from the address in 10 min", accounts )
			.Add( "connections of the account", twice );
		if ( twice > 1 ) FlagWith( player, $"connected {twice} times at once with one account", facts.Json() );
		else if ( rejoins >= (int)Number( "rejoins" ) ) FlagWith( player, $"rejoined {rejoins} times in 10 min (limit {(int)Number( "rejoins" )})", facts.Json() );
		else if ( accounts >= (int)Number( "accounts" ) ) FlagWith( player, $"{accounts} accounts joined from their address in 10 min (limit {(int)Number( "accounts" )})", facts.Json() );
	}

	// Connections of the same account online now (the engine normally refuses a second one)
	static int Connected( string account )
	{
		var count = 0;
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == account ) count++;
		return count;
	}

	public override void OnLeave( Connection player )
	{
		if ( player is null ) return;
		var account = Leaving( player );
		_accounts.Remove( player.Id );
		if ( account != "0" ) _book.Leave( account, RealTime.Now );
	}

	// The account that left: its Steam ID, or the one seen at join when the engine has already cleared it ("0"). One
	// typed return: reassigning a local from the dictionary on one branch fails Breen's control-flow typing
	string Leaving( Connection player )
	{
		var steamId = player.SteamId.ToString();
		if ( steamId != "0" || !_accounts.ContainsKey( player.Id ) ) return steamId;
		return _accounts[player.Id];
	}
}

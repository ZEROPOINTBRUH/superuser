/// <summary>
/// Gets every warning in front of the warned player: a chat line and a centre notice they dismiss. A new warning goes
/// into the inbox file (superuser/modules/superuser/warnings, journaled) first, then to the player if online; their
/// machine confirms it showed it (<see cref="Seen"/>) and only then it leaves the inbox. So a player warned while
/// offline, or who left before it arrived, sees it on their next join. Warnings lifted meanwhile are skipped.
/// </summary>
public sealed class SuperuserWarningDelivery
{
	/// <summary>Superuser's own module-file id (reserved: no module may use it) and the inbox's file name.</summary>
	public const string FileModule = "superuser";
	public const string FileName = "warnings";

	/// <summary>Warnings sent at once on joining; older ones wait for the next join.</summary>
	public const int SentAtOnce = 5;

	SuperuserWarningInbox _inbox;
	// Confirmations have their own budget (a full inbox's worth), so typed commands never crowd them out; by Steam ID
	SuperuserRateLimiter _seenLimiter;
	string _readError;
	string _saveError = "";

	/// <summary>A warning was recorded: kept until the player has seen it, and sent now when they are online. Says which.</summary>
	public string Issued( SuperuserHostState state, SuperuserHost host, SuperuserModerationRecord record )
	{
		var inbox = Inbox( state, host );
		var kept = inbox is not null && inbox.Add( record.Target, record.Id, SuperuserHostState.Now() ) && Save( state, host );
		var connection = state.FindPlayer( record.Target );
		if ( connection is not null )
		{
			Send( state, host, connection, new List<SuperuserModerationRecord> { record } );
			return "They see it now.";
		}

		return kept ? "They see it when they next join." : "They aren't online, and it couldn't be kept for their next join: " + _readError + _saveError;
	}

	/// <summary>A player joined: the warnings they haven't seen yet, oldest first (at most <see cref="SentAtOnce"/>).</summary>
	public void Joined( SuperuserHostState state, SuperuserHost host, Connection connection, string steamId )
	{
		var inbox = Inbox( state, host );
		if ( inbox is null ) return;
		var expired = inbox.Expire( SuperuserHostState.Now() );
		var waiting = inbox.For( steamId );
		if ( waiting.Count == 0 )
		{
			if ( expired ) Save( state, host );
			return;
		}

		var found = new Dictionary<string, SuperuserModerationRecord>();
		foreach ( var record in state.Data.Ledger.All() )
			if ( record.Target == steamId && waiting.Contains( record.Id ) ) found[record.Id] = record;
		var records = new List<SuperuserModerationRecord>();
		var gone = new List<string>();
		foreach ( var id in waiting )
		{
			var record = found.ContainsKey( id ) ? found[id] : null;
			if ( record is null || record.IsRevoked || record.Kind != SuperuserModerationKind.Warn ) gone.Add( id );
			else if ( records.Count < SentAtOnce ) records.Add( record );
		}

		if ( (gone.Count > 0 && inbox.Remove( steamId, gone )) || expired ) Save( state, host );
		if ( records.Count > 0 ) Send( state, host, connection, records );
	}

	/// <summary>A player's machine showed these warnings (comma-separated ids): they leave the inbox.</summary>
	public void Seen( SuperuserHostState state, SuperuserHost host, Connection caller, string ids )
	{
		var steamId = SuperuserHostState.PlayerId( caller );
		if ( steamId is null || ids is null || ids.Length > SuperuserWarningInbox.MaximumPerPlayer * (SuperuserModerationRecord.MaximumIdLength + 1) ) return;
		_seenLimiter ??= new SuperuserRateLimiter( SuperuserWarningInbox.MaximumPerPlayer, 0.5 );
		if ( !_seenLimiter.Allow( steamId, RealTime.Now, 1 ) ) return;
		var inbox = Inbox( state, host );
		if ( inbox is null ) return;
		var list = ids.Split( ',' ).Take( SuperuserWarningInbox.MaximumPerPlayer ).ToList();
		if ( inbox.Remove( steamId, list ) ) Save( state, host );
	}

	void Send( SuperuserHostState state, SuperuserHost host, Connection connection, List<SuperuserModerationRecord> records )
	{
		var notices = new JsonArray();
		var now = SuperuserHostState.Now();
		foreach ( var record in records )
			notices.Add( SuperuserWarningNotice.Of( record, state.Data.Ledger, state.Data.Punishment.Warnings, now ).Write() );
		host.SendWarnings( connection, notices.ToJsonString() );
	}

	// Read on first use; a file that can't be read is left alone (never saved over) and staff hear why
	SuperuserWarningInbox Inbox( SuperuserHostState state, SuperuserHost host )
	{
		if ( _inbox is not null ) return _inbox;
		if ( _readError is not null ) return null;
		try
		{
			var json = state.ReadModuleData( FileModule, FileName );
			_inbox = json is null ? new SuperuserWarningInbox() : SuperuserWarningInbox.Read( SuperuserJson.Parse( json ) );
			return _inbox;
		}
		catch ( Exception e )
		{
			_readError = e.Message;
			state.NotifyStaff( host, "Warnings for players who were offline can't be kept: " + e.Message );
			return null;
		}
	}

	bool Save( SuperuserHostState state, SuperuserHost host )
	{
		var failed = state.WriteModuleData( FileModule, FileName, _inbox.Write().ToJsonString() );
		if ( failed is null )
		{
			_saveError = "";
			return true;
		}

		// Once per failing streak: the reason's text can change with every try (it names the length)
		if ( _saveError == "" ) state.NotifyStaff( host, "The warnings players haven't seen yet weren't saved: " + failed );
		_saveError = failed;
		return false;
	}
}

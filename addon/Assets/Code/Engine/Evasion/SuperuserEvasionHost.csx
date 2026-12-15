/// <summary>
/// Ban evasion on the host. Every join's identifiers (Steam ID, family-share owner, salted IP and subnet hashes, the
/// client token the player's machine reports, the name) go into the journaled identities; then the player is scored
/// against every active ban (<see cref="SuperuserEvasionCheck"/>, a step a frame). From the alert score
/// (evasion.threshold) holders of admin.evasion.review hear it with the evidence and it is audited; with the kick
/// action (evasion.action) a player at the kick score is kicked too. Staff confirm or dismiss a match with /evasion
/// link|unlink; a dismissed account is never scored against that player again. Lives in <see cref="SuperuserHostState"/>.
/// </summary>
public sealed class SuperuserEvasionHost
{
	public const float TokenWaitSeconds = 5f;
	const float PruneSeconds = 300f;
	const int MaximumWaiting = 256;
	const int MaximumTokens = 1024;
	const int MaximumResults = 512;
	const int EvidenceShown = 8;
	const float RefusedSeconds = 60f;
	// After an automatic kick the same account is only alerted on for this long, so a flagged player isn't kicked on every reconnect
	const float KickBackoffSeconds = 3600f;
	const string KickReason = "This account looks linked to a banned account. Staff were told; contact them if this is a mistake.";

	List<SuperuserEvasionJoin> _waiting = new List<SuperuserEvasionJoin>();
	Dictionary<string, string> _tokens = new Dictionary<string, string>();
	Dictionary<string, string> _alerted = new Dictionary<string, string>();
	Dictionary<string, float> _refusedAt = new Dictionary<string, float>();
	Dictionary<string, float> _kickedAt = new Dictionary<string, float>();
	Dictionary<string, SuperuserEvasionResult> _results = new Dictionary<string, SuperuserEvasionResult>();
	List<string> _resultOrder = new List<string>();
	SuperuserEvasionCheck _check;
	SuperuserEvasionJoin _checking;
	float _prunedAt;
	bool _fullSaid;
	string _failure = "";

	/// <summary>The latest score of a player (this session), or null when none was made.</summary>
	public SuperuserEvasionResult Result( string steamId ) => steamId is not null && _results.ContainsKey( steamId ) ? _results[steamId] : null;

	/// <summary>The latest score's points, or -1 when the player wasn't scored this session.</summary>
	public int Score( string steamId )
	{
		var result = Result( steamId );
		return result is null ? -1 : result.Score;
	}

	/// <summary>Whether a score for this player is queued or under way.</summary>
	public bool IsScoring( string steamId )
	{
		if ( _checking is not null && _checking.SteamId == steamId ) return true;
		foreach ( var join in _waiting )
			if ( join.SteamId == steamId ) return true;
		return false;
	}

	/// <summary>A player joined (not banned): their identifiers are recorded and their score queued.</summary>
	public void Joined( SuperuserHostState state, Connection connection, string steamId )
	{
		var join = Join( state, connection, steamId, TokenOf( connection ), false );
		Record( state, join );
		Queue( join );
	}

	/// <summary>A banned account tried to join: what it showed is kept with its identity (no score).</summary>
	public void Refused( SuperuserHostState state, Connection connection, string steamId )
	{
		// Once a minute per account: a banned player retrying can't fill the journal
		var now = RealTime.Now;
		if ( _refusedAt.ContainsKey( steamId ) && now - _refusedAt[steamId] < RefusedSeconds ) return;
		if ( _refusedAt.Count >= MaximumTokens ) _refusedAt.Clear();
		_refusedAt[steamId] = now;
		Record( state, Join( state, connection, steamId, TokenOf( connection ), false ) );
	}

	/// <summary>
	/// A player's machine reports its client token (once per connection; later reports and anything but 32 hex digits
	/// are ignored). The client sends a value bound to this server; the host keeps only its salted hash. An online
	/// player's identity gets it, and they are scored again with it.
	/// </summary>
	public void Token( SuperuserHostState state, Connection caller, string reported )
	{
		if ( caller is null || !SuperuserNetworkHash.IsHex( reported ) ) return;
		var key = caller.Id.ToString();
		if ( _tokens.ContainsKey( key ) || _tokens.Count >= MaximumTokens ) return;
		var token = SuperuserNetworkHash.Hash( state.Data.Identities.Salt, reported );
		_tokens[key] = token;
		var id = SuperuserHostState.PlayerId( caller );
		if ( id is null || state.FindPlayer( id ) is null ) return;
		var join = Join( state, caller, id, token, false );
		Record( state, join );
		foreach ( var waiting in _waiting )
		{
			if ( waiting.Key != key ) continue;
			waiting.Tokened( token );
			return;
		}

		Queue( join );
	}

	/// <summary>Scores a player again (staff asked): online from their connection, offline from what was last seen of them. Never alerts or kicks.</summary>
	public bool Rescore( SuperuserHostState state, string steamId )
	{
		var connection = state.FindPlayer( steamId );
		if ( connection is not null )
		{
			Queue( Join( state, connection, steamId, TokenOf( connection ), true ) );
			return true;
		}

		var identity = state.Data.Identities.Find( steamId );
		if ( identity is null ) return false;
		var join = new SuperuserEvasionJoin( "offline|" + steamId, steamId, Last( identity.Names() ), Last( identity.FamilyOwners() ), Last( identity.Ips() ),
			Last( identity.Subnets() ), RealTime.Now - TokenWaitSeconds, true );
		join.Tokened( Last( identity.Tokens() ) );
		Queue( join );
		return true;
	}

	public void Left( Connection connection )
	{
		var key = connection.Id.ToString();
		_tokens.Remove( key );
		_alerted.Remove( key );
		_waiting.RemoveAll( join => join.Key == key );
	}

	/// <summary>
	/// A step of the score under way, or the next one due; now and then, old identities are forgotten. A failure drops
	/// the score under way and is logged once (until a different one), so it never repeats every frame.
	/// </summary>
	public void Update( SuperuserHostState state, SuperuserHost host )
	{
		try
		{
			Step( state, host );
		}
		catch ( Exception e )
		{
			var who = _checking is null ? "" : $" ({_checking.Name}, {_checking.SteamId})";
			_check = null;
			_checking = null;
			if ( e.Message != _failure ) Log.Warning( $"Superuser: a ban-evasion step failed{who}: {e.Message}" );
			_failure = e.Message;
		}
	}

	void Step( SuperuserHostState state, SuperuserHost host )
	{
		if ( _check is not null )
		{
			if ( _check.Step() ) Finish( state, host );
			return;
		}

		var now = RealTime.Now;
		for ( var i = 0; i < _waiting.Count; i++ )
		{
			var join = _waiting[i];
			if ( join.Token == "" && now - join.Since < TokenWaitSeconds ) continue;
			_waiting.RemoveAt( i );
			Start( state, join );
			return;
		}

		if ( now - _prunedAt < PruneSeconds ) return;
		_prunedAt = now;
		Prune( state );
	}

	void Start( SuperuserHostState state, SuperuserEvasionJoin join )
	{
		try
		{
			var banned = BanList( state );
			var identity = state.Data.Identities.Find( join.SteamId );
			var profile = SuperuserEvasionProfile.Of( identity, join.SteamId, join.Name, join.Owner, join.Token, join.Ip, join.Subnet );
			var connection = state.FindPlayer( join.SteamId );
			var exempt = state.Has( join.SteamId, SuperuserPermissions.EvasionBypass ) || (connection is not null && connection.IsHost);
			_check = new SuperuserEvasionCheck( profile, banned, Settings( state ), exempt, SuperuserHostState.Now() );
			_checking = join;
		}
		catch ( Exception e )
		{
			_check = null;
			_checking = null;
			Log.Warning( $"Superuser: {join.Name} ({join.SteamId}) couldn't be checked for ban evasion: {e.Message}" );
		}
	}

	void Finish( SuperuserHostState state, SuperuserHost host )
	{
		var result = _check.Result;
		var join = _checking;
		_check = null;
		_checking = null;
		Remember( join.SteamId, result );
		state.Menu.Bump( "profile" );
		state.Menu.Bump( "linked" );
		state.Menu.Bump( "evidence" );
		if ( join.Quiet || result.Tier == SuperuserEvasionTier.None ) return;
		var mark = result.BannedSteamId + "|" + result.Score;
		if ( _alerted.ContainsKey( join.Key ) && _alerted[join.Key] == mark ) return;
		_alerted[join.Key] = mark;
		var connection = state.FindPlayer( join.SteamId );
		var kick = result.Tier == SuperuserEvasionTier.Action && result.Action == SuperuserEvasionAction.Kick && connection is not null && !connection.IsHost;
		var held = kick && KickedLately( join.SteamId );
		var kicked = held ? " Not kicked again: kicked less than an hour ago." : kick ? Kick( state, connection, join ) : "";
		if ( kick && !held ) Kicked( join.SteamId );
		Alert( state, host, join, result, kicked );
	}

	// Staff with admin.evasion.review hear the score with its evidence; the audit keeps it in one line
	void Alert( SuperuserHostState state, SuperuserHost host, SuperuserEvasionJoin join, SuperuserEvasionResult result, string kicked )
	{
		var who = $"{join.Name} ({join.SteamId})";
		var lines = new List<string> { $"Ban evasion: {who}. {result.Summary}{kicked}" };
		var rows = new List<string>();
		foreach ( var row in result.Evidence.Take( EvidenceShown ) )
		{
			lines.Add( $"  +{row.Points} {row.Text}" );
			rows.Add( $"+{row.Points} {row.Text}" );
		}

		lines.Add( $"  /evasion {join.SteamId} shows it; /evasion link {join.SteamId} confirms, /evasion unlink {join.SteamId} dismisses." );
		state.TellHolders( host, SuperuserPermissions.EvasionReview, string.Join( "\n", lines ) );
		// On staff's Home with the player's other join alerts (staff with the review key heard it with its evidence just now)
		state.JoinWatch.Flag( state, join.SteamId, $"Ban evasion: {result.Summary}", SuperuserPermissions.EvasionReview, false );
		state.Audit( Guid.NewGuid().ToString(), SuperuserAuditStage.Outcome, SuperuserRankResolver.Console, "Superuser", "evasion", "",
			new List<string> { join.SteamId, result.BannedSteamId }, "success", $"{who}: {result.Summary}{kicked} Evidence: {string.Join( "; ", rows )}" );
	}

	// Journaled as the server's kick, then the player goes; a kick that couldn't be recorded still happens
	static string Kick( SuperuserHostState state, Connection connection, SuperuserEvasionJoin join )
	{
		SuperuserCommandResult refused;
		try
		{
			var record = state.Data.Ledger.DraftLog( Guid.NewGuid().ToString(), SuperuserModerationKind.Kick, join.SteamId, SuperuserRankResolver.Console,
				"Ban evasion: " + KickReason, "", 0, SuperuserHostState.Now() );
			refused = state.Commit( SuperuserJournalChange.Record( record ) );
		}
		catch ( Exception e )
		{
			refused = SuperuserCommandResult.Refused( "failed", e.Message );
		}

		connection.Kick( KickReason );
		return refused is null ? " Kicked." : $" Kicked (not recorded in their history: {refused.Message}).";
	}

	bool KickedLately( string steamId ) => _kickedAt.ContainsKey( steamId ) && RealTime.Now - _kickedAt[steamId] < KickBackoffSeconds;

	void Kicked( string steamId )
	{
		if ( _kickedAt.Count >= MaximumTokens ) _kickedAt.Clear();
		_kickedAt[steamId] = RealTime.Now;
	}

	// Every active ban, newest first, with the stored identity of the account (an empty one when it never joined).
	// Banned accounts' identities are pinned (kept past retention), the others unpinned.
	static SuperuserEvasionBanList BanList( SuperuserHostState state )
	{
		var list = new SuperuserEvasionBanList();
		var identities = state.Data.Identities;
		var now = SuperuserHostState.Now();
		var banned = new HashSet<string>();
		foreach ( var record in state.Data.Ledger.All() )
		{
			if ( record.Kind != SuperuserModerationKind.Ban || !record.IsActive( now ) || banned.Contains( record.Target ) || !SuperuserSteamId.IsValid( record.Target ) ) continue;
			banned.Add( record.Target );
			var identity = identities.Find( record.Target ) ?? new SuperuserEvasionIdentity( record.Target );
			list.Add( new SuperuserEvasionBannedAccount( identity, record.Reason, record.Created ) );
		}

		var changed = false;
		foreach ( var identity in identities.All() )
		{
			var pinned = banned.Contains( identity.SteamId );
			if ( identity.Pinned == pinned ) continue;
			identity.Pin( pinned );
			changed = true;
		}

		if ( changed ) state.Data.MarkIdentities();
		return list;
	}

	static SuperuserEvasionSettings Settings( SuperuserHostState state )
	{
		var registry = state.Settings.Registry;
		var most = SuperuserEvasionSettings.MaximumThreshold;
		var alert = (int)Math.Clamp( registry.Number( SuperuserCoreSettings.EvasionThreshold ), 1, most - 1 );
		var kick = (int)Math.Clamp( registry.Number( SuperuserCoreSettings.EvasionKickThreshold ), alert + 1, most );
		var action = registry.Value( SuperuserCoreSettings.EvasionAction ) == SuperuserCoreSettings.EvasionKick ? SuperuserEvasionAction.Kick : SuperuserEvasionAction.FlagOnly;
		var settings = new SuperuserEvasionSettings();
		settings.SetTiers( alert, kick, action );
		return settings;
	}

	void Prune( SuperuserHostState state )
	{
		BanList( state );
		var days = (int)state.Settings.Registry.Number( SuperuserCoreSettings.EvasionRetention );
		if ( state.Data.Identities.Prune( SuperuserHostState.Now(), days ) > 0 ) state.Data.MarkIdentities();
	}

	// Recorded in the journaled identities: hashes of the address (never the address itself), the name, the lender, the token
	static void Record( SuperuserHostState state, SuperuserEvasionJoin join )
	{
		state.Observe( SuperuserEvasionChanges.Identity( join.SteamId, join.Name, join.Owner, join.Token, join.Ip, join.Subnet, SuperuserHostState.Now() ) );
	}

	static SuperuserEvasionJoin Join( SuperuserHostState state, Connection connection, string steamId, string token, bool quiet )
	{
		var salt = state.Data.Identities.Salt;
		var address = PublicAddress( connection );
		var ip = SuperuserNetworkHash.Hash( salt, address );
		var subnet = address == "" ? "" : SuperuserNetworkHash.Hash( salt, SuperuserNetworkHash.Subnet( address ) );
		var join = new SuperuserEvasionJoin( connection.Id.ToString(), steamId, connection.DisplayName, Owner( connection, steamId ), ip, subnet, RealTime.Now, quiet );
		join.Tokened( token );
		return join;
	}

	/// <summary>
	/// The salted hash of the address a player connects from (what IP bans and ban-evasion matching compare); "" when it
	/// can't tell players apart (a relay, loopback, private or carrier-grade NAT address).
	/// </summary>
	public static string IpHash( SuperuserHostState state, Connection connection )
	{
		if ( connection is null ) return "";
		return SuperuserNetworkHash.Hash( state.Data.Identities.Salt, PublicAddress( connection ) );
	}

	// Loopback, private and carrier-grade NAT addresses are shared by unrelated players: never matched
	static string PublicAddress( Connection connection )
	{
		var canonical = SuperuserNetworkHash.Address( connection.Address );
		return SuperuserNetworkHash.IsPublic( canonical ) ? canonical : "";
	}

	// The family-sharing lender: the engine reports the account that owns the game; "" when it is the player's own
	static string Owner( Connection connection, string steamId )
	{
		var owner = connection.OwnerSteamId.ToString();
		return owner == steamId || !SuperuserSteamId.IsValid( owner ) ? "" : owner;
	}

	string TokenOf( Connection connection )
	{
		var key = connection.Id.ToString();
		return _tokens.ContainsKey( key ) ? _tokens[key] : "";
	}

	// One waiting score per connection (the newest); past the cap, new joins aren't scored and staff hear it once
	void Queue( SuperuserEvasionJoin join )
	{
		_waiting.RemoveAll( waiting => waiting.Key == join.Key );
		if ( _waiting.Count >= MaximumWaiting )
		{
			if ( !_fullSaid ) Log.Warning( $"Superuser: {MaximumWaiting} joins are waiting for their ban-evasion check; more aren't checked until they are." );
			_fullSaid = true;
			return;
		}

		_fullSaid = false;
		_waiting.Add( join );
	}

	void Remember( string steamId, SuperuserEvasionResult result )
	{
		if ( !_results.ContainsKey( steamId ) ) _resultOrder.Add( steamId );
		_results[steamId] = result;
		if ( _resultOrder.Count <= MaximumResults ) return;
		_results.Remove( _resultOrder[0] );
		_resultOrder.RemoveAt( 0 );
	}

	static string Last( List<string> values ) => values.Count == 0 ? "" : values[values.Count - 1];
}

/// <summary>
/// Scores one joining player against the ban list, a step a frame (call <see cref="Step"/> until it returns true,
/// then read <see cref="Result"/>), so a full list never costs a frame more than a few million instructions. For each
/// banned account: the weights of the signals that link them, plus account signals (fresh, private, low level, joined
/// soon after) only when a link exists. The account with the highest score is the result, with its evidence rows.
/// Every account gets the exact and contained name tests; names a letter or two apart are compared for the newest bans
/// first, up to <see cref="MaximumCloseComparisons"/> name pairs. Accounts staff dismissed for the player are skipped.
/// </summary>
public sealed class SuperuserEvasionCheck
{
	public const int MaximumCloseComparisons = 200;

	/// <summary>Work per step: each account is one unit plus one per name pair it compares (about 100 instructions each).</summary>
	public const int UnitsPerStep = 20000;

	SuperuserEvasionProfile _player;
	SuperuserEvasionSettings _settings;
	List<SuperuserEvasionBannedAccount> _accounts;
	List<string> _names;
	List<string> _normalized = new List<string>();
	long _now;
	int _next;
	int _closeBudget = MaximumCloseComparisons;

	List<SuperuserEvasionEvidence> _best;
	int _bestScore;
	string _bestAccount = "";

	/// <summary>The score; null until the check is done.</summary>
	public SuperuserEvasionResult Result { get; private set; }

	public bool IsDone => Result is not null;

	/// <summary>
	/// Starts checking <c>player</c> at <c>now</c> against the accounts in <c>banList</c> now (later changes to the
	/// list don't reach this check). <c>exempt</c> is true when the player holds the evasion bypass permission.
	/// </summary>
	public SuperuserEvasionCheck( SuperuserEvasionProfile player, SuperuserEvasionBanList banList, SuperuserEvasionSettings settings, bool exempt, long now )
	{
		if ( player is null || banList is null || settings is null ) throw new Exception( "An evasion check needs a player, the ban list and settings." );
		_player = player;
		_settings = settings;
		_now = now;
		if ( exempt ) Result = Unscored( "Exempt from evasion checks by permission." );
		else if ( settings.IsAllowed( player.SteamId ) ) Result = Unscored( "On the evasion allow-list: not scored." );
		if ( IsDone ) return;

		_accounts = banList.Accounts();
		_names = player.Names();
		foreach ( var name in _names ) _normalized.Add( SuperuserNameSimilarity.Normalize( name ) );
	}

	/// <summary>Checks the next accounts; true when the check is done.</summary>
	public bool Step()
	{
		if ( IsDone ) return true;
		var units = 0;
		while ( _next < _accounts.Count && units < UnitsPerStep )
		{
			var account = _accounts[_next];
			_next++;
			units += 1 + account.Identity.NamePairs( _normalized.Count );
			Consider( account );
		}

		if ( _next >= _accounts.Count ) Result = Finish();
		return IsDone;
	}

	void Consider( SuperuserEvasionBannedAccount account )
	{
		if ( account.SteamId == _player.SteamId || _player.IsDismissed( account.SteamId ) ) return;
		if ( _settings.IgnoreBansOlderThanDays > 0 && _now - account.BannedAt > _settings.IgnoreBansOlderThanDays * SuperuserDuration.Day ) return;
		var close = _closeBudget > 0;
		var similar = account.Identity.SimilarName( _normalized, _names, close );
		if ( close ) _closeBudget -= account.Identity.NamePairs( _normalized.Count );
		if ( similar is null && !IsLinked( account ) ) return;

		var evidence = Links( account, similar );
		if ( evidence.Count == 0 ) return;
		AddContext( evidence, account );
		var score = 0;
		foreach ( var row in evidence ) score += row.Points;
		if ( score <= _bestScore ) return;
		_best = evidence;
		_bestScore = score;
		_bestAccount = account.SteamId;
	}

	// The cheap test first: most accounts share nothing with the player
	bool IsLinked( SuperuserEvasionBannedAccount account )
	{
		var owner = _player.FamilyShareOwner;
		return owner == account.SteamId || account.Identity.HasFamilyOwner( owner ) || account.Identity.HasToken( _player.ClientToken ) || account.Identity.HasIp( _player.IpHash )
			|| account.Identity.HasSubnet( _player.SubnetHash ) || account.Identity.IsLinked( _player.SteamId ) || _player.IsFriend( account.SteamId );
	}

	List<SuperuserEvasionEvidence> Links( SuperuserEvasionBannedAccount account, string similar )
	{
		var rows = new List<SuperuserEvasionEvidence>();
		var id = account.SteamId;
		var owner = _player.FamilyShareOwner;
		if ( owner == id )
			Add( rows, SuperuserEvasionSignal.FamilyShareOwner, $"Plays a game family-shared by {id}, banned {Ago( account.BannedAt )} for '{account.Reason}'." );
		else if ( account.Identity.HasFamilyOwner( owner ) )
			Add( rows, SuperuserEvasionSignal.FamilyShareOwner, $"Plays a game family-shared by {owner}, who also shared it with banned {id}." );
		if ( account.Identity.HasToken( _player.ClientToken ) ) Add( rows, SuperuserEvasionSignal.ClientToken, $"Same client token as banned {id} (reported by the player's client)." );
		if ( account.Identity.HasIp( _player.IpHash ) ) Add( rows, SuperuserEvasionSignal.IpAddress, $"Same IP address (hashed) as banned {id}." );
		else if ( account.Identity.HasSubnet( _player.SubnetHash ) ) Add( rows, SuperuserEvasionSignal.Subnet, $"Same network (subnet) as banned {id}." );
		if ( account.Identity.IsLinked( _player.SteamId ) ) Add( rows, SuperuserEvasionSignal.LinkedAlt, $"Linked to banned {id} by staff or an earlier match." );
		if ( _player.IsFriend( id ) ) Add( rows, SuperuserEvasionSignal.FriendOrParty, $"Friends or in a party with banned {id}." );
		if ( similar is not null ) Add( rows, SuperuserEvasionSignal.NameSimilar, similar + $" (banned {id})." );
		return rows;
	}

	// Account signals add weight only to an existing link
	void AddContext( List<SuperuserEvasionEvidence> rows, SuperuserEvasionBannedAccount account )
	{
		var hours = (_now - account.BannedAt) / SuperuserDuration.Hour;
		if ( _now >= account.BannedAt && hours < _settings.SoonAfterBanHours )
			Add( rows, SuperuserEvasionSignal.JoinedSoonAfterBan, $"Joined {hours}h after {account.SteamId} was banned." );
		if ( _player.AccountAgeDays >= 0 && _player.AccountAgeDays < _settings.FreshAccountDays )
			Add( rows, SuperuserEvasionSignal.FreshAccount, $"The Steam account is {_player.AccountAgeDays} days old." );
		if ( _player.IsPrivate ) Add( rows, SuperuserEvasionSignal.PrivateProfile, "The Steam profile is private." );
		if ( _player.SteamLevel >= 0 && _player.SteamLevel < _settings.LowLevelBelow )
			Add( rows, SuperuserEvasionSignal.LowLevel, $"Steam level {_player.SteamLevel}." );
	}

	void Add( List<SuperuserEvasionEvidence> rows, SuperuserEvasionSignal signal, string text )
	{
		var points = _settings.Weight( signal );
		if ( points > 0 ) rows.Add( new SuperuserEvasionEvidence( signal, points, text ) );
	}

	SuperuserEvasionResult Finish()
	{
		if ( _best is null ) return Unscored( "Nothing links this player to a banned account." );
		var tier = _bestScore >= _settings.ActionThreshold ? SuperuserEvasionTier.Action
			: _bestScore >= _settings.ReviewThreshold ? SuperuserEvasionTier.Review : SuperuserEvasionTier.None;
		if ( !IsCorroborated( _best ) ) tier = SuperuserEvasionTier.None;
		else if ( tier == SuperuserEvasionTier.Action && !HostObserved( _best ) ) tier = SuperuserEvasionTier.Review;
		return new SuperuserEvasionResult( _bestScore, tier, _settings.Action, _bestAccount, _best, Summary( tier ) );
	}

	/// <summary>
	/// Whether the evidence may reach a tier at all: one strong link (family share, client token, a staff link) or two
	/// different weaker ones (IP, name, friends). A subnet only adds to other links; account signals never count.
	/// </summary>
	public static bool IsCorroborated( List<SuperuserEvasionEvidence> evidence )
	{
		var weak = 0;
		foreach ( var row in evidence )
		{
			var signal = row.Signal;
			if ( signal == SuperuserEvasionSignal.FamilyShareOwner || signal == SuperuserEvasionSignal.ClientToken || signal == SuperuserEvasionSignal.LinkedAlt ) return true;
			if ( signal == SuperuserEvasionSignal.IpAddress || signal == SuperuserEvasionSignal.NameSimilar || signal == SuperuserEvasionSignal.FriendOrParty ) weak++;
		}

		return weak >= 2;
	}

	/// <summary>
	/// Whether the evidence holds a signal the host saw itself (family share, IP or subnet, a staff link): the client
	/// token, names and timing are the player's to choose, so without one the action tier only alerts.
	/// </summary>
	public static bool HostObserved( List<SuperuserEvasionEvidence> evidence )
	{
		foreach ( var row in evidence )
		{
			var signal = row.Signal;
			if ( signal == SuperuserEvasionSignal.FamilyShareOwner || signal == SuperuserEvasionSignal.IpAddress || signal == SuperuserEvasionSignal.Subnet
				|| signal == SuperuserEvasionSignal.LinkedAlt ) return true;
		}

		return false;
	}

	string Ago( long then )
	{
		var days = (_now - then) / SuperuserDuration.Day;
		if ( days <= 0 ) return "today";
		return days == 1 ? "1 day ago" : $"{days} days ago";
	}

	string Summary( SuperuserEvasionTier tier )
	{
		if ( tier == SuperuserEvasionTier.None && !IsCorroborated( _best ) )
			return $"Score {_bestScore}, closest to banned {_bestAccount}: one weak link only (an IP address, a name or a network), not flagged.";
		if ( tier == SuperuserEvasionTier.None ) return $"Score {_bestScore}, below review, closest to banned {_bestAccount}.";
		if ( tier == SuperuserEvasionTier.Review ) return $"Score {_bestScore}: flagged for review as possibly evading the ban on {_bestAccount}.";
		var action = _settings.Action;
		var what = action == SuperuserEvasionAction.Ban ? "ban" : action == SuperuserEvasionAction.Kick ? "kick" : "flag for review only";
		return $"Score {_bestScore}: likely evading the ban on {_bestAccount}; automatic action: {what}.";
	}

	static SuperuserEvasionResult Unscored( string summary )
		=> new SuperuserEvasionResult( 0, SuperuserEvasionTier.None, SuperuserEvasionAction.FlagOnly, "", new List<SuperuserEvasionEvidence>(), summary );
}

/// <summary>
/// How ban-evasion scoring weighs each signal, where the review and action tiers start, what the action is, which
/// bans are too old to matter, and who is never scored (the allow-list).
/// </summary>
public sealed class SuperuserEvasionSettings
{
	public const int SignalCount = 11;
	public const int MaximumWeight = 100;
	public const int MaximumThreshold = 1000;
	public const int MaximumAllowList = 1000;

	public int ReviewThreshold { get; private set; }
	public int ActionThreshold { get; private set; }
	public SuperuserEvasionAction Action { get; private set; }

	/// <summary>Bans made more than this many days ago aren't matched; 0 matches every active ban.</summary>
	public int IgnoreBansOlderThanDays { get; private set; }

	/// <summary>An account younger than this many days counts as fresh.</summary>
	public int FreshAccountDays { get; private set; }

	/// <summary>A Steam level below this counts as low.</summary>
	public int LowLevelBelow { get; private set; }

	/// <summary>Joining within this many hours of the banned account's ban counts as soon after.</summary>
	public int SoonAfterBanHours { get; private set; }

	int[] _weights = new int[SignalCount];
	HashSet<string> _allowed = new HashSet<string>();

	/// <summary>Defaults: links weigh most, review from 50 (a shared IP alone, 40, never alerts), action from 100
	/// but flag only, so staff decide.</summary>
	public SuperuserEvasionSettings()
	{
		SetWeight( SuperuserEvasionSignal.FamilyShareOwner, 90 );
		SetWeight( SuperuserEvasionSignal.ClientToken, 80 );
		SetWeight( SuperuserEvasionSignal.IpAddress, 40 );
		SetWeight( SuperuserEvasionSignal.Subnet, 15 );
		SetWeight( SuperuserEvasionSignal.LinkedAlt, 90 );
		SetWeight( SuperuserEvasionSignal.NameSimilar, 25 );
		SetWeight( SuperuserEvasionSignal.FriendOrParty, 15 );
		SetWeight( SuperuserEvasionSignal.JoinedSoonAfterBan, 15 );
		SetWeight( SuperuserEvasionSignal.FreshAccount, 15 );
		SetWeight( SuperuserEvasionSignal.PrivateProfile, 10 );
		SetWeight( SuperuserEvasionSignal.LowLevel, 10 );
		SetTiers( 50, 100, SuperuserEvasionAction.FlagOnly );
		SetWindows( 0, 30, 2, 24 );
	}

	public int Weight( SuperuserEvasionSignal signal ) => _weights[(int)signal];

	public void SetWeight( SuperuserEvasionSignal signal, int weight )
	{
		if ( weight < 0 || weight > MaximumWeight ) throw new Exception( $"A weight is 0-{MaximumWeight}." );
		_weights[(int)signal] = weight;
	}

	/// <summary>Review from <c>review</c> points, the action from <c>action</c> points (action must be higher).</summary>
	public void SetTiers( int review, int action, SuperuserEvasionAction automatic )
	{
		if ( review < 1 || action <= review || action > MaximumThreshold ) throw new Exception( $"Thresholds: review from 1, action above review, at most {MaximumThreshold}." );
		ReviewThreshold = review;
		ActionThreshold = action;
		Action = automatic;
	}

	public void SetWindows( int ignoreBansOlderThanDays, int freshAccountDays, int lowLevelBelow, int soonAfterBanHours )
	{
		if ( ignoreBansOlderThanDays < 0 || ignoreBansOlderThanDays > 36500 || freshAccountDays < 0 || freshAccountDays > 3650
			|| lowLevelBelow < 0 || lowLevelBelow > 1000 || soonAfterBanHours < 0 || soonAfterBanHours > 8760 )
			throw new Exception( "Evasion windows are out of range." );
		IgnoreBansOlderThanDays = ignoreBansOlderThanDays;
		FreshAccountDays = freshAccountDays;
		LowLevelBelow = lowLevelBelow;
		SoonAfterBanHours = soonAfterBanHours;
	}

	/// <summary>Players on the allow-list are never scored (shared households, known LAN groups).</summary>
	public void Allow( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		if ( !_allowed.Contains( steamId ) && _allowed.Count >= MaximumAllowList ) throw new Exception( $"At most {MaximumAllowList} allowed players." );
		_allowed.Add( steamId );
	}

	public void Disallow( string steamId ) => _allowed.Remove( steamId );
	public bool IsAllowed( string steamId ) => _allowed.Contains( steamId );

	/// <summary>The allow-list in ordinal order (a copy).</summary>
	public List<string> AllowList()
	{
		var ids = _allowed.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return ids;
	}
}

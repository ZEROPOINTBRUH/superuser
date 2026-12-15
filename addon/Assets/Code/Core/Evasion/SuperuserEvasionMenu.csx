/// <summary>
/// Engine-free projection of ban-evasion identities and scores for the admin menu: linked accounts (staff links,
/// family sharing, shared tokens/IPs/networks, flagged matches) with plain-English reasons (never raw IPs, tokens or
/// hashes), human-readable signal labels for evidence rows, and permission-gated summary values (-1 when denied).
/// </summary>
public static class SuperuserEvasionMenu
{
	public const int MaximumLinked = 64;
	public const int MaximumEvidence = 32;

	const int StaffLinkPriority = 0;
	const int FamilyOwnerPriority = 1;
	const int FamilyBorrowerPriority = 2;
	const int SharedOwnerPriority = 3;
	const int TokenPriority = 4;
	const int IpPriority = 5;
	const int FlaggedPriority = 6;
	const int SubnetPriority = 7;

	/// <summary>Visible count for a staff member: -1 when they lack <c>admin.evasion.review</c>.</summary>
	public static int VisibleCount( bool allowed, int count ) => allowed ? Math.Max( 0, count ) : -1;

	/// <summary>Visible evasion score for a staff member: -1 when denied or never scored.</summary>
	public static int VisibleScore( bool allowed, SuperuserEvasionResult result ) => !allowed || result is null ? -1 : result.Score;

	/// <summary>The newest family-share lender recorded for <paramref name="steamId"/>; "" when none.</summary>
	public static string FamilyOwner( SuperuserEvasionIdentities identities, string steamId )
	{
		if ( identities is null || !SuperuserSteamId.IsValid( steamId ) ) return "";
		var identity = identities.Find( steamId );
		if ( identity is null ) return "";
		var owners = identity.FamilyOwners();
		return owners.Count == 0 ? "" : owners[owners.Count - 1];
	}

	/// <summary>Human-readable label for a ban-evasion evidence signal.</summary>
	public static string SignalTitle( SuperuserEvasionSignal signal )
	{
		switch ( signal )
		{
			case SuperuserEvasionSignal.FamilyShareOwner: return "Family-share owner";
			case SuperuserEvasionSignal.ClientToken: return "Same client token";
			case SuperuserEvasionSignal.IpAddress: return "Same IP address";
			case SuperuserEvasionSignal.Subnet: return "Same network";
			case SuperuserEvasionSignal.LinkedAlt: return "Linked account";
			case SuperuserEvasionSignal.NameSimilar: return "Similar name";
			case SuperuserEvasionSignal.FriendOrParty: return "Friends or party";
			case SuperuserEvasionSignal.JoinedSoonAfterBan: return "Joined soon after ban";
			case SuperuserEvasionSignal.FreshAccount: return "Fresh Steam account";
			case SuperuserEvasionSignal.PrivateProfile: return "Private Steam profile";
			case SuperuserEvasionSignal.LowLevel: return "Low Steam level";
		}

		return "Signal";
	}

	/// <summary>Bounded copy of a score's evidence rows (empty when never scored).</summary>
	public static List<SuperuserEvasionEvidence> Evidence( SuperuserEvasionResult result )
	{
		var rows = new List<SuperuserEvasionEvidence>();
		if ( result is null || result.Evidence is null ) return rows;
		for ( var i = 0; i < result.Evidence.Count && i < MaximumEvidence; i++ ) rows.Add( result.Evidence[i] );
		return rows;
	}

	/// <summary>
	/// Accounts linked to <paramref name="steamId"/>, strongest reason first and capped at <see cref="MaximumLinked"/>.
	/// Dismissed pairs and <paramref name="steamId"/> itself are excluded; raw IPs, tokens and hashes never appear.
	/// </summary>
	public static List<SuperuserEvasionLinkedAccount> Linked( SuperuserEvasionIdentities identities, SuperuserEvasionResult result, string steamId )
	{
		var empty = new List<SuperuserEvasionLinkedAccount>();
		if ( identities is null || !SuperuserSteamId.IsValid( steamId ) ) return empty;
		var identity = identities.Find( steamId );
		var found = new Dictionary<string, SuperuserEvasionLinkedAccount>();
		AddDirect( found, identities, identity, steamId );
		AddPeers( found, identities, identity, steamId );
		AddFlagged( found, identities, identity, result, steamId );
		var list = found.Values.ToList();
		list.Sort( ( a, b ) => a.Priority != b.Priority ? a.Priority.CompareTo( b.Priority ) : string.CompareOrdinal( a.SteamId, b.SteamId ) );
		if ( list.Count > MaximumLinked ) list.RemoveRange( MaximumLinked, list.Count - MaximumLinked );
		return list;
	}

	static void AddDirect( Dictionary<string, SuperuserEvasionLinkedAccount> found, SuperuserEvasionIdentities identities, SuperuserEvasionIdentity identity, string steamId )
	{
		if ( identity is null ) return;
		var links = identity.Links();
		for ( var i = 0; i < links.Count && i < SuperuserEvasionIdentity.MaximumLinks; i++ )
			Keep( found, links[i], steamId, "Linked by staff", StaffLinkPriority );
		var owners = identity.FamilyOwners();
		for ( var i = 0; i < owners.Count && i < SuperuserEvasionIdentity.MaximumFamilyOwners; i++ )
			if ( !Dismissed( identities, identity, steamId, owners[i] ) ) Keep( found, owners[i], steamId, "Family-share owner", FamilyOwnerPriority );
	}

	static void AddPeers( Dictionary<string, SuperuserEvasionLinkedAccount> found, SuperuserEvasionIdentities identities, SuperuserEvasionIdentity identity, string steamId )
	{
		var owners = identity is null ? null : identity.FamilyOwners();
		var tokens = identity is null ? null : identity.Tokens();
		var ips = identity is null ? null : identity.Ips();
		var subnets = identity is null ? null : identity.Subnets();
		var all = identities.All();
		for ( var i = 0; i < all.Count && i < SuperuserEvasionIdentities.MaximumAccounts; i++ )
		{
			var other = all[i];
			if ( other.SteamId == steamId || other.IsDismissed( steamId ) ) continue;
			if ( identity is not null && identity.IsDismissed( other.SteamId ) ) continue;
			CheckPeer( found, identity, other, steamId, owners, tokens, ips, subnets );
		}
	}

	static void CheckPeer( Dictionary<string, SuperuserEvasionLinkedAccount> found, SuperuserEvasionIdentity identity, SuperuserEvasionIdentity other,
		string steamId, List<string> owners, List<string> tokens, List<string> ips, List<string> subnets )
	{
		var id = other.SteamId;
		if ( other.IsLinked( steamId ) || (identity is not null && identity.IsLinked( id )) )
		{
			Keep( found, id, steamId, "Linked by staff", StaffLinkPriority );
			return;
		}
		if ( identity is not null && identity.HasFamilyOwner( id ) )
		{
			Keep( found, id, steamId, "Family-share owner", FamilyOwnerPriority );
			return;
		}
		if ( other.HasFamilyOwner( steamId ) )
		{
			Keep( found, id, steamId, "Family-shared from this account", FamilyBorrowerPriority );
			return;
		}
		if ( owners is not null && SharesOwner( other, owners ) )
		{
			Keep( found, id, steamId, "Same family-share owner", SharedOwnerPriority );
			return;
		}
		if ( tokens is not null && SharesToken( other, tokens ) )
		{
			Keep( found, id, steamId, "Same client token", TokenPriority );
			return;
		}
		if ( ips is not null && SharesIp( other, ips ) )
		{
			Keep( found, id, steamId, "Same IP address", IpPriority );
			return;
		}
		if ( subnets is not null && SharesSubnet( other, subnets ) )
			Keep( found, id, steamId, "Same network", SubnetPriority );
	}

	static void AddFlagged( Dictionary<string, SuperuserEvasionLinkedAccount> found, SuperuserEvasionIdentities identities, SuperuserEvasionIdentity identity, SuperuserEvasionResult result, string steamId )
	{
		if ( result is null || result.Score <= 0 || result.Tier == SuperuserEvasionTier.None || !SuperuserSteamId.IsValid( result.BannedSteamId ) ) return;
		if ( Dismissed( identities, identity, steamId, result.BannedSteamId ) ) return;
		Keep( found, result.BannedSteamId, steamId, $"Flagged match (score {result.Score})", FlaggedPriority );
	}

	static bool Dismissed( SuperuserEvasionIdentities identities, SuperuserEvasionIdentity identity, string steamId, string otherId )
	{
		if ( identity is not null && identity.IsDismissed( otherId ) ) return true;
		var other = identities.Find( otherId );
		return other is not null && other.IsDismissed( steamId );
	}
	static void Keep( Dictionary<string, SuperuserEvasionLinkedAccount> found, string id, string self, string why, int priority )
	{
		if ( !SuperuserSteamId.IsValid( id ) || id == self ) return;
		if ( found.ContainsKey( id ) && found[id].Priority <= priority ) return;
		found[id] = new SuperuserEvasionLinkedAccount( id, why, priority );
	}

	static bool SharesOwner( SuperuserEvasionIdentity other, List<string> owners )
	{
		for ( var i = 0; i < owners.Count && i < SuperuserEvasionIdentity.MaximumFamilyOwners; i++ )
			if ( other.HasFamilyOwner( owners[i] ) ) return true;
		return false;
	}

	static bool SharesToken( SuperuserEvasionIdentity other, List<string> tokens )
	{
		for ( var i = 0; i < tokens.Count && i < SuperuserEvasionIdentity.MaximumSeen; i++ )
			if ( other.HasToken( tokens[i] ) ) return true;
		return false;
	}

	static bool SharesIp( SuperuserEvasionIdentity other, List<string> ips )
	{
		for ( var i = 0; i < ips.Count && i < SuperuserEvasionIdentity.MaximumSeen; i++ )
			if ( other.HasIp( ips[i] ) ) return true;
		return false;
	}

	static bool SharesSubnet( SuperuserEvasionIdentity other, List<string> subnets )
	{
		for ( var i = 0; i < subnets.Count && i < SuperuserEvasionIdentity.MaximumSeen; i++ )
			if ( other.HasSubnet( subnets[i] ) ) return true;
		return false;
	}
}

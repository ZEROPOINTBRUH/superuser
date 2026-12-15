/// <summary>
/// The identities kept for ban-evasion matching, one per account, with the server's salt for network hashes. At most
/// <see cref="MaximumAccounts"/> (its file must save within one frame): a newly seen account replaces the one seen longest ago that isn't pinned (banned)
/// and holds no staff decision.
/// </summary>
public sealed class SuperuserEvasionIdentities
{
	public const int MaximumAccounts = 2000;

	Dictionary<string, SuperuserEvasionIdentity> _byId = new Dictionary<string, SuperuserEvasionIdentity>();

	/// <summary>This server's salt for <see cref="SuperuserNetworkHash.Hash"/>; made once, kept with the identities.</summary>
	public string Salt { get; private set; }

	public int Count => _byId.Count;

	public SuperuserEvasionIdentities( string salt )
	{
		if ( !SuperuserNetworkHash.IsHex( salt ) ) throw new Exception( "The salt must be 32 lowercase hex digits." );
		Salt = salt;
	}

	/// <summary>The identity stored for this account, or null.</summary>
	public SuperuserEvasionIdentity Find( string steamId ) => steamId is not null && _byId.ContainsKey( steamId ) ? _byId[steamId] : null;

	/// <summary>
	/// The account's identity, made when new and marked seen at <c>now</c>. Null when every place holds a pinned or decided identity.
	/// </summary>
	public SuperuserEvasionIdentity Seen( string steamId, long now )
	{
		var identity = Known( steamId );
		if ( identity is not null ) identity.Seen( now );
		return identity;
	}

	/// <summary>
	/// The account's identity, made (never seen) when new, e.g. for a link staff make to an account that never joined.
	/// Null when every place holds a pinned or decided identity.
	/// </summary>
	public SuperuserEvasionIdentity Known( string steamId )
	{
		var identity = Find( steamId );
		if ( identity is not null ) return identity;
		if ( _byId.Count >= MaximumAccounts && !DropLeastRecent() ) return null;
		identity = new SuperuserEvasionIdentity( steamId );
		_byId[steamId] = identity;
		return identity;
	}

	/// <summary>Adds an identity read from storage. Null when added, else why not.</summary>
	public string Restore( SuperuserEvasionIdentity identity )
	{
		if ( identity is null ) return "The identity is missing.";
		if ( _byId.ContainsKey( identity.SteamId ) ) return $"{identity.SteamId} appears twice.";
		if ( _byId.Count >= MaximumAccounts ) return $"More than {MaximumAccounts} identities.";
		_byId[identity.SteamId] = identity;
		return null;
	}

	/// <summary>
	/// Forgets accounts last seen more than <c>retentionDays</c> days before <c>now</c>; pinned (banned) ones stay whole,
	/// and those holding a staff decision (a link or a dismissal) keep only the decision. Returns how many went or were
	/// stripped.
	/// </summary>
	public int Prune( long now, int retentionDays )
	{
		if ( retentionDays < 1 ) return 0;
		var cutoff = now - retentionDays * SuperuserDuration.Day;
		var gone = new List<string>();
		var stripped = 0;
		foreach ( var identity in _byId.Values )
		{
			if ( identity.Pinned || identity.LastSeen >= cutoff ) continue;
			if ( !identity.HasDecisions ) gone.Add( identity.SteamId );
			else if ( identity.KeepDecisionsOnly() ) stripped++;
		}

		foreach ( var id in gone ) _byId.Remove( id );
		return gone.Count + stripped;
	}

	/// <summary>Every identity (a copy, for saving).</summary>
	public List<SuperuserEvasionIdentity> All() => _byId.Values.ToList();

	bool DropLeastRecent()
	{
		SuperuserEvasionIdentity oldest = null;
		foreach ( var identity in _byId.Values )
			if ( !identity.Pinned && !identity.HasDecisions && (oldest is null || identity.LastSeen < oldest.LastSeen) ) oldest = identity;
		if ( oldest is null ) return false;
		_byId.Remove( oldest.SteamId );
		return true;
	}
}

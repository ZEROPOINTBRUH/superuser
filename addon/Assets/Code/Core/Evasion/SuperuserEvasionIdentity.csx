/// <summary>
/// What was seen of one account, for ban-evasion matching: names (normalized once, when added), client tokens, IP and
/// subnet hashes (<see cref="SuperuserNetworkHash"/>), accounts that family-shared the game to it, accounts staff or an
/// earlier match linked to it, and banned accounts staff ruled out for it (dismissed: never scored against again). Each
/// list keeps the newest few: adding past its cap drops the oldest. Tokens and hashes are 32 lowercase hex digits;
/// anything else is ignored. <see cref="Changes"/> goes up with every change, so a save writes only changed accounts.
/// </summary>
public sealed class SuperuserEvasionIdentity
{
	public const int MaximumNames = 8;
	public const int MaximumNameLength = 32;
	public const int MaximumSeen = 8;
	public const int MaximumFamilyOwners = 4;
	public const int MaximumLinks = 16;

	public string SteamId { get; private set; }

	/// <summary>When the account was last seen joining (UTC seconds).</summary>
	public long LastSeen { get; private set; }

	/// <summary>Kept however long ago it was seen (while the account is banned).</summary>
	public bool Pinned { get; private set; }

	/// <summary>Goes up whenever anything here changes.</summary>
	public long Changes { get; private set; }

	List<string> _names = new List<string>();
	List<string> _normalized = new List<string>();
	SuperuserEvasionSeen _tokens = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _ips = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _subnets = new SuperuserEvasionSeen( MaximumSeen );
	SuperuserEvasionSeen _familyOwners = new SuperuserEvasionSeen( MaximumFamilyOwners );
	SuperuserEvasionSeen _links = new SuperuserEvasionSeen( MaximumLinks );
	SuperuserEvasionSeen _dismissed = new SuperuserEvasionSeen( MaximumLinks );

	public SuperuserEvasionIdentity( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
	}

	public void Pin( bool pinned )
	{
		if ( Pinned == pinned ) return;
		Pinned = pinned;
		Changes++;
	}

	public void Seen( long now )
	{
		var seen = Math.Max( LastSeen, Math.Clamp( now, 0L, SuperuserUtc.MaximumSeconds ) );
		if ( seen == LastSeen ) return;
		LastSeen = seen;
		Changes++;
	}

	/// <summary>A name the account used (its first 32 characters); one that normalizes to nothing is kept but never compared.</summary>
	public void AddName( string name )
	{
		if ( string.IsNullOrWhiteSpace( name ) ) return;
		var cut = name.Length > MaximumNameLength ? name.Substring( 0, MaximumNameLength ) : name;
		if ( _names.Contains( cut ) ) return;
		if ( _names.Count >= MaximumNames )
		{
			_names.RemoveAt( 0 );
			_normalized.RemoveAt( 0 );
		}

		_names.Add( cut );
		_normalized.Add( SuperuserNameSimilarity.Normalize( cut ) );
		Changes++;
	}

	public void AddToken( string token )
	{
		if ( SuperuserNetworkHash.IsHex( token ) ) Count( _tokens.Add( token ) );
	}

	public void AddIp( string ipHash )
	{
		if ( SuperuserNetworkHash.IsHex( ipHash ) ) Count( _ips.Add( ipHash ) );
	}

	public void AddSubnet( string subnetHash )
	{
		if ( SuperuserNetworkHash.IsHex( subnetHash ) ) Count( _subnets.Add( subnetHash ) );
	}

	/// <summary>An account that family-shared its game to this one.</summary>
	public void AddFamilyOwner( string steamId )
	{
		if ( SuperuserSteamId.IsValid( steamId ) && steamId != SteamId ) Count( _familyOwners.Add( steamId ) );
	}

	/// <summary>Another account tied to this one (by staff or an earlier match); it is no longer dismissed.</summary>
	public void AddLink( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) || steamId == SteamId ) return;
		Count( _dismissed.Remove( steamId ) );
		Count( _links.Add( steamId ) );
	}

	/// <summary>Staff ruled the tie to this account out: the link goes, and scoring never weighs that account again.</summary>
	public void Dismiss( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) || steamId == SteamId ) return;
		Count( _links.Remove( steamId ) );
		Count( _dismissed.Add( steamId ) );
	}

	/// <summary>Forgets any staff decision about this account: its link and its dismissal.</summary>
	public void Forget( string steamId )
	{
		Count( _links.Remove( steamId ) );
		Count( _dismissed.Remove( steamId ) );
	}

	/// <summary>Forgets a link without dismissing (the other side of a dismissal).</summary>
	public void RemoveLink( string steamId )
	{
		Count( _links.Remove( steamId ) );
	}

	/// <summary>Forgets everything but the staff decisions (names, tokens, hashes, lenders); false when there was nothing else.</summary>
	public bool KeepDecisionsOnly()
	{
		var had = _names.Count + _tokens.Count + _ips.Count + _subnets.Count + _familyOwners.Count > 0;
		if ( !had ) return false;
		_names.Clear();
		_normalized.Clear();
		_tokens.Clear();
		_ips.Clear();
		_subnets.Clear();
		_familyOwners.Clear();
		Changes++;
		return true;
	}

	public List<string> Names() => _names.ToList();
	public List<string> Tokens() => _tokens.Values();
	public List<string> Ips() => _ips.Values();
	public List<string> Subnets() => _subnets.Values();
	public List<string> FamilyOwners() => _familyOwners.Values();
	public List<string> Links() => _links.Values();
	public List<string> Dismissed() => _dismissed.Values();

	public bool HasToken( string token ) => _tokens.Has( token );
	public bool HasIp( string ipHash ) => _ips.Has( ipHash );
	public bool HasSubnet( string subnetHash ) => _subnets.Has( subnetHash );
	public bool HasFamilyOwner( string steamId ) => _familyOwners.Has( steamId );
	public bool IsLinked( string steamId ) => _links.Has( steamId );
	public bool IsDismissed( string steamId ) => _dismissed.Has( steamId );

	/// <summary>Whether staff decided something about this account (a link or a dismissal), kept past retention.</summary>
	public bool HasDecisions => _links.Count > 0 || _dismissed.Count > 0;

	/// <summary>Name pairs a <see cref="SimilarName"/> call compares against this many player names.</summary>
	public int NamePairs( int playerNames ) => _normalized.Count * playerNames;

	/// <summary>
	/// How one of the player's names (<c>normalized</c> by <see cref="SuperuserNameSimilarity.Normalize"/>, <c>raw</c>
	/// as typed, same order) resembles one of this account's, in plain words; null when none does. Exact and contained
	/// matches always; names a letter or two apart only when <c>closeness</c>. Doesn't allocate unless it finds one.
	/// </summary>
	public string SimilarName( List<string> normalized, List<string> raw, bool closeness )
	{
		for ( var i = 0; i < normalized.Count; i++ )
		{
			for ( var j = 0; j < _normalized.Count; j++ )
			{
				var how = SuperuserNameSimilarity.Describe( normalized[i], _normalized[j], closeness );
				if ( how is not null ) return $"Name '{raw[i]}' and banned name '{_names[j]}': {how}";
			}
		}

		return null;
	}

	void Count( bool changed )
	{
		if ( changed ) Changes++;
	}
}

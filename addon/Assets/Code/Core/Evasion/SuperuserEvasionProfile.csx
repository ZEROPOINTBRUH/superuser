/// <summary>
/// What the host knows about a joining player. Identifiers are hashes the engine computed (never raw IPs); empty or
/// -1 means unknown. Lists are capped: extra items are refused, not silently cut.
/// </summary>
public sealed class SuperuserEvasionProfile
{
	public const int MaximumNames = 8;
	public const int MaximumFriends = 1000;
	public const int MaximumIdentifierLength = 128;

	public string SteamId { get; private set; }

	/// <summary>The account that owns the game when it is family-shared; empty when not.</summary>
	public string FamilyShareOwner { get; private set; }
	public string ClientToken { get; private set; }
	public string IpHash { get; private set; }
	public string SubnetHash { get; private set; }

	/// <summary>Days since the Steam account was made; -1 unknown.</summary>
	public int AccountAgeDays { get; private set; }
	public bool IsPrivate { get; private set; }

	/// <summary>Steam level; -1 unknown.</summary>
	public int SteamLevel { get; private set; }

	List<string> _names = new List<string>();
	HashSet<string> _friends = new HashSet<string>();
	HashSet<string> _dismissed = new HashSet<string>();

	/// <summary>
	/// A player as stored (<c>identity</c>, may be null) joining with these identifiers: the current name first, then
	/// the account's earlier names newest first (at most <see cref="MaximumNames"/> in all), and the banned accounts
	/// staff dismissed for it.
	/// </summary>
	public static SuperuserEvasionProfile Of( SuperuserEvasionIdentity identity, string steamId, string name, string familyShareOwner, string clientToken,
		string ipHash, string subnetHash )
	{
		var profile = new SuperuserEvasionProfile( steamId, name );
		profile.Identify( familyShareOwner, clientToken, ipHash, subnetHash );
		if ( identity is null ) return profile;
		var names = identity.Names();
		var kept = new List<string> { name };
		for ( var i = names.Count - 1; i >= 0 && kept.Count < MaximumNames; i-- )
		{
			if ( kept.Contains( names[i] ) ) continue;
			kept.Add( names[i] );
			profile.AddName( names[i] );
		}

		foreach ( var id in identity.Dismissed() ) profile.Dismiss( id );
		return profile;
	}

	public SuperuserEvasionProfile( string steamId, string name )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a valid Steam ID." );
		SteamId = steamId;
		FamilyShareOwner = "";
		ClientToken = "";
		IpHash = "";
		SubnetHash = "";
		AccountAgeDays = -1;
		SteamLevel = -1;
		AddName( name );
	}

	/// <summary>Identifiers seen on this connection; null or too long counts as unknown.</summary>
	public void Identify( string familyShareOwner, string clientToken, string ipHash, string subnetHash )
	{
		FamilyShareOwner = SuperuserSteamId.IsValid( familyShareOwner ) ? familyShareOwner : "";
		ClientToken = Identifier( clientToken );
		IpHash = Identifier( ipHash );
		SubnetHash = Identifier( subnetHash );
	}

	/// <summary>What the Steam profile shows; -1 for an unknown age or level.</summary>
	public void Describe( int accountAgeDays, bool isPrivate, int steamLevel )
	{
		AccountAgeDays = Math.Max( -1, accountAgeDays );
		IsPrivate = isPrivate;
		SteamLevel = Math.Max( -1, steamLevel );
	}

	/// <summary>The current name first, then earlier names.</summary>
	public void AddName( string name )
	{
		if ( string.IsNullOrWhiteSpace( name ) || _names.Contains( name ) ) return;
		if ( _names.Count >= MaximumNames ) throw new Exception( $"At most {MaximumNames} names per player." );
		_names.Add( name );
	}

	/// <summary>A Steam friend or a party member.</summary>
	public void AddFriend( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) return;
		if ( _friends.Count >= MaximumFriends ) throw new Exception( $"At most {MaximumFriends} friends per player." );
		_friends.Add( steamId );
	}

	/// <summary>A banned account staff ruled out for this player: never scored against.</summary>
	public void Dismiss( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) return;
		if ( _dismissed.Count >= SuperuserEvasionIdentity.MaximumLinks ) throw new Exception( $"At most {SuperuserEvasionIdentity.MaximumLinks} dismissed accounts per player." );
		_dismissed.Add( steamId );
	}

	public bool IsDismissed( string steamId ) => _dismissed.Contains( steamId );

	public List<string> Names() => _names.ToList();

	static string Identifier( string value ) => string.IsNullOrEmpty( value ) || value.Length > MaximumIdentifierLength ? "" : value;
	public bool IsFriend( string steamId ) => _friends.Contains( steamId );
}

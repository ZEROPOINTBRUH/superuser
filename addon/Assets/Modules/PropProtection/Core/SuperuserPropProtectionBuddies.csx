/// <summary>
/// Each player's buddies: the players they let touch their props. One way: adding someone doesn't make you theirs.
/// Kept by Steam ID and saved as {"version":1,"owners":[{"steamId","buddies":[…]}]}.
/// </summary>
public sealed class SuperuserPropProtectionBuddies
{
	public const int Version = 1;
	public const int MaximumBuddies = 64;
	public const int MaximumOwners = 4096;
	const int MaximumIdLength = 20;

	Dictionary<string, List<string>> _lists = new Dictionary<string, List<string>>();

	public bool Has( string owner, string buddy ) => owner is not null && _lists.ContainsKey( owner ) && _lists[owner].Contains( buddy );

	/// <summary>A copy of the owner's buddies, in the order they were added.</summary>
	public List<string> Of( string owner ) => owner is not null && _lists.ContainsKey( owner ) ? _lists[owner].ToList() : new List<string>();

	/// <summary>Adds a buddy; the reason when it can't (null when added).</summary>
	public string Add( string owner, string buddy )
	{
		if ( !SuperuserSteamId.IsValid( owner ) || !SuperuserSteamId.IsValid( buddy ) ) return "That isn't a valid Steam ID.";
		if ( owner == buddy ) return "You can always touch your own props.";
		if ( Has( owner, buddy ) ) return "They are already your buddy.";
		if ( !_lists.ContainsKey( owner ) )
		{
			if ( _lists.Count >= MaximumOwners ) return "The server's buddy list is full.";
			_lists[owner] = new List<string>();
		}

		var list = _lists[owner];
		if ( list.Count >= MaximumBuddies ) return $"You have {MaximumBuddies} buddies already; remove one first.";
		list.Add( buddy );
		return null;
	}

	public bool Remove( string owner, string buddy )
	{
		if ( owner is null || !_lists.ContainsKey( owner ) ) return false;
		var list = _lists[owner];
		if ( !list.Remove( buddy ) ) return false;
		if ( list.Count == 0 ) _lists.Remove( owner );
		return true;
	}

	public string Write()
	{
		var owners = new JsonArray();
		var ids = _lists.Keys.ToList();
		ids.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		foreach ( var id in ids )
		{
			var item = new JsonObject();
			item["steamId"] = JsonValue.Create( id );
			item["buddies"] = SuperuserJson.TextArray( _lists[id] );
			owners.Add( item );
		}

		var root = new JsonObject();
		root["version"] = JsonValue.Create( Version );
		root["owners"] = owners;
		return root.ToJsonString();
	}

	/// <summary>Reads a saved list; throws an Exception naming the problem.</summary>
	public static SuperuserPropProtectionBuddies Read( string text )
	{
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, "version,owners", "buddies" );
		var version = SuperuserJson.Long( root, "version", "buddies" );
		if ( version != Version ) throw new Exception( $"buddies: version {version} isn't supported (this is version {Version})." );

		var buddies = new SuperuserPropProtectionBuddies();
		var owners = SuperuserJson.Array( root, "owners", MaximumOwners, "buddies" );
		for ( var i = 0; i < owners.Count; i++ )
		{
			var where = $"buddies: owner {i + 1}";
			var item = SuperuserJson.Item( owners, i, "buddies" );
			SuperuserJson.Fields( item, "steamId,buddies", where );
			var owner = SuperuserJson.Text( item, "steamId", MaximumIdLength, where );
			foreach ( var buddy in SuperuserJson.Texts( item, "buddies", MaximumBuddies, MaximumIdLength, where ) )
			{
				var problem = buddies.Add( owner, buddy );
				if ( problem is not null ) throw new Exception( $"{where}: {buddy}: {problem}" );
			}
		}

		return buddies;
	}
}

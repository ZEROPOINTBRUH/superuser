/// <summary>
/// The Prefixes page's state as this staff member last heard it from the host (<see cref="SuperuserPrefixesState"/>),
/// and the answer to their last save. <see cref="Version"/> goes up on every news, so the page rebuilds only then. A
/// message that can't be read is dropped with a warning.
/// </summary>
public sealed class SuperuserPrefixesSeen
{
	const string Where = "prefixes page";

	public int Version { get; private set; }
	public int StateVersion { get; private set; }
	public bool Heard { get; private set; }
	public bool Manage { get; private set; }
	public bool Assign { get; private set; }
	public string Problem { get; private set; } = "";
	public int Page { get; private set; }
	public int Pages { get; private set; } = 1;
	public int Count { get; private set; }
	public int Overrides { get; private set; }

	/// <summary>The prefixes of the page asked for, in full.</summary>
	public List<SuperuserPrefix> Prefixes { get; private set; } = new List<SuperuserPrefix>();

	/// <summary>Every prefix's id, and its tag (or name when it has no tag), for pickers.</summary>
	public List<string> Ids { get; private set; } = new List<string>();
	public List<string> Labels { get; private set; } = new List<string>();

	/// <summary>Rank assignments: Ranks[i] wears RankPrefixes[i]; RankMine[i]: this staff member ranks above it.</summary>
	public List<string> Ranks { get; private set; } = new List<string>();
	public List<string> RankPrefixes { get; private set; } = new List<string>();
	public List<bool> RankMine { get; private set; } = new List<bool>();

	/// <summary>Players online: Steam ID, name, their own prefix ("" none) and the one they wear ("" none).</summary>
	public List<string> PlayerIds { get; private set; } = new List<string>();
	public List<string> PlayerNames { get; private set; } = new List<string>();
	public List<string> PlayerOwn { get; private set; } = new List<string>();
	public List<string> PlayerWorn { get; private set; } = new List<string>();

	/// <summary>The answer to the last change from the page: a number that goes up with each, whether it was done, its words and the line that undoes it.</summary>
	public int Answers { get; private set; }
	public bool AnswerOk { get; private set; }
	public string AnswerText { get; private set; } = "";
	public string AnswerUndo { get; private set; } = "";

	/// <summary>The prefixes this staff member may give players and lower ranks (no rank at or above theirs wears them).</summary>
	public List<string> Giveable { get; private set; } = new List<string>();

	public void Told( string json )
	{
		try
		{
			var root = SuperuserJson.Parse( json );
			Manage = Flag( root, "manage" );
			Assign = Flag( root, "assign" );
			Problem = SuperuserJson.Text( root, "problem", 1024, Where );
			Page = (int)SuperuserJson.Long( root, "page", Where );
			Pages = (int)Math.Max( 1, SuperuserJson.Long( root, "pages", Where ) );
			Count = (int)SuperuserJson.Long( root, "count", Where );
			Overrides = (int)SuperuserJson.Long( root, "overrides", Where );
			Read( root );
			Heard = true;
			StateVersion++;
			Version++;
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser prefixes: the host's prefixes page couldn't be read: " + e.Message );
		}
	}

	void Read( JsonObject root )
	{
		var prefixes = new List<SuperuserPrefix>();
		var items = SuperuserJson.Array( root, "prefixes", SuperuserMenuPage.PageSize, Where );
		for ( var i = 0; i < items.Count; i++ ) prefixes.Add( SuperuserPrefixesFormat.PrefixFrom( SuperuserJson.Item( items, i, Where ), Where ) );
		var ids = new List<string>();
		var labels = new List<string>();
		var all = SuperuserJson.Array( root, "all", SuperuserPrefixCatalog.MaximumPrefixes, Where );
		for ( var i = 0; i < all.Count; i++ )
		{
			var item = SuperuserJson.Item( all, i, Where );
			ids.Add( SuperuserJson.Text( item, "id", SuperuserPrefix.MaximumIdLength, Where ) );
			var tag = SuperuserJson.Text( item, "tag", SuperuserPrefix.MaximumTagLength, Where );
			labels.Add( tag != "" ? tag : SuperuserJson.Text( item, "name", SuperuserPrefix.MaximumNameLength, Where ) );
		}

		var ranks = new List<string>();
		var rankPrefixes = new List<string>();
		var rankMine = new List<bool>();
		var pairs = SuperuserJson.Array( root, "ranks", SuperuserPrefixCatalog.MaximumGroupAssignments, Where );
		for ( var i = 0; i < pairs.Count; i++ )
		{
			var item = SuperuserJson.Item( pairs, i, Where );
			ranks.Add( SuperuserJson.Text( item, "rank", 64, Where ) );
			rankPrefixes.Add( SuperuserJson.Text( item, "prefix", SuperuserPrefix.MaximumIdLength, Where ) );
			rankMine.Add( Flag( item, "mine" ) );
		}

		var giveable = SuperuserJson.Texts( root, "give", SuperuserPrefixCatalog.MaximumPrefixes, SuperuserPrefix.MaximumIdLength, Where );

		ReadPlayers( root );
		Prefixes = prefixes;
		Ids = ids;
		Labels = labels;
		Ranks = ranks;
		RankPrefixes = rankPrefixes;
		RankMine = rankMine;
		Giveable = giveable;
	}

	void ReadPlayers( JsonObject root )
	{
		var ids = new List<string>();
		var names = new List<string>();
		var own = new List<string>();
		var worn = new List<string>();
		var players = SuperuserJson.Array( root, "players", SuperuserPrefixesState.MostPlayers, Where );
		for ( var i = 0; i < players.Count; i++ )
		{
			var item = SuperuserJson.Item( players, i, Where );
			ids.Add( SuperuserJson.Text( item, "steamId", 32, Where ) );
			names.Add( SuperuserJson.Text( item, "name", 256, Where ) );
			own.Add( SuperuserJson.Text( item, "own", SuperuserPrefix.MaximumIdLength, Where ) );
			worn.Add( SuperuserJson.Text( item, "worn", SuperuserPrefix.MaximumIdLength, Where ) );
		}

		PlayerIds = ids;
		PlayerNames = names;
		PlayerOwn = own;
		PlayerWorn = worn;
	}

	static bool Flag( JsonObject root, string name )
	{
		if ( root[name] is not JsonValue ) throw new Exception( $"{Where}: '{name}' must be true or false." );
		return root[name].GetValue<bool>();
	}

	public void Answered( bool ok, string text, string undo )
	{
		AnswerOk = ok;
		AnswerText = text ?? "";
		AnswerUndo = undo ?? "";
		Answers++;
		Version++;
	}

	/// <summary>The label for a prefix id: its tag (or name), else the id itself.</summary>
	public string LabelOf( string id )
	{
		for ( var i = 0; i < Ids.Count; i++ )
			if ( Ids[i] == id ) return Labels[i];
		return id ?? "";
	}
}

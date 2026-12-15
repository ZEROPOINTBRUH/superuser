/// <summary>
/// The server's prefixes (<see cref="SuperuserPrefixCatalog"/>) with the last <see cref="MostRevisions"/> changes to
/// them, so each can be undone: saving or deleting a prefix records how it was before (with the ranks and players
/// that wore it) under a revision number, and <see cref="Restore"/> puts that back (recording the state it replaces,
/// so a restore can be undone too). Assigning prefixes needs no revision: its undo is the opposite assignment.
/// The history is kept in its own file, prefixes.history, and drops its oldest changes sooner when they are large so
/// the file stays under <see cref="MostHistoryLength"/>. Engine-free.
/// </summary>
public sealed class SuperuserPrefixesBook
{
	public const int MostRevisions = 32;
	/// <summary>The history file's most characters: well under a module file's 512 KB, so a change never fails on it.</summary>
	public const int MostHistoryLength = 400000;
	const int HistoryOverhead = 64;
	const string HistoryFields = "schema,next,revisions";
	const string RevisionFields = "number,id,before,ranks,players";

	List<SuperuserPrefixesRevision> _revisions = new List<SuperuserPrefixesRevision>();
	List<int> _lengths = new List<int>();
	long _next = 1;

	public SuperuserPrefixCatalog Catalog { get; private set; }

	public SuperuserPrefixesBook( SuperuserPrefixCatalog catalog )
	{
		Catalog = catalog ?? new SuperuserPrefixCatalog();
	}

	/// <summary>
	/// The prefixes a new server starts with, as the old Superuser's: [OWNER] in rain for owners, [ADMIN] with the
	/// scanner for admins, [MOD] in cyan for moderators. Kept in memory until the first change saves them.
	/// </summary>
	public static SuperuserPrefixesBook Starter()
	{
		var catalog = new SuperuserPrefixCatalog();
		catalog.Save( new SuperuserPrefix( "owner", "Owner", "[OWNER]", null, Preset( "rain" ), null, null ) );
		catalog.Save( new SuperuserPrefix( "admin", "Admin", "[ADMIN]", null, Preset( "cyln" ), null, null ) );
		catalog.Save( new SuperuserPrefix( "mod", "Moderator", "[MOD]", null, Preset( "cyan" ), null, null ) );
		catalog.AssignGroup( "owner", "owner" );
		catalog.AssignGroup( "admin", "admin" );
		catalog.AssignGroup( "moderator", "mod" );
		return new SuperuserPrefixesBook( catalog );
	}

	static SuperuserPrefixStyle Preset( string id ) => new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Preset, id );

	/// <summary>The revision with this number, or null when it is unknown or too old.</summary>
	public SuperuserPrefixesRevision Revision( long number )
	{
		foreach ( var revision in _revisions )
			if ( revision.Number == number ) return revision;
		return null;
	}

	/// <summary>Adds or replaces a prefix; the revision that undoes it. Throws (nothing changed) past the cap.</summary>
	public long Save( SuperuserPrefix prefix )
	{
		if ( prefix is null ) throw new Exception( "No prefix to save." );
		var revision = Record( prefix.Id );
		Catalog.Save( prefix );
		return Keep( revision );
	}

	/// <summary>Deletes a prefix and every assignment of it; the revision that undoes it. Throws when there is none.</summary>
	public long Delete( string id )
	{
		if ( Catalog.Find( id ) is null ) throw new Exception( $"There is no prefix called '{id}'." );
		var revision = Record( id );
		Catalog.Delete( id );
		return Keep( revision );
	}

	/// <summary>
	/// Puts a prefix back as a revision recorded it: deleted when it didn't exist, else its definition. Undoing a delete
	/// also gives it back to the ranks and players that wore it, but only to those with no prefix of their own now (a
	/// later decision stands) and, for players, only those in <paramref name="allowedPlayers"/> (null: all; the caller's
	/// rank decides who). Returns the revision that undoes this. Throws when the revision is gone.
	/// </summary>
	public long Restore( long number, HashSet<string> allowedPlayers )
	{
		var target = Revision( number );
		if ( target is null ) throw new Exception( "That change is too old to undo: only the last " + MostRevisions + " prefix changes are kept." );
		var revision = Record( target.Id );
		if ( target.Before is null )
		{
			Catalog.Delete( target.Id );
			return Keep( revision );
		}

		var deleted = Catalog.Find( target.Id ) is null;
		Catalog.Save( target.Before );
		if ( !deleted ) return Keep( revision );
		foreach ( var rank in target.Ranks )
			if ( Catalog.GroupPrefix( rank ) is null ) Catalog.AssignGroup( rank, target.Id );
		foreach ( var player in target.Players )
			if ( Catalog.UserPrefix( player ) is null && (allowedPlayers is null || allowedPlayers.Contains( player )) ) Catalog.AssignUser( player, target.Id );
		return Keep( revision );
	}

	SuperuserPrefixesRevision Record( string id )
	{
		return new SuperuserPrefixesRevision( _next, id, Catalog.Find( id ), Holders( Catalog.Groups(), id ), Holders( Catalog.Users(), id ) );
	}

	long Keep( SuperuserPrefixesRevision revision )
	{
		_next++;
		Add( revision );
		Trim();
		return revision.Number;
	}

	void Add( SuperuserPrefixesRevision revision )
	{
		_revisions.Add( revision );
		_lengths.Add( RevisionJson( revision ).ToJsonString().Length + 1 );
	}

	// Oldest out past the count, and until the file fits a module file with room to spare (each revision's length is
	// measured once, when it is kept)
	void Trim()
	{
		var total = HistoryOverhead;
		foreach ( var length in _lengths ) total += length;
		while ( _revisions.Count > 1 && (_revisions.Count > MostRevisions || total > MostHistoryLength) )
		{
			total -= _lengths[0];
			_revisions.RemoveAt( 0 );
			_lengths.RemoveAt( 0 );
		}
	}

	static List<string> Holders( Dictionary<string, string> map, string id )
	{
		var holders = new List<string>();
		foreach ( var key in map.Keys )
			if ( map[key] == id ) holders.Add( key );
		holders.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return holders;
	}

	/// <summary>The history file's text.</summary>
	public string WriteHistory()
	{
		var root = new JsonObject();
		root["schema"] = JsonValue.Create( SuperuserPrefixesFormat.Schema );
		root["next"] = JsonValue.Create( _next );
		var revisions = new JsonArray();
		foreach ( var revision in _revisions ) revisions.Add( RevisionJson( revision ) );
		root["revisions"] = revisions;
		return root.ToJsonString();
	}

	static JsonObject RevisionJson( SuperuserPrefixesRevision revision )
	{
		var item = new JsonObject();
		item["number"] = JsonValue.Create( revision.Number );
		item["id"] = JsonValue.Create( revision.Id );
		var before = new JsonArray();
		if ( revision.Before is not null ) before.Add( SuperuserPrefixesFormat.PrefixJson( revision.Before ) );
		item["before"] = before;
		item["ranks"] = SuperuserJson.TextArray( revision.Ranks );
		item["players"] = SuperuserJson.TextArray( revision.Players );
		return item;
	}

	/// <summary>Takes the history from its file's text; a wrong file throws and changes nothing.</summary>
	public void ReadHistory( string text )
	{
		var where = "prefixes.history";
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, HistoryFields, where );
		if ( SuperuserJson.Long( root, "schema", where ) != SuperuserPrefixesFormat.Schema ) throw new Exception( $"{where}: unknown schema." );
		var next = SuperuserJson.Long( root, "next", where );
		var items = SuperuserJson.Array( root, "revisions", MostRevisions, where );
		var revisions = new List<SuperuserPrefixesRevision>();
		for ( var i = 0; i < items.Count; i++ )
		{
			var item = SuperuserJson.Item( items, i, where );
			SuperuserJson.Fields( item, RevisionFields, where );
			var number = SuperuserJson.Long( item, "number", where );
			if ( number < 1 || number >= next ) throw new Exception( $"{where}: revision {number} is out of order." );
			var id = SuperuserJson.Text( item, "id", SuperuserPrefix.MaximumIdLength, where );
			var before = SuperuserJson.Array( item, "before", 1, where );
			var prefix = before.Count == 0 ? null : SuperuserPrefixesFormat.PrefixFrom( SuperuserJson.Item( before, 0, where ), where );
			var ranks = SuperuserJson.Texts( item, "ranks", SuperuserPrefixCatalog.MaximumGroupAssignments, 64, where );
			var players = SuperuserJson.Texts( item, "players", SuperuserPrefixCatalog.MaximumUserAssignments, 32, where );
			revisions.Add( new SuperuserPrefixesRevision( number, id, prefix, ranks, players ) );
		}

		_next = next;
		_revisions = new List<SuperuserPrefixesRevision>();
		_lengths = new List<int>();
		foreach ( var revision in revisions ) Add( revision );
		Trim();
	}
}

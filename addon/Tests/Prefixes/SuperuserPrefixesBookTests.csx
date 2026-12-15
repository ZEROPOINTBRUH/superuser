/// <summary>
/// The Prefixes module's files and undo: the catalog survives its file, a file of another schema is refused, deleting
/// a prefix and restoring it brings its wearers back (also after the history went through its file), and the display
/// leaves out a prefix it can't read instead of dropping everyone's.
/// </summary>
public static class SuperuserPrefixesBookTests
{
	const string Alice = "76561199000000001";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Files( failures );
		Undo( failures );
		Bounded( failures );
		Holders( failures );
		Display( failures );
		return failures;
	}

	static void Files( List<string> failures )
	{
		var book = SuperuserPrefixesBook.Starter();
		book.Catalog.Save( new SuperuserPrefix( "vip", "VIP", "[VIP]", "%name% %prefix%", SuperuserPrefixStyle.Parse( "color = palette[i]" ), null,
			new List<string> { "#F00", "#00ff00" } ) );
		book.Catalog.AssignUser( Alice, "vip" );
		var text = SuperuserPrefixesFormat.WriteCatalog( book.Catalog );
		var read = SuperuserPrefixesFormat.ReadCatalog( text );
		var vip = read.Find( "vip" );
		Check( failures, "the catalog round-trips", vip is not null && vip.TagStyle.Value == "color = palette[i]" && vip.Template == "%name% %prefix%"
			&& vip.Palette.Hex()[0] == "#ff0000" && read.UserPrefix( Alice ) == "vip" && read.GroupPrefix( "admin" ) == "admin"
			&& SuperuserPrefixesFormat.WriteCatalog( read ) == text );
		Check( failures, "another schema is refused", Throws( () => { SuperuserPrefixesFormat.ReadCatalog( text.Replace( "\"schema\":1", "\"schema\":2" ) ); } ) );
		Check( failures, "an unknown field is refused", Throws( () => { SuperuserPrefixesFormat.ReadCatalog( text.Replace( "\"schema\":1", "\"schema\":1,\"x\":1" ) ); } ) );
	}

	static void Undo( List<string> failures )
	{
		var book = SuperuserPrefixesBook.Starter();
		book.Catalog.AssignUser( Alice, "admin" );
		var deleted = book.Delete( "admin" );
		Check( failures, "deleting takes the wearers too", book.Catalog.Find( "admin" ) is null && book.Catalog.UserPrefix( Alice ) is null
			&& book.Catalog.GroupPrefix( "admin" ) is null );
		var history = book.WriteHistory();
		var reloaded = new SuperuserPrefixesBook( SuperuserPrefixesFormat.ReadCatalog( SuperuserPrefixesFormat.WriteCatalog( book.Catalog ) ) );
		reloaded.ReadHistory( history );
		var undo = reloaded.Restore( deleted, null );
		Check( failures, "restoring brings the prefix and its wearers back", reloaded.Catalog.Find( "admin" ) is not null
			&& reloaded.Catalog.UserPrefix( Alice ) == "admin" && reloaded.Catalog.GroupPrefix( "admin" ) == "admin" );
		reloaded.Restore( undo, null );
		Check( failures, "a restore can be undone", reloaded.Catalog.Find( "admin" ) is null );
		var created = reloaded.Save( new SuperuserPrefix( "new", "New", "[NEW]", null, null, null, null ) );
		reloaded.Restore( created, null );
		Check( failures, "undoing a new prefix removes it", reloaded.Catalog.Find( "new" ) is null );
		for ( var i = 0; i < SuperuserPrefixesBook.MostRevisions; i++ ) reloaded.Save( new SuperuserPrefix( "p" + i, "", "", null, null, null, null ) );
		Check( failures, "old revisions are let go", Throws( () => { reloaded.Restore( deleted, null ); } ) );
	}

	// Many wearers and long effects: the history drops old revisions so its file always fits, and the newest still undoes
	static void Bounded( List<string> failures )
	{
		var book = SuperuserPrefixesBook.Starter();
		var script = SuperuserPrefixStyle.Parse( "// " + new string( '<', 1900 ) + "\ncolor = white" );
		book.Save( new SuperuserPrefix( "vip", "VIP", "[VIP]", null, script, script, null ) );
		for ( var i = 0; i < SuperuserPrefixCatalog.MaximumUserAssignments; i++ ) book.Catalog.AssignUser( (76561199100000000L + i).ToString(), "vip" );
		long last = 0;
		var longest = 0;
		for ( var i = 0; i < 14; i++ )
		{
			last = book.Save( new SuperuserPrefix( "vip", "VIP " + i, "[VIP]", null, script, script, null ) );
			longest = Math.Max( longest, book.WriteHistory().Length );
		}

		book.Restore( last, null );
		Check( failures, "the history stays under its cap and the newest change still undoes", longest <= SuperuserPrefixesBook.MostHistoryLength
			&& book.Catalog.Find( "vip" ).Name == "VIP 12" && book.Catalog.UserPrefix( "76561199100000000" ) == "vip" );
	}

	// Undo gives a deleted prefix back only to holders with nothing newer and that the caller may act on; undoing an
	// edit never moves anyone
	static void Holders( List<string> failures )
	{
		const string Bob = "76561199000000002";
		var book = SuperuserPrefixesBook.Starter();
		book.Save( new SuperuserPrefix( "vip", "VIP", "[VIP]", null, null, null, null ) );
		book.Save( new SuperuserPrefix( "gold", "Gold", "[GOLD]", null, null, null, null ) );
		book.Catalog.AssignUser( Alice, "vip" );
		var edit = book.Save( new SuperuserPrefix( "vip", "VIP 2", "[VIP]", null, null, null, null ) );
		book.Catalog.AssignUser( Alice, "gold" );
		book.Restore( edit, null );
		Check( failures, "undoing an edit leaves a player who moved since where they are", book.Catalog.UserPrefix( Alice ) == "gold"
			&& book.Catalog.Find( "vip" ).Name == "VIP" );
		book.Catalog.AssignUser( Alice, "vip" );
		book.Catalog.AssignUser( Bob, "vip" );
		book.Catalog.AssignGroup( "moderator", "vip" );
		var deleted = book.Delete( "vip" );
		book.Catalog.AssignGroup( "moderator", "gold" );
		book.Restore( deleted, new HashSet<string> { Alice } );
		Check( failures, "undoing a delete gives it back only to holders with nothing newer that the caller may act on",
			book.Catalog.UserPrefix( Alice ) == "vip" && book.Catalog.UserPrefix( Bob ) is null && book.Catalog.GroupPrefix( "moderator" ) == "gold" );
	}

	static void Display( List<string> failures )
	{
		var good = new SuperuserPrefix( "vip", "VIP", "[VIP]", null, null, null, null );
		var players = new Dictionary<string, string> { [Alice] = "vip" };
		var settings = new SuperuserPrefixesSettings { BodyTagAvatar = false, HideNameplates = false };
		var text = SuperuserPrefixesFormat.WriteDisplay( settings, new List<SuperuserPrefix> { good }, players );
		var broken = text.Replace( "\"prefixes\":[", "\"prefixes\":[{\"id\":\"BAD\"}," );
		var display = new SuperuserPrefixesDisplay();
		SuperuserPrefixesFormat.ReadDisplay( broken, display );
		Check( failures, "a prefix that can't be read is left out, the rest show", display.Of( Alice ) is not null && display.Problem != ""
			&& display.Settings.Distance == SuperuserPrefixesSettings.DefaultDistance
			&& !display.Settings.BodyTagAvatar && !display.Settings.HideNameplates );
		var defaults = new SuperuserPrefixesDisplay();
		SuperuserPrefixesFormat.ReadDisplay( SuperuserPrefixesFormat.WriteDisplay( new SuperuserPrefixesSettings(), new List<SuperuserPrefix>(), players ), defaults );
		Check( failures, "body tag avatar and hide nameplates default to true", defaults.Settings.BodyTagAvatar && defaults.Settings.HideNameplates );
	}
	static bool Throws( System.Action action )
	{
		try
		{
			action();
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PrefixesBook: " + what );
	}
}

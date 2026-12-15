/// <summary>Map idents, the recent maps' order and cap, the favourites' cap, and refusing files this version can't read.</summary>
public static class SuperuserMapsListsTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "an ident is accepted", SuperuserMapsLists.IsIdent( "facepunch.construct" ) && SuperuserMapsLists.IsIdent( "my-org.map_2" ) );
		Check( failures, "not idents", !SuperuserMapsLists.IsIdent( "construct" ) && !SuperuserMapsLists.IsIdent( "a.b.c" ) && !SuperuserMapsLists.IsIdent( ".b" )
			&& !SuperuserMapsLists.IsIdent( "a." ) && !SuperuserMapsLists.IsIdent( "../a.b" ) && !SuperuserMapsLists.IsIdent( "a b.c" )
			&& !SuperuserMapsLists.IsIdent( "Facepunch.construct" ) && !SuperuserMapsLists.IsIdent( "facepunch.construct#3" ) && !SuperuserMapsLists.IsIdent( "123456" )
			&& !SuperuserMapsLists.IsIdent( "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.b" ) );

		var lists = new SuperuserMapsLists();
		for ( int i = 0; i < 12; i++ ) lists.Loaded( "org.map" + i );
		var unchanged = !lists.Loaded( "org.map11" );
		lists.Loaded( "org.map5" );
		var recent = lists.Recent();
		Check( failures, "recent: newest first, once, at most 10", unchanged && recent.Count == SuperuserMapsLists.MostRecent && recent[0] == "org.map5"
			&& recent[1] == "org.map11" && recent.IndexOf( "org.map5", 1 ) < 0 && !recent.Contains( "org.map1" ) );

		for ( int i = 0; i < SuperuserMapsLists.MostFavourites; i++ ) lists.AddFavourite( "org.fav" + i );
		Check( failures, "favourites: no duplicates, a cap", lists.AddFavourite( "org.fav3" ) == "exists" && lists.AddFavourite( "org.extra" ) == "full"
			&& lists.RemoveFavourite( "org.fav3" ) && lists.AddFavourite( "org.extra" ) == "added" && lists.Favourites()[SuperuserMapsLists.MostFavourites - 1] == "org.extra" );

		var copy = new SuperuserMapsLists();
		copy.ReadFavourites( lists.WriteFavourites() );
		copy.ReadRecent( lists.WriteRecent() );
		Check( failures, "files round trip", copy.Favourites().Count == SuperuserMapsLists.MostFavourites && copy.Recent()[0] == "org.map5" );
		Check( failures, "another version is refused", Throws( copy, "{\"version\":2,\"maps\":[]}" ) && copy.Favourites().Count == SuperuserMapsLists.MostFavourites );
		Check( failures, "anything but idents is refused", Throws( copy, "{\"version\":1,\"maps\":[\"../x\"]}" ) );
		return failures;
	}

	static bool Throws( SuperuserMapsLists lists, string text )
	{
		try
		{
			lists.ReadFavourites( text );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "MapsLists: " + what );
	}
}

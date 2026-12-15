/// <summary>
/// The server's favourite maps (at most <see cref="MostFavourites"/>, in the order they were added) and its recent maps
/// (the last <see cref="MostRecent"/> loaded, newest first), as sbox.game package idents (org.name, lower case). The
/// host keeps them in the module files maps.favourites and maps.recent: {"version":1,"maps":["facepunch.construct"]}.
/// Engine-free.
/// </summary>
public sealed class SuperuserMapsLists
{
	/// <summary>Why Change map and Restart are off: Sandbox removed the map change scripts could use.</summary>
	public const string NoMapLoads = "Map changes and restarts aren't possible on this Sandbox version.";

	public const int MostFavourites = 50;
	public const int MostRecent = 10;

	/// <summary>The longest ident accepted: an org and a package of at most 32 characters each and the dot.</summary>
	public const int MostIdentLength = 65;
	public const int Format = 1;

	List<string> _favourites = new List<string>();
	List<string> _recent = new List<string>();

	/// <summary>A copy of the favourites, in the order they were added.</summary>
	public List<string> Favourites() => _favourites.ToList();

	/// <summary>A copy of the recent maps, newest first.</summary>
	public List<string> Recent() => _recent.ToList();

	public bool IsFavourite( string ident ) => _favourites.Contains( ident ?? "" );

	/// <summary>
	/// Whether text is a package ident as sbox.game writes it: an org and a package name joined by one dot, each 1-32 of
	/// a-z, 0-9, '_' and '-' (no version, no path, no Workshop number).
	/// </summary>
	public static bool IsIdent( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > MostIdentLength ) return false;
		var dot = text.IndexOf( '.' );
		if ( dot < 1 || dot > 32 || dot == text.Length - 1 || text.Length - dot - 1 > 32 || text.IndexOf( '.', dot + 1 ) >= 0 ) return false;
		foreach ( var character in text )
		{
			var ok = (character >= 'a' && character <= 'z') || (character >= '0' && character <= '9') || character == '_' || character == '-' || character == '.';
			if ( !ok ) return false;
		}

		return true;
	}

	/// <summary>Adds a favourite at the end: "added", "exists" or "full"; anything but an ident throws.</summary>
	public string AddFavourite( string ident )
	{
		Require( ident );
		if ( _favourites.Contains( ident ) ) return "exists";
		if ( _favourites.Count >= MostFavourites ) return "full";
		_favourites.Add( ident );
		return "added";
	}

	/// <summary>Removes a favourite; false when it wasn't one.</summary>
	public bool RemoveFavourite( string ident ) => _favourites.Remove( ident ?? "" );

	/// <summary>A map was loaded: it goes to the front of the recent maps (once), the oldest past the cap drops off. False when it was already the newest.</summary>
	public bool Loaded( string ident )
	{
		Require( ident );
		if ( _recent.Count > 0 && _recent[0] == ident ) return false;
		_recent.Remove( ident );
		_recent.Insert( 0, ident );
		while ( _recent.Count > MostRecent ) _recent.RemoveAt( _recent.Count - 1 );
		return true;
	}

	/// <summary>The favourites file's text.</summary>
	public string WriteFavourites() => Write( _favourites );

	/// <summary>The recent maps file's text.</summary>
	public string WriteRecent() => Write( _recent );

	/// <summary>Takes the favourites from their file's text; a file of another version, too long or with anything but idents throws and changes nothing.</summary>
	public void ReadFavourites( string text )
	{
		_favourites = Read( text, MostFavourites, "maps.favourites" );
	}

	/// <summary>Takes the recent maps from their file's text, as <see cref="ReadFavourites"/>.</summary>
	public void ReadRecent( string text )
	{
		_recent = Read( text, MostRecent, "maps.recent" );
	}

	static string Write( List<string> maps )
	{
		var root = new JsonObject();
		root["version"] = JsonValue.Create( Format );
		root["maps"] = SuperuserJson.TextArray( maps );
		return root.ToJsonString();
	}

	static List<string> Read( string text, int most, string where )
	{
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, "version,maps", where );
		var version = SuperuserJson.Long( root, "version", where );
		if ( version != Format ) throw new Exception( $"{where}: version {version} isn't one this Superuser reads ({Format})." );
		var maps = SuperuserJson.Texts( root, "maps", most, MostIdentLength, where );
		var seen = new List<string>();
		foreach ( var map in maps )
		{
			if ( !IsIdent( map ) ) throw new Exception( $"{where}: '{map}' isn't a map ident." );
			if ( !seen.Contains( map ) ) seen.Add( map );
		}

		return seen;
	}

	static void Require( string ident )
	{
		if ( !IsIdent( ident ) ) throw new Exception( "A map is named by its package ident, such as facepunch.construct." );
	}
}

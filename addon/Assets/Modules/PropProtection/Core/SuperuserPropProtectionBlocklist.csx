/// <summary>
/// Block-lists of models, entities and tools, written by admins as a comma (or line) separated list. A model or entity
/// entry matches a path exactly (`models/props/oildrum.vmdl`), by file name in any folder (`oildrum.vmdl`), by folder
/// with a trailing star (`models/citizen_props/*`), or a cloud package by ident (`facepunch.oildrum`); case doesn't
/// matter and compiled names (`.vmdl_c`) count as their source. A tool entry names the tool (`remover`, `balloon`,
/// `RemoverTool`).
/// </summary>
public static class SuperuserPropProtectionBlocklist
{
	public const int MaximumEntries = 256;
	public const int MaximumLength = 8192;
	const int MaximumEntryLength = 256;

	/// <summary>The entries of a list, normalized; at most <see cref="MaximumEntries"/>, the rest ignored.</summary>
	public static List<string> Parse( string text )
	{
		var entries = new List<string>();
		if ( string.IsNullOrWhiteSpace( text ) ) return entries;
		if ( text.Length > MaximumLength ) text = text.Substring( 0, MaximumLength );
		foreach ( var part in text.Split( ',', ';', '\n' ) )
		{
			var entry = Path( part );
			if ( entry == "" || entry.Length > MaximumEntryLength || entries.Contains( entry ) ) continue;
			entries.Add( entry );
			if ( entries.Count >= MaximumEntries ) break;
		}

		return entries;
	}

	/// <summary>Whether a model or entity path (or cloud ident) is on the list.</summary>
	public static bool Blocks( List<string> entries, string path )
	{
		if ( entries.Count == 0 || string.IsNullOrEmpty( path ) ) return false;
		var target = Path( path );
		foreach ( var entry in entries )
		{
			if ( entry == target ) return true;
			if ( entry.EndsWith( "*" ) )
			{
				if ( target.StartsWith( entry.Substring( 0, entry.Length - 1 ) ) ) return true;
				continue;
			}

			if ( !entry.Contains( '/' ) && target.EndsWith( "/" + entry ) ) return true;
		}

		return false;
	}

	/// <summary>
	/// Whether an object's prefab (a pasted entity: `entities/sents/dynamite.prefab`) is on an entity list: by its path,
	/// file name or folder, or as the `.sent` of the same name (`dynamite.sent`, which is how most entities are named).
	/// </summary>
	public static bool BlocksPrefab( List<string> entries, string prefab )
	{
		if ( entries.Count == 0 || string.IsNullOrEmpty( prefab ) ) return false;
		if ( Blocks( entries, prefab ) ) return true;
		var path = Path( prefab );
		return path.EndsWith( ".prefab" ) && Blocks( entries, path.Substring( 0, path.Length - 7 ) + ".sent" );
	}

	/// <summary>Whether a tool, by its type name (`RemoverTool`), is on the list.</summary>
	public static bool BlocksTool( List<string> entries, string typeName )
	{
		if ( entries.Count == 0 || string.IsNullOrEmpty( typeName ) ) return false;
		var key = ToolKey( typeName );
		foreach ( var entry in entries )
			if ( ToolKey( entry ) == key ) return true;
		return false;
	}

	/// <summary>A tool's name without case or a trailing "tool": RemoverTool and remover are both `remover`.</summary>
	public static string ToolKey( string name )
	{
		var key = (name ?? "").Trim().ToLowerInvariant();
		return key.Length > 4 && key.EndsWith( "tool" ) ? key.Substring( 0, key.Length - 4 ) : key;
	}

	public static string Path( string text )
	{
		var path = text.Trim().ToLowerInvariant().Replace( '\\', '/' ).TrimStart( '/' );
		return path.EndsWith( "_c" ) && path.Contains( '.' ) ? path.Substring( 0, path.Length - 2 ) : path;
	}
}

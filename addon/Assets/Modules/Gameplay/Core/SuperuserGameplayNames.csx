/// <summary>
/// Weapon and tool names in settings: comma-separated, any case, as a short name ("m4a1", "remover") or a prefab path
/// ("weapons/m4a1/m4a1.prefab"). Both sides of a comparison go through <see cref="Normal"/>: folder, extension and a
/// trailing "tool"/"weapon" are dropped, so "RemoverTool", "remover" and "M4a1Weapon"/"m4a1" match.
/// </summary>
public static class SuperuserGameplayNames
{
	public const int MaximumNames = 64;
	public const int MaximumLength = 128;

	public static string Normal( string name )
	{
		var text = (name ?? "").Trim().ToLowerInvariant();
		if ( text.Length > MaximumLength ) text = text.Substring( 0, MaximumLength );
		var slash = text.LastIndexOf( '/' );
		if ( slash >= 0 ) text = text.Substring( slash + 1 );
		var dot = text.IndexOf( '.' );
		if ( dot > 0 ) text = text.Substring( 0, dot );
		if ( text.Length > 4 && text.EndsWith( "tool" ) ) text = text.Substring( 0, text.Length - 4 );
		else if ( text.Length > 6 && text.EndsWith( "weapon" ) ) text = text.Substring( 0, text.Length - 6 );
		return text == "resizer" ? "inflator" : text;
	}

	/// <summary>The normal names in a setting's list (at most <see cref="MaximumNames"/>, no blanks or repeats).</summary>
	public static List<string> List( string text )
	{
		var names = new List<string>();
		var parts = (text ?? "").Split( ',' );
		for ( var i = 0; i < parts.Length && names.Count < MaximumNames; i++ )
		{
			var name = Normal( parts[i] );
			if ( name != "" && !names.Contains( name ) ) names.Add( name );
		}

		return names;
	}

	/// <summary>Whether a name is allowed: not in <c>denied</c>, and in <c>allowed</c> unless that list is empty.</summary>
	public static bool Allows( string name, string allowed, string denied )
	{
		if ( string.IsNullOrEmpty( allowed ) && string.IsNullOrEmpty( denied ) ) return true;
		var normal = Normal( name );
		if ( List( denied ).Contains( normal ) ) return false;
		var only = List( allowed );
		return only.Count == 0 || only.Contains( normal );
	}
}

/// <summary>
/// The Steam ID lists the host shares for vanish (who is vanished, and who may still see them): comma separated,
/// sorted, read the same way on every machine. Only valid Steam IDs count, at most <see cref="MaximumIds"/>; anything
/// else in the text is dropped.
/// </summary>
public static class SuperuserVanishList
{
	public const int MaximumIds = 256;

	// A Steam ID is at most 20 digits, plus its comma
	const int MaximumLength = MaximumIds * 21;

	/// <summary>The valid Steam IDs in <c>text</c> (empty for null, "" or text longer than the list can be).</summary>
	public static HashSet<string> Read( string text )
	{
		var ids = new HashSet<string>();
		if ( string.IsNullOrEmpty( text ) || text.Length > MaximumLength ) return ids;
		var parts = text.Split( ',' );
		for ( var i = 0; i < parts.Length && ids.Count < MaximumIds; i++ )
			if ( SuperuserSteamId.IsValid( parts[i] ) ) ids.Add( parts[i] );
		return ids;
	}

	/// <summary>The list as shared: valid Steam IDs only, sorted, at most <see cref="MaximumIds"/>.</summary>
	public static string Write( IEnumerable<string> ids )
	{
		var kept = new List<string>();
		foreach ( var id in ids )
		{
			if ( kept.Count >= MaximumIds ) break;
			if ( SuperuserSteamId.IsValid( id ) && !kept.Contains( id ) ) kept.Add( id );
		}

		kept.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return string.Join( ",", kept );
	}
}

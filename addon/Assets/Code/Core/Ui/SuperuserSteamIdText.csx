/// <summary>
/// Steam ids in what a player types or pastes: a 17-digit id (7656…) on its own or inside a profile link
/// (<c>steamcommunity.com/profiles/7656…</c>). Engine-free.
/// </summary>
public static class SuperuserSteamIdText
{
	/// <summary>The Steam id <paramref name="text"/> is or links to, or "" (a name, a vanity link, anything else).</summary>
	public static string Find( string text )
	{
		var t = (text ?? "").Trim();
		if ( IsId( t ) ) return t;
		var at = t.IndexOf( "/profiles/" );
		if ( at < 0 ) return "";
		var rest = t.Substring( at + 10 );
		var end = 0;
		while ( end < rest.Length && rest[end] >= '0' && rest[end] <= '9' ) end++;
		var id = rest.Substring( 0, end );
		return IsId( id ) ? id : "";
	}

	/// <summary>Whether <paramref name="text"/> is exactly a Steam id: 17 digits starting 7656.</summary>
	public static bool IsId( string text )
	{
		if ( text is null || text.Length != 17 || !text.StartsWith( "7656" ) ) return false;
		for ( int i = 0; i < text.Length; i++ ) if ( text[i] < '0' || text[i] > '9' ) return false;
		return true;
	}

	/// <summary>Where <paramref name="typed"/> first appears in <paramref name="name"/>, ignoring case; -1 when it doesn't.</summary>
	public static int MatchAt( string name, string typed )
	{
		if ( string.IsNullOrEmpty( name ) || string.IsNullOrEmpty( typed ) ) return -1;
		return name.ToLowerInvariant().IndexOf( typed.Trim().ToLowerInvariant() );
	}
}

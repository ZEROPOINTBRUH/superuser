/// <summary>A short group name for a permission key, used by the ranks page.</summary>
public static class SuperuserPermissionCategories
{
	public static string Of( string key )
	{
		key = key ?? "";
		if ( key.StartsWith( "admin.players" ) || key.StartsWith( "admin.reports" ) ) return "Players";
		if ( key.StartsWith( "admin.ranks" ) || key.StartsWith( "admin.permissions" ) ) return "Ranks";
		if ( key.StartsWith( "admin.settings" ) || key.StartsWith( "admin.modules" ) || key.StartsWith( "admin.storage" ) ) return "Server";
		if ( key.StartsWith( "admin." ) ) return "Moderation";
		var dot = key.IndexOf( '.' );
		if ( dot <= 0 ) return "General";
		var owner = key.Substring( 0, dot );
		if ( owner == "motd" ) return "MOTD";
		if ( owner == "canticheat" ) return "CAnticheat";
		return char.ToUpperInvariant( owner[0] ) + owner.Substring( 1 );
	}
}

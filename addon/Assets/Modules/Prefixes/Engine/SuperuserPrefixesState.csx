/// <summary>
/// The Prefixes page's state for one staff member, as the host sends it: what they may do, one page of
/// <see cref="SuperuserMenuPage.PageSize"/> prefixes in full (for the list and the editor), every prefix's id, name and
/// tag (for pickers), which of them they may give (no rank at or above theirs wears it), the rank assignments (and
/// which ranks are below theirs), and the players online with their own prefix and the one they wear.
/// </summary>
public static class SuperuserPrefixesState
{
	public const int MostPlayers = 64;

	public static string Write( SuperuserPrefixesHost host, Connection to, int page )
	{
		var catalog = host.Book.Catalog;
		var prefixes = catalog.Prefixes();
		var size = SuperuserMenuPage.PageSize;
		var pages = Math.Max( 1, (prefixes.Count + size - 1) / size );
		page = Math.Clamp( page, 0, pages - 1 );
		var root = new JsonObject();
		root["manage"] = JsonValue.Create( Superuser.Has( to, SuperuserPrefixesModule.ManagePermission ) );
		root["assign"] = JsonValue.Create( Superuser.Has( to, SuperuserPrefixesModule.AssignPermission ) );
		root["problem"] = JsonValue.Create( host.Problem );
		root["page"] = JsonValue.Create( page );
		root["pages"] = JsonValue.Create( pages );
		root["count"] = JsonValue.Create( prefixes.Count );
		var full = new JsonArray();
		var all = new JsonArray();
		var give = new JsonArray();
		for ( var i = 0; i < prefixes.Count; i++ )
		{
			if ( i >= page * size && i < (page + 1) * size ) full.Add( SuperuserPrefixesFormat.PrefixJson( prefixes[i] ) );
			var item = new JsonObject();
			item["id"] = JsonValue.Create( prefixes[i].Id );
			item["name"] = JsonValue.Create( prefixes[i].Name );
			item["tag"] = JsonValue.Create( prefixes[i].Tag );
			all.Add( item );
			if ( host.HigherWearer( to, prefixes[i].Id, null ) is null ) give.Add( JsonValue.Create( prefixes[i].Id ) );
		}

		root["prefixes"] = full;
		root["all"] = all;
		root["give"] = give;
		root["ranks"] = Ranks( catalog, to );
		root["players"] = Players( host );
		root["overrides"] = JsonValue.Create( catalog.Users().Count );
		return root.ToJsonString();
	}

	static JsonArray Ranks( SuperuserPrefixCatalog catalog, Connection to )
	{
		var groups = catalog.Groups();
		var ranks = groups.Keys.ToList();
		ranks.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var array = new JsonArray();
		foreach ( var rank in ranks )
		{
			var item = new JsonObject();
			item["rank"] = JsonValue.Create( rank );
			item["prefix"] = JsonValue.Create( groups[rank] );
			item["mine"] = JsonValue.Create( Superuser.RankBelow( to, rank ) );
			array.Add( item );
		}

		return array;
	}

	static JsonArray Players( SuperuserPrefixesHost host )
	{
		var array = new JsonArray();
		foreach ( var connection in Connection.All )
		{
			if ( array.Count >= MostPlayers ) break;
			if ( connection.IsDedicatedServer ) continue;
			var steamId = connection.SteamId.ToString();
			if ( !SuperuserSteamId.IsValid( steamId ) ) continue;
			var item = new JsonObject();
			item["steamId"] = JsonValue.Create( steamId );
			item["name"] = JsonValue.Create( connection.DisplayName ?? "" );
			item["own"] = JsonValue.Create( host.Book.Catalog.UserPrefix( steamId ) ?? "" );
			item["worn"] = JsonValue.Create( host.Wears( connection, steamId ) ?? "" );
			array.Add( item );
		}

		return array;
	}
}

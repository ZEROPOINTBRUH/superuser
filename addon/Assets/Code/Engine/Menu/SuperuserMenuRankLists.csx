/// <summary>
/// Ranks for the admin menu: every rank (owner and player included, highest immunity first), one rank in full, the
/// players holding rank data, one player's direct entries, and permission keys (all, or as one rank sees them). Seen
/// only by staff who assign ranks (admin.ranks.manage), explain permissions (admin.permissions.explain), or owners.
/// </summary>
public static class SuperuserMenuRankLists
{
	public static JsonObject Answer( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		var owner = state.Resolver.RankGroup( actor ) == SuperuserGroup.OwnerId;
		if ( !owner && !state.Has( actor, SuperuserPermissions.RanksManage ) && !state.Has( actor, SuperuserPermissions.PermissionsExplain ) )
			return SuperuserMenuJson.Failed( "You can't see the ranks." );
		string list = request.List;
		switch ( list )
		{
			case "ranks": return Ranks( state, request );
			case "rank": return Rank( state, request.Key );
			case "members": return Members( state, request );
			case "user": return User( state, request.Key );
			case "permissions": return Permissions( state, request, false );
		}

		return Permissions( state, request, true );
	}

	static JsonObject Ranks( SuperuserHostState state, SuperuserMenuRequest request )
	{
		var ids = Ids( state );
		var matches = new List<string>();
		foreach ( var id in ids )
			if ( request.Search == "" || id.Contains( request.Search.ToLowerInvariant() ) ) matches.Add( id );
		var counts = Counts( state );
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( Summary( state, matches[i], counts, false ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	static JsonObject Rank( SuperuserHostState state, string id )
	{
		if ( id != SuperuserGroup.OwnerId && state.Data.Ranks.Group( id ) is null ) return SuperuserMenuJson.Failed( $"There is no rank '{id}'." );
		return SuperuserMenuJson.One( Summary( state, id, Counts( state ), true ) );
	}

	// Owner first, then the groups by immunity (highest first), by id on a tie
	static List<string> Ids( SuperuserHostState state )
	{
		var groups = state.Data.Ranks.Groups();
		groups.Sort( ( a, b ) => a.Immunity != b.Immunity ? b.Immunity.CompareTo( a.Immunity ) : string.CompareOrdinal( a.Id, b.Id ) );
		var ids = new List<string> { SuperuserGroup.OwnerId };
		foreach ( var group in groups ) ids.Add( group.Id );
		return ids;
	}

	// How many players hold each group (owners counted under owner)
	static Dictionary<string, int> Counts( SuperuserHostState state )
	{
		var counts = new Dictionary<string, int>();
		counts[SuperuserGroup.OwnerId] = state.Data.Owners.Count;
		foreach ( var user in state.Data.Ranks.Users() )
			foreach ( var group in user.Groups() ) counts[group] = (counts.ContainsKey( group ) ? counts[group] : 0) + 1;
		return counts;
	}

	static JsonObject Summary( SuperuserHostState state, string id, Dictionary<string, int> counts, bool full )
	{
		var group = state.Data.Ranks.Group( id );
		var json = new JsonObject();
		json["id"] = JsonValue.Create( id );
		json["title"] = JsonValue.Create( SuperuserMenuJson.Title( id ) );
		json["immunity"] = JsonValue.Create( group is null ? SuperuserOwners.OwnerImmunity : group.Immunity );
		json["effectiveImmunity"] = JsonValue.Create( group is null ? SuperuserOwners.OwnerImmunity : state.Resolver.GroupLevel( id ) );
		json["parents"] = SuperuserMenuJson.Texts( group is null ? new List<string>() : group.Parents() );
		json["members"] = JsonValue.Create( id == SuperuserRanks.PlayerGroup ? 0 : counts.ContainsKey( id ) ? counts[id] : 0 );
		if ( !full ) return json;
		json["allowed"] = SuperuserMenuJson.Texts( Entries( group is null ? null : group.Permissions, SuperuserPermissionEffect.Allow ) );
		json["denied"] = SuperuserMenuJson.Texts( Entries( group is null ? null : group.Permissions, SuperuserPermissionEffect.Deny ) );
		var limits = state.Data.Punishment.Limits;
		var ban = limits.Limit( id, SuperuserModerationKind.Ban );
		var gag = limits.Limit( id, SuperuserModerationKind.VoiceGag );
		json["banLimit"] = JsonValue.Create( ban is null ? "" : ban.Text() );
		json["gagLimit"] = JsonValue.Create( gag is null ? "" : gag.Text() );
		return json;
	}

	static List<string> Entries( SuperuserPermissionEntries entries, SuperuserPermissionEffect effect )
	{
		var keys = new List<string>();
		if ( entries is null ) return keys;
		foreach ( var key in entries.Keys() )
			if ( entries.Effect( key ) == effect ) keys.Add( key );
		keys.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return keys;
	}

	// Players with rank data in a rank ("" every one, "owner" the owners), by name
	static JsonObject Members( SuperuserHostState state, SuperuserMenuRequest request )
	{
		var key = request.Key;
		var ids = new List<string>();
		if ( key == "" || key == SuperuserGroup.OwnerId ) ids.AddRange( state.Data.Owners.Ids() );
		if ( key != SuperuserGroup.OwnerId )
		{
			if ( key != "" && state.Data.Ranks.Group( key ) is null ) return SuperuserMenuJson.Failed( $"There is no rank '{key}'." );
			foreach ( var user in state.Data.Ranks.Users() )
				if ( (key == "" || user.Groups().Contains( key )) && !ids.Contains( user.SteamId ) ) ids.Add( user.SteamId );
		}

		var matches = new List<string>();
		foreach ( var id in ids )
			if ( SuperuserMenuJson.Matches( request.Search, SuperuserMenuJson.Name( state, id ), id ) ) matches.Add( id );
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( Member( state, matches[i], false ) );
		return SuperuserMenuJson.Page( items, matches.Count );
	}

	static JsonObject User( SuperuserHostState state, string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) return SuperuserMenuJson.Failed( "Name a player by Steam ID." );
		return SuperuserMenuJson.One( Member( state, steamId, true ) );
	}

	static JsonObject Member( SuperuserHostState state, string steamId, bool full )
	{
		var user = state.Data.Ranks.User( steamId );
		var json = new JsonObject();
		json["steamId"] = JsonValue.Create( steamId );
		json["name"] = JsonValue.Create( SuperuserMenuJson.Name( state, steamId ) );
		json["rank"] = JsonValue.Create( state.Data.Owners.Contains( steamId ) ? SuperuserGroup.OwnerId : user is null || user.Groups().Count == 0 ? SuperuserRanks.PlayerGroup : user.Groups()[0] );
		json["expires"] = JsonValue.Create( SuperuserMenuPlayerLists.RankEnds( state, steamId ) );
		json["direct"] = JsonValue.Create( user is null ? 0 : user.Permissions.Count );
		if ( !full ) return json;
		json["allowed"] = SuperuserMenuJson.Texts( Entries( user is null ? null : user.Permissions, SuperuserPermissionEffect.Allow ) );
		json["denied"] = SuperuserMenuJson.Texts( Entries( user is null ? null : user.Permissions, SuperuserPermissionEffect.Deny ) );
		return json;
	}

	// Every permission key (Superuser's and running modules'); with a rank, how that rank sees each; granted: only those it sets or inherits
	static JsonObject Permissions( SuperuserHostState state, SuperuserMenuRequest request, bool granted )
	{
		var rank = request.Key;
		if ( rank != "" && rank != SuperuserGroup.OwnerId && state.Data.Ranks.Group( rank ) is null ) return SuperuserMenuJson.Failed( $"There is no rank '{rank}'." );
		var keys = state.KnownPermissions();
		var search = request.Search.ToLowerInvariant();
		var matches = new List<string>();
		var effects = new List<string>();
		foreach ( var key in keys )
		{
			var effect = rank == "" ? "" : Effect( state, rank, key );
			var category = state.PermissionCategory( key ).ToLowerInvariant();
			var title = state.PermissionTitle( key ).ToLowerInvariant();
			if ( (granted && effect == "") || (search != "" && !key.Contains( search ) && !category.Contains( search ) && !title.Contains( search )) ) continue;
			matches.Add( key );
			effects.Add( effect );
		}

		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ )
		{
			var json = new JsonObject();
			json["key"] = JsonValue.Create( matches[i] );
			json["title"] = JsonValue.Create( state.PermissionTitle( matches[i] ) );
			json["category"] = JsonValue.Create( state.PermissionCategory( matches[i] ) );
			json["description"] = JsonValue.Create( SuperuserMenuPermissionText.Describe( matches[i] ) );
			json["module"] = JsonValue.Create( state.PermissionOwner( matches[i] ) );
			json["effect"] = JsonValue.Create( effects[i] );
			items.Add( json );
		}

		return SuperuserMenuJson.Page( items, matches.Count );
	}

	// "allow"/"deny" set on the rank itself, "allow:<rank>"/"deny:<rank>" inherited (a deny anywhere wins), "" none
	static string Effect( SuperuserHostState state, string rank, string key )
	{
		if ( rank == SuperuserGroup.OwnerId ) return "allow";
		var own = state.Data.Ranks.Group( rank ).Permissions.Effect( key );
		if ( own == SuperuserPermissionEffect.Deny ) return "deny";
		var inherited = "";
		foreach ( var ancestor in state.Data.Ranks.Ancestors( rank ) )
		{
			if ( ancestor == rank ) continue;
			var effect = state.Data.Ranks.Group( ancestor ).Permissions.Effect( key );
			if ( effect == SuperuserPermissionEffect.Deny ) return "deny:" + ancestor;
			if ( effect == SuperuserPermissionEffect.Allow && inherited == "" ) inherited = "allow:" + ancestor;
		}

		return own == SuperuserPermissionEffect.Allow ? "allow" : inherited;
	}
}

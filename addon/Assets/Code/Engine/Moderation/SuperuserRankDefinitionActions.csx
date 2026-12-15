/// <summary>
/// Owners change the rank definitions (/group: create, delete, immunity, parents, allow, deny, unset, limit; /user:
/// a player's direct allow, deny or unset), journaled before they take effect; anyone with admin.permissions.explain
/// asks why a player has a key or not (/explain). Rank assignment itself is /rank.
/// </summary>
public static class SuperuserRankDefinitionActions
{
	const int MaximumParts = 4;

	public static SuperuserCommandResult Group( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var may = state.Resolver.MayEditRanks( actor );
		if ( !may.IsAllowed ) return SuperuserCommandResult.Refused( "denied", may.Reason );
		var action = arguments.Text( "action" );
		var id = arguments.Text( "rank" ).ToLowerInvariant();
		var rest = arguments.Has( "value" ) ? arguments.Text( "value" ).Trim() : "";
		var group = state.Data.Ranks.Group( id );
		if ( action == "restore" ) return Restore( state, host, id, group );
		if ( action != "create" && action != "limit" && group is null ) return SuperuserCommandResult.Refused( "notfound", $"There is no rank '{id}'." );
		SuperuserRankEdit edit;
		string done;
		switch ( action )
		{
			case "create":
				if ( group is not null || id == SuperuserGroup.OwnerId ) return SuperuserCommandResult.Refused( "conflict", $"Rank '{id}' already exists." );
				edit = Create( id, rest );
				done = $"Created rank '{id}'.";
				break;
			case "delete": return Delete( state, host, id, group );
			case "immunity":
				edit = Immunity( rest ) < 0 ? null : SuperuserRankEdit.Of( group ).WithImmunity( Immunity( rest ) );
				done = $"Rank '{id}' has immunity {rest} now.";
				break;
			case "parents":
				edit = Parents( rest ) is null ? null : SuperuserRankEdit.Of( group ).WithParents( Parents( rest ) );
				done = $"Rank '{id}' inherits {(rest == "none" ? "nothing" : rest)} now.";
				break;
			case "limit": return Limit( state, host, id, rest );
			default: return Entry( state, host, SuperuserRankEdit.Of( group ), action, id, rest );
		}

		if ( edit is null ) return SuperuserCommandResult.Refused( "invalid", Usage( action ) );
		return Commit( state, host, edit, done );
	}

	// create <id> <immunity> <parents|none>
	static SuperuserRankEdit Create( string id, string rest )
	{
		var parts = Words( rest );
		if ( parts.Count != 2 || Immunity( parts[0] ) < 0 ) return null;
		var parents = Parents( parts[1] );
		return parents is null ? null : SuperuserRankEdit.Define( id, Immunity( parts[0] ), parents, new List<string>(), new List<string>() );
	}

	const int MostDeleted = 64;

	// The rank goes; its definition and limits are kept so the Undo, one /group restore, makes it again whole
	static SuperuserCommandResult Delete( SuperuserHostState state, SuperuserHost host, string id, SuperuserGroup group )
	{
		var restore = new List<SuperuserRankEdit> { SuperuserRankEdit.Of( group ) };
		foreach ( var kind in new[] { SuperuserModerationKind.Ban, SuperuserModerationKind.VoiceGag } )
		{
			var limit = state.Data.Punishment.Limits.Limit( id, kind );
			if ( limit is not null ) restore.Add( SuperuserRankEdit.Limit( id, kind, limit.Text() ) );
		}

		var refused = state.Commit( SuperuserJournalChange.Edit( SuperuserRankEdit.Delete( id ) ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		if ( state.DeletedRanks.Count >= MostDeleted && !state.DeletedRanks.ContainsKey( id ) ) state.DeletedRanks.Clear();
		state.DeletedRanks[id] = restore;
		return SuperuserCommandResult.Undoable( $"Deleted rank '{id}'.", "group restore " + id );
	}

	static SuperuserCommandResult Restore( SuperuserHostState state, SuperuserHost host, string id, SuperuserGroup group )
	{
		if ( group is not null ) return SuperuserCommandResult.Refused( "conflict", $"Rank '{id}' already exists." );
		if ( !state.DeletedRanks.ContainsKey( id ) )
			return SuperuserCommandResult.Refused( "notfound", $"Rank '{id}' wasn't deleted since the server started, so it can't be brought back." );
		foreach ( var edit in state.DeletedRanks[id] )
		{
			var refused = state.Commit( SuperuserJournalChange.Edit( edit ) );
			if ( refused is not null ) return refused;
		}

		state.DeletedRanks.Remove( id );
		state.Rebuild( host );
		return SuperuserCommandResult.Success( $"Rank '{id}' is back with its permissions and limits." );
	}

	static int Immunity( string text )
	{
		var value = 0;
		if ( text.Length < 1 || text.Length > 2 ) return -1;
		foreach ( var character in text )
		{
			if ( character < '0' || character > '9' ) return -1;
			value = value * 10 + (character - '0');
		}

		return value;
	}

	// "a,b" or "none"; null when malformed
	static List<string> Parents( string text )
	{
		var parents = new List<string>();
		if ( text == "none" ) return parents;
		foreach ( var part in text.Split( ',' ) )
		{
			var parent = part.Trim().ToLowerInvariant();
			if ( !SuperuserKey.IsValid( parent ) || parents.Count >= SuperuserGroup.MaximumParents ) return null;
			if ( !parents.Contains( parent ) ) parents.Add( parent );
		}

		return parents;
	}

	static SuperuserCommandResult Entry( SuperuserHostState state, SuperuserHost host, SuperuserRankEdit current, string action, string id, string key )
	{
		if ( !SuperuserKey.IsValid( key ) ) return SuperuserCommandResult.Refused( "invalid", Usage( action ) );
		var edit = action == "allow" ? current.Allow( key ) : action == "deny" ? current.Deny( key ) : current.Unset( key );
		var verb = action == "allow" ? "allows" : action == "deny" ? "denies" : "no longer sets";
		return Commit( state, host, edit, $"Rank '{id}' {verb} {key} now." );
	}

	// limit <id> ban|gag <length|none>
	static SuperuserCommandResult Limit( SuperuserHostState state, SuperuserHost host, string id, string rest )
	{
		var parts = Words( rest );
		if ( parts.Count != 2 || (parts[0] != "ban" && parts[0] != "gag") ) return SuperuserCommandResult.Refused( "invalid", Usage( "limit" ) );
		var kind = parts[0] == "ban" ? SuperuserModerationKind.Ban : SuperuserModerationKind.VoiceGag;
		var length = parts[1] == "none" ? "" : parts[1];
		var done = length == "" ? $"Rank '{id}' has no {parts[0]} limit now." : $"Rank '{id}' may {parts[0]} for at most {length} now.";
		return Commit( state, host, SuperuserRankEdit.Limit( id, kind, length ), done );
	}

	/// <summary>/user allow|deny|unset &lt;player&gt; &lt;key&gt;: a key allowed or denied to one player directly (owners).</summary>
	public static SuperuserCommandResult User( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var may = state.Resolver.MayEditRanks( actor );
		if ( !may.IsAllowed ) return SuperuserCommandResult.Refused( "denied", may.Reason );
		var action = arguments.Text( "action" );
		var target = arguments.Player( "target" );
		var key = arguments.Text( "key" ).ToLowerInvariant();
		if ( !SuperuserKey.IsValid( key ) ) return SuperuserCommandResult.Refused( "invalid", $"'{key}' isn't a permission key." );
		var effect = action == "allow" ? SuperuserPermissionEffect.Allow : action == "deny" ? SuperuserPermissionEffect.Deny : SuperuserPermissionEffect.Unset;
		var verb = action == "allow" ? "is allowed" : action == "deny" ? "is denied" : "has no direct entry for";
		return Commit( state, host, SuperuserRankEdit.Grant( target, key, effect ), $"{state.Who( target )} {verb} {key} now." );
	}

	/// <summary>/explain &lt;player&gt; &lt;key&gt;: "Allowed: …" or "Denied: …" with the resolver's reason.</summary>
	public static SuperuserCommandResult Explain( SuperuserHostState state, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var key = arguments.Text( "key" ).ToLowerInvariant();
		var decision = state.Resolver.Explain( target, key );
		return SuperuserCommandResult.Success( (decision.IsAllowed ? "Allowed: " : "Denied: ") + decision.Reason );
	}

	static SuperuserCommandResult Commit( SuperuserHostState state, SuperuserHost host, SuperuserRankEdit edit, string done )
	{
		var refused = state.Commit( SuperuserJournalChange.Edit( edit ) );
		if ( refused is not null ) return refused;
		state.Rebuild( host );
		return SuperuserCommandResult.Success( done );
	}

	static string Usage( string action )
	{
		switch ( action )
		{
			case "create": return "Use: /group create <rank> <immunity 0-99> <parents, comma separated, or none>.";
			case "immunity": return "Use: /group immunity <rank> <0-99>.";
			case "parents": return "Use: /group parents <rank> <parents, comma separated, or none>.";
			case "limit": return "Use: /group limit <rank> ban|gag <length or none>.";
		}

		return $"Use: /group {action} <rank> <permission key>.";
	}

	// The words of a line, empty ones dropped (at most a few)
	static List<string> Words( string text )
	{
		var words = new List<string>();
		foreach ( var part in text.Split( ' ' ) )
			if ( part != "" && words.Count <= MaximumParts ) words.Add( part );
		return words;
	}
}

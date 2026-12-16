/// <summary>
/// <c>/prefix set &lt;player&gt; &lt;prefix&gt;</c> and <c>/prefix clear &lt;player&gt;</c>: a player's own prefix, which beats
/// their rank's. The player is named as everywhere (an online player's exact name, or a Steam ID, online or not); the
/// caller needs prefixes.assign over them by rank (never themself: players can't set their own prefix), and may hand
/// out only prefixes no rank at or above theirs wears (no one is made to look like staff above them). The player is
/// named in the audit.
/// </summary>
public static class SuperuserPrefixesPlayerCommands
{
	public static void Run( SuperuserPrefixesHost host, Connection caller, bool set )
	{
		var steamId = Target( Superuser.ArgText( "target" ) );
		if ( steamId is null ) return;
		Superuser.Target( steamId );
		var id = Superuser.HasArg( "value" ) ? Superuser.ArgText( "value" ).Trim().ToLowerInvariant() : "";
		if ( Superuser.HasArg( "more" ) || (set && id == "") || (!set && id != "") )
		{
			Superuser.Refuse( "invalid", set ? "Usage: /prefix set <player> <prefix>" : "Usage: /prefix clear <player>" );
			return;
		}

		var refusal = Refusal( caller, steamId );
		if ( refusal is not null )
		{
			Superuser.Refuse( "denied", refusal );
			return;
		}
		var catalog = host.Book.Catalog;
		if ( set && catalog.Find( id ) is null )
		{
			Superuser.Refuse( "notfound", $"There is no prefix called '{SuperuserPrefixesHost.Bounded( id )}'. /prefixes lists them." );
			return;
		}

		var higher = set ? host.HigherWearer( caller, id, null ) : null;
		if ( higher is not null )
		{
			Superuser.Refuse( "denied", $"{id} is the {higher} rank's prefix: {SuperuserPrefixesCommands.Only( higher ).ToLowerInvariant()} can hand it out." );
			return;
		}

		var before = catalog.UserPrefix( steamId );
		if ( before == (set ? id : null) )
		{
			Superuser.Refuse( "nochange", set ? $"They already wear {id} as their own." : "They have no prefix of their own." );
			return;
		}

		var catalogBefore = SuperuserPrefixesFormat.WriteCatalog( catalog );
		var historyBefore = host.Book.WriteHistory();
		try
		{
			catalog.AssignUser( steamId, set ? id : null );
		}
		catch ( Exception e )
		{
			host.Revert( catalogBefore, historyBefore );
			Superuser.Refuse( "invalid", e.Message );
			return;
		}

		if ( !SuperuserPrefixesCommands.Saved( host, false, catalogBefore, historyBefore ) ) return;
		var who = Who( steamId );
		SuperuserPrefixesCommands.Done( set ? $"{who} now wears {SuperuserPrefixesCommands.Shown( catalog, id )}." : $"{who} wears their rank's prefix again.",
			before is null ? $"prefix clear {steamId}" : $"prefix set {steamId} {before}" );
	}

	// The Steam ID the text names, parsed as any player argument; null (refused) when it names nobody
	static string Target( string text )
	{
		var descriptor = new SuperuserCommandDescriptor( "prefix", SuperuserPrefixesModule.AssignPermission, "Whose prefix.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "player", "Whose prefix.", SuperuserTargetPolicy.PunitiveAnyPlayer ) );
		var result = SuperuserArgumentParser.Parse( descriptor, new List<string> { text }, Online() );
		if ( result.IsSuccess ) return result.Arguments.Player( "player" );
		Superuser.Refuse( "notfound", result.Error );
		return null;
	}

	static List<SuperuserPlayerCandidate> Online()
	{
		var players = new List<SuperuserPlayerCandidate>();
		foreach ( var connection in Connection.All )
		{
			if ( players.Count >= SuperuserArgumentParser.MaximumOnlinePlayers ) break;
			var id = connection.SteamId.ToString();
			if ( !connection.IsDedicatedServer && SuperuserSteamId.IsValid( id ) ) players.Add( new SuperuserPlayerCandidate( id, connection.DisplayName ) );
		}

		return players;
	}

	static string Refusal( Connection caller, string steamId )
	{
		if ( caller is null ) return null;
		return !Superuser.Has( caller, SuperuserPrefixesModule.AssignPermission ) ? "You can't do that: giving players prefixes needs prefixes.assign."
			: caller.SteamId.ToString() == steamId ? "You can't set your own prefix: another staff member sets it, or your rank's prefix shows."
			: !Superuser.MayAct( caller, SuperuserPrefixesModule.AssignPermission, steamId ) ? "You can't change that player's prefix: their rank is as high as yours or higher."
			: null;
	}

	// A single bounded picker, not the editor's full state or a subscription to its live updates.
	public static string Choices( SuperuserPrefixesHost host, Connection caller, string steamId )
	{
		var item = new JsonObject();
		var problem = Refusal( caller, steamId ) ?? host.Refusal();
		if ( problem is not null ) item["problem"] = JsonValue.Create( problem );
		else
		{
			var catalog = host.Book.Catalog;
			var own = catalog.UserPrefix( steamId ) ?? "";
			item["own"] = JsonValue.Create( own );
			item["shown"] = JsonValue.Create( SuperuserPrefixesCommands.Shown( catalog, own ) );
			var choices = new JsonArray();
			foreach ( var prefix in catalog.Prefixes() )
			{
				if ( host.HigherWearer( caller, prefix.Id, null ) is not null ) continue;
				var choice = new JsonObject();
				choice["id"] = JsonValue.Create( prefix.Id );
				choice["label"] = JsonValue.Create( prefix.Tag != "" ? prefix.Tag : prefix.Name );
				choices.Add( choice );
			}
			item["choices"] = choices;
		}
		var root = new JsonObject();
		root["count"] = JsonValue.Create( 1 );
		var items = new JsonArray();
		items.Add( item );
		root["items"] = items;
		return root.ToJsonString();
	}

	static string Who( string steamId )
	{
		foreach ( var connection in Connection.All )
			if ( connection.SteamId.ToString() == steamId ) return connection.DisplayName;
		return steamId;
	}
}

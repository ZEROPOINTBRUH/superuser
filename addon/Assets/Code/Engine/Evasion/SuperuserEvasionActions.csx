/// <summary>
/// /evasion on the host: "/evasion &lt;player&gt;" shows a player's latest ban-evasion score with its evidence and what
/// was seen of them; "/evasion link|unlink|reset &lt;player&gt; [banned account]" confirms a match (the accounts count
/// as one from then on), dismisses it (never scored or alerted again for that pair) or forgets either decision. The
/// banned account defaults to the one the player's latest score points to. Decisions are journaled, with Undo.
/// </summary>
public static class SuperuserEvasionActions
{
	const int ListedValues = 8;

	/// <summary>
	/// The dispatcher already checked that <c>actor</c> may act on the named player and account (rank and immunity);
	/// a banned account taken from the player's score is checked here and added to the audited targets.
	/// </summary>
	public static SuperuserCommandResult Run( SuperuserHostState state, string actor, SuperuserDispatch dispatch )
	{
		var arguments = dispatch.Arguments;
		var what = arguments.Text( "what" ).Trim();
		var verb = what.ToLowerInvariant();
		if ( verb != "link" && verb != "unlink" && verb != "reset" ) return Show( state, actor, what, arguments.Has( "player" ) );
		if ( !arguments.Has( "player" ) ) return SuperuserCommandResult.Refused( "invalid", $"Name the player: /evasion {verb} <player> [banned account]." );
		var player = arguments.Player( "player" );
		var account = arguments.Has( "account" ) ? arguments.Player( "account" ) : Pointed( state, player );
		if ( account == "" ) return SuperuserCommandResult.Refused( "invalid", $"{state.Who( player )} has no score pointing to a banned account; name it: /evasion {verb} <player> <banned account>." );
		if ( account == player ) return SuperuserCommandResult.Refused( "invalid", "An account can't be linked to itself." );
		if ( !arguments.Has( "account" ) )
		{
			var decision = state.Resolver.MayAct( actor, SuperuserPermissions.EvasionReview, account );
			if ( !decision.IsAllowed ) return SuperuserCommandResult.Refused( "denied", decision.Reason );
			dispatch.Targets.Add( account );
		}

		return Decide( state, verb, player, account );
	}

	// "/evasion <player>": the player by name or Steam ID, read-only (no immunity check)
	static SuperuserCommandResult Show( SuperuserHostState state, string actor, string what, bool extra )
	{
		if ( extra ) return SuperuserCommandResult.Refused( "invalid", "Use /evasion <player>, or /evasion link|unlink|reset <player> [banned account]." );
		var shape = new SuperuserCommandDescriptor( "evasion", SuperuserPermissions.EvasionReview, "Ban evasion.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Player( "player", "The player: their exact name, or a Steam ID.", SuperuserTargetPolicy.AnyPlayer ) );
		var parsed = SuperuserArgumentParser.Parse( shape, new List<string> { what }, state.Candidates( actor ) );
		if ( !parsed.IsSuccess ) return SuperuserCommandResult.Refused( "invalid", parsed.Error + Choices( parsed ) );
		return Shown( state, parsed.Arguments.Player( "player" ) );
	}

	static SuperuserCommandResult Decide( SuperuserHostState state, string verb, string player, string account )
	{
		var identities = state.Data.Identities;
		var stored = identities.Find( player );
		var linked = stored is not null && stored.IsLinked( account );
		var dismissed = stored is not null && stored.IsDismissed( account );
		var before = linked ? "link" : dismissed ? "unlink" : "reset";
		if ( before == verb ) return SuperuserCommandResult.Refused( "nochange", $"{Pair( state, player, account )} is already {Decided( verb )}." );

		var refused = state.Commit( SuperuserJournalChange.Evasion( SuperuserEvasionChanges.Link( player, account, verb ) ) );
		if ( refused is not null ) return refused;
		state.Evasion.Rescore( state, player );
		state.Evasion.Rescore( state, account );
		var undo = $"evasion {before} {player} {account}";
		return SuperuserCommandResult.Undoable( $"{Pair( state, player, account )} are now {Decided( verb )}.{Effect( verb )}", undo );
	}

	static SuperuserCommandResult Shown( SuperuserHostState state, string player )
	{
		var lines = new List<string>();
		var result = state.Evasion.Result( player );
		if ( result is not null )
		{
			lines.Add( $"Ban evasion for {state.Who( player )}: {result.Summary}" );
			foreach ( var row in result.Evidence ) lines.Add( $"  +{row.Points} {row.Text}" );
		}

		var identity = state.Data.Identities.Find( player );
		if ( identity is null && result is null ) return SuperuserCommandResult.Refused( "notfound", $"Nothing was seen of {state.Who( player )} yet; they are scored when they join." );
		var scoring = state.Evasion.IsScoring( player ) || state.Evasion.Rescore( state, player );
		if ( result is null ) lines.Add( $"{state.Who( player )} wasn't scored since the server started" + (scoring ? "; scoring now, ask again in a moment." : ".") );
		if ( identity is not null ) Seen( state, identity, lines );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	// What was seen of them: names, how many tokens and addresses (never the hashes), the lender, staff decisions
	static void Seen( SuperuserHostState state, SuperuserEvasionIdentity identity, List<string> lines )
	{
		var all = identity.Names();
		var names = new List<string>();
		for ( var i = all.Count - 1; i >= 0 && names.Count < ListedValues; i-- ) names.Add( all[i] );
		var seen = identity.LastSeen == 0 ? "never seen joining" : "last seen " + SuperuserUtc.Text( identity.LastSeen );
		lines.Add( $"Seen: {seen}; names {string.Join( ", ", names )}; {identity.Tokens().Count} client token(s), {identity.Ips().Count} IP address(es), {identity.Subnets().Count} network(s) (hashed)." );
		var owners = identity.FamilyOwners();
		if ( owners.Count > 0 ) lines.Add( "Family-shared by: " + Accounts( state, owners ) );
		var links = identity.Links();
		if ( links.Count > 0 ) lines.Add( "Linked to: " + Accounts( state, links ) );
		var dismissed = identity.Dismissed();
		if ( dismissed.Count > 0 ) lines.Add( "Dismissed: " + Accounts( state, dismissed ) );
		if ( identity.Pinned ) lines.Add( "Banned: kept however long ago it was seen." );
	}

	static string Accounts( SuperuserHostState state, List<string> ids )
	{
		var named = new List<string>();
		foreach ( var id in ids.Take( ListedValues ) ) named.Add( state.Who( id ) );
		return string.Join( ", ", named );
	}

	// The banned account the player's latest score points to; "" when none
	static string Pointed( SuperuserHostState state, string player )
	{
		var result = state.Evasion.Result( player );
		return result is null ? "" : result.BannedSteamId;
	}

	static string Pair( SuperuserHostState state, string player, string account ) => $"{state.Who( player )} and {state.Who( account )}";

	static string Decided( string verb )
	{
		if ( verb == "link" ) return "linked (one person)";
		if ( verb == "unlink" ) return "dismissed (not the same person)";
		return "undecided";
	}

	static string Effect( string verb )
	{
		if ( verb == "link" ) return " Their joins now score as alts of each other.";
		if ( verb == "unlink" ) return " This pair is never scored or alerted again.";
		return " Scoring weighs this pair by its signals again.";
	}

	static string Choices( SuperuserParseResult parsed )
	{
		if ( parsed.PlayerChoices.Count == 0 ) return "";
		var names = new List<string>();
		foreach ( var choice in parsed.PlayerChoices ) names.Add( $"{choice.DisplayName} ({choice.SteamId})" );
		return " Did you mean: " + string.Join( ", ", names ) + "?";
	}
}

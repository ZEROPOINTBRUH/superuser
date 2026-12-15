/// <summary>Typed arguments: players, durations, numbers and choices parse to values or plain-word errors.</summary>
public static class SuperuserArgumentParserTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var online = new List<SuperuserPlayerCandidate>
		{
			new SuperuserPlayerCandidate( "76561199000000003", "Bob" ),
			new SuperuserPlayerCandidate( "76561199000000002", "bob" ),
			new SuperuserPlayerCandidate( "76561199000000001", "Alice" ),
			new SuperuserPlayerCandidate( "76561199000000009", "76561199000000003" ),
		};

		var ban = new SuperuserCommandDescriptor( "ban", "players.ban", "Bans a player.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ban.", SuperuserTargetPolicy.PunitiveAnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() );

		var parsed = Parse( ban, "alice 2h spamming the  chat", online );
		Check( failures, "ban by name", parsed.IsSuccess && parsed.Arguments.Player( "target" ) == "76561199000000001"
			&& parsed.Arguments.Duration( "length" ).Seconds == 7200 && parsed.Arguments.Text( "reason" ) == "spamming the chat" );

		parsed = Parse( ban, "76561199999999999 perm", online );
		Check( failures, "offline Steam ID, permanent, no reason", parsed.IsSuccess && parsed.Arguments.Player( "target" ) == "76561199999999999"
			&& parsed.Arguments.Duration( "length" ).IsPermanent && !parsed.Arguments.Has( "reason" ) );

		parsed = Parse( ban, "BOB 1d", online );
		Check( failures, "ambiguous name offers both by Steam ID", !parsed.IsSuccess && parsed.PlayerChoices.Count == 2
			&& parsed.PlayerChoices[0].SteamId == "76561199000000002" && parsed.Error == "'target': 2 players are named 'BOB'. Use a Steam ID." );
		Check( failures, "missing argument names it with the usage",
			Parse( ban, "alice", online ).Error == "Missing 'length'. Usage: ban <target> <length> [reason...]" );

		var kick = new SuperuserCommandDescriptor( "kick", "players.kick", "Kicks a player.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to kick.", SuperuserTargetPolicy.PunitiveOnlinePlayer ) );
		Check( failures, "online-only target refuses an offline Steam ID",
			Parse( kick, "76561199999999999", online ).Error == "'target': no player with Steam ID 76561199999999999 is online." );
		parsed = Parse( kick, "76561199000000003", online );
		Check( failures, "a name that is someone else's Steam ID offers both", !parsed.IsSuccess && parsed.PlayerChoices.Count == 2
			&& parsed.PlayerChoices[0].SteamId == "76561199000000009" && parsed.PlayerChoices[1].SteamId == "76561199000000003" );
		Check( failures, "token lists from forms are checked", SuperuserArgumentParser.Parse( kick, new List<string> { null }, online ).Error == "A command token is missing or too long." );

		var tune = new SuperuserCommandDescriptor( "tune", "server.tune", "Tunes something.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "slots", "Player slots." ).Between( 1, 64 ) )
			.Argument( SuperuserArgumentDescriptor.Number( "scale", "Scale." ).Between( 0, 2.5 ) )
			.Argument( SuperuserArgumentDescriptor.Choice( "mode", "Mode.", new List<string> { "Strict", "lenient" } ) );
		parsed = Parse( tune, "64 2.5 STRICT", online );
		Check( failures, "numbers and choice as declared", parsed.IsSuccess && parsed.Arguments.Integer( "slots" ) == 64
			&& parsed.Arguments.Number( "scale" ) == 2.5 && parsed.Arguments.Text( "mode" ) == "Strict" );
		Check( failures, "integer bounds", Parse( tune, "65 1 strict", online ).Error == "'slots' must be a whole number from 1 to 64." );
		Check( failures, "number refuses exponents and commas", Parse( tune, "1 1e0 strict", online ).Error == "'scale' must be a number from 0 to 2.5."
			&& !Parse( tune, "1 1,5 strict", online ).IsSuccess );
		var wide = new SuperuserCommandDescriptor( "wide", "server.wide", "Takes a large count.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Integer( "count", "Count." ).Between( 0, 9007199254740992d ) );
		Check( failures, "integer bounds don't round past 2^53", !Parse( wide, "9007199254740993", online ).IsSuccess
			&& Parse( wide, "9007199254740992", online ).IsSuccess );

		var set = new SuperuserCommandDescriptor( "set", "settings.edit", "Sets a value.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Text( "key", "Key." ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "value", "Value." ) );
		parsed = Parse( set, "exempt \"\"", online );
		Check( failures, "quoted empty remainder parses as empty string", parsed.IsSuccess && parsed.Arguments.Text( "key" ) == "exempt"
			&& parsed.Arguments.Text( "value" ) == "" );
		Check( failures, "missing remainder still errors", !Parse( set, "exempt", online ).IsSuccess );

		CheckDuration( failures, "30m", 1800 );
		CheckDuration( failures, "7D", 604800 );
		CheckDuration( failures, "0m", -1 );
		CheckDuration( failures, "05m", -1 );
		CheckDuration( failures, "10x", -1 );
		CheckDuration( failures, "999999999999999999w", -1 );
		return failures;
	}
	static SuperuserParseResult Parse( SuperuserCommandDescriptor command, string line, List<SuperuserPlayerCandidate> online )
		=> SuperuserArgumentParser.Parse( command, SuperuserTokenizer.Tokenize( line ).Tokens, online );

	// expected -1: refused
	static void CheckDuration( List<string> failures, string text, long expected )
	{
		var duration = SuperuserDuration.Parse( text );
		var seconds = duration is null ? -1 : duration.Seconds;
		Check( failures, "duration " + text + " gave " + seconds, seconds == expected );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ArgumentParser: " + what );
	}
}

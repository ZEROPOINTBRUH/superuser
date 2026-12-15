/// <summary>Completing a ban line as an admin types it: command name, a quoted player name, a duration, then reason help.</summary>
public static class SuperuserCompletionTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var catalog = new List<SuperuserCommandDescriptor>
		{
			new SuperuserCommandDescriptor( "ban", "admin.players.ban", "Bans a player.", SuperuserExecutionPolicy.ChangesState )
				.Argument( SuperuserArgumentDescriptor.Player( "target", "Who to ban.", SuperuserTargetPolicy.PunitiveAnyPlayer ) )
				.Argument( SuperuserArgumentDescriptor.Duration( "length", "How long." ) )
				.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() ),
			new SuperuserCommandDescriptor( "bring", "admin.players.bring", "Brings a player.", SuperuserExecutionPolicy.ChangesState ).Alias( "tp" ),
		};
		var players = new List<SuperuserPlayerCandidate>
		{
			new SuperuserPlayerCandidate( "76561199000000001", "Mr Big" ),
			new SuperuserPlayerCandidate( "76561199000000002", "Bigby" ),
		};

		var names = SuperuserCompletion.Suggest( "/b", 2, catalog, players );
		Check( failures, "command names after the prefix", names.ReplaceStart == 1 && names.ReplaceEnd == 2 && string.Join( ",", names.Suggestions ) == "ban,bring" );

		var target = SuperuserCompletion.Suggest( "!ban big", 8, catalog, players );
		Check( failures, "names starting with it, then containing it, quoted when spaced",
			target.ReplaceStart == 5 && string.Join( ",", target.Suggestions ) == "Bigby,\"Mr Big\"" && target.Hint == "ban <target> <length> [reason...]" && target.ArgumentIndex == 0 );

		var length = SuperuserCompletion.Suggest( "/ban \"Mr Big\" 3 spam", 15, catalog, players );
		Check( failures, "a typed number gets each unit, replacing only that token",
			string.Join( ",", length.Suggestions ) == "3m,3h,3d,3w" && length.ReplaceStart == 14 && length.ReplaceEnd == 15
			&& length.ArgumentHint == "length: How long. (a duration like 30m, 2h, 7d, or perm)" );

		var reason = SuperuserCompletion.Suggest( "/ban Bigby 1d being very rude", 29, catalog, players );
		Check( failures, "the remainder keeps its help", reason.ArgumentIndex == 2 && reason.Suggestions.Count == 0 && reason.ArgumentHint.StartsWith( "reason: Why." ) );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Completion: " + what );
	}
}

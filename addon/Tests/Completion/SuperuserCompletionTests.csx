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
		Zones( failures, players );
		return failures;
	}

	static void Zones( List<string> failures, List<SuperuserPlayerCandidate> players )
	{
		var names = SuperuserArgumentDescriptor.Text( "name", "Area name." ).Optional();
		var saved = new List<string>();
		for ( int i = 0; i < 32; i++ ) saved.Add( "area" + i );
		names.SuggestText( saved );
		var zones = new SuperuserCommandDescriptor( "propzone", "gameplay.zones", "Prop-free areas.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "What to do.", new List<string> { "edit", "remove", "list", "save", "cancel" } ) )
			.Argument( names );
		var catalog = new List<SuperuserCommandDescriptor> { zones };
		foreach ( var action in new[] { "edit", "remove" } )
		{
			var prefix = "/propzone " + action + " ";
			var all = SuperuserCompletion.Suggest( prefix, prefix.Length, catalog, players );
			Check( failures, action + " offers all saved names", string.Join( ",", all.Suggestions ) == string.Join( ",", saved ) );
			var match = SuperuserCompletion.Suggest( prefix + "AREA31 #39DCAC 256", prefix.Length + 6, catalog, players );
			Check( failures, action + " replaces only the name", match.ReplaceStart == prefix.Length && match.ReplaceEnd == prefix.Length + 6 && string.Join( ",", match.Suggestions ) == "area31" );
		}
		foreach ( var action in new[] { "list", "save", "cancel" } )
			Check( failures, action + " needs no name", SuperuserCompletion.Suggest( "propzone " + action + " ", 100, catalog, players ).Suggestions.Count == 0 );
		Check( failures, "a new zone name is not restricted to the saved list", SuperuserArgumentParser.Parse( zones, new List<string> { "edit", "courtyard" }, players ).IsSuccess );
		names.SuggestText( new List<string> { "courtyard" } );
		Check( failures, "replacing the map drops old names", string.Join( ",", SuperuserCompletion.Suggest( "propzone remove ", 16, catalog, players ).Suggestions ) == "courtyard" );
		catalog.Clear();
		Check( failures, "no zone command means no names", SuperuserCompletion.Suggest( "propzone edit ", 14, catalog, players ).Suggestions.Count == 0 );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Completion: " + what );
	}
}

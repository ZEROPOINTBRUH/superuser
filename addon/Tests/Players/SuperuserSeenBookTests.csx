/// <summary>The seen players: playtime and names survive a save, and a full book makes room by the one seen longest ago, never one playing now.</summary>
public static class SuperuserSeenBookTests
{
	const long Noon = 1796472000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var book = new SuperuserSeenBook();
		book.Join( "76561199000000001", "Ralph", "10.0.0.1", Noon );
		book.Leave( "76561199000000001", Noon + 600 );
		book.Join( "76561199000000001", "Ralphie", "10.0.0.2", Noon + 3600 );
		var read = SuperuserSeenFormat.Read( SuperuserSeenFormat.Write( book, Noon + 3900 ) ).Player( "76561199000000001" );
		Check( failures, "playtime, sessions, names and addresses survive a save", read is not null && read.Playtime == 900 && read.Sessions == 2
			&& read.Name == "Ralphie" && read.Names()[0] == "Ralph" && read.Addresses()[0] == "10.0.0.2" );

		var full = new SuperuserSeenBook();
		full.Join( "76561199000000002", "Playing", "", Noon - 100000 );
		for ( var i = 0; i < SuperuserSeenBook.MaximumPlayers; i++ )
		{
			var id = (76561199000100000L + i).ToString();
			full.Join( id, "P", "", Noon + i );
			full.Leave( id, Noon + i );
		}

		Check( failures, "a full book keeps whoever is playing", full.Count == SuperuserSeenBook.MaximumPlayers && full.Player( "76561199000000002" ) is not null
			&& full.Player( "76561199000100000" ) is null );

		// IP address retention pruning: old addresses expire while recent ones stay, and rejoining refreshes an address
		var retention = new SuperuserSeenBook();
		var oldAt = Noon - 200 * SuperuserDuration.Day;
		var recentAt = Noon - 10 * SuperuserDuration.Day;
		retention.Join( "76561199000000003", "Aged", "198.51.100.1", oldAt );
		retention.Leave( "76561199000000003", oldAt + 60 );
		retention.Join( "76561199000000003", "Aged", "198.51.100.2", recentAt );
		retention.Leave( "76561199000000003", recentAt + 60 );
		var reloaded = SuperuserSeenFormat.Read( SuperuserSeenFormat.Write( retention, Noon ) );
		var beforeVersion = reloaded.Version;
		var pruned = reloaded.PruneAddresses( Noon, 180 );
		var kept = reloaded.Player( "76561199000000003" );
		Check( failures, "old address pruned, recent kept, version bumped", pruned == 1 && reloaded.Version == beforeVersion + 1
			&& kept is not null && kept.Addresses().Count == 1 && kept.Addresses()[0] == "198.51.100.2"
			&& kept.AddressTimes().Count == 1 && kept.AddressTimes()[0] == recentAt );
		Check( failures, "second prune changes nothing", reloaded.PruneAddresses( Noon, 180 ) == 0 && reloaded.Version == beforeVersion + 1 );

		// Schema 1 file (no addressTimes) still reads and inherits 'last' for pruning
		var schema1 = SuperuserSeenFormat.Write( retention, Noon );
		var firstPlayer = (JsonObject)((JsonArray)schema1["players"])[0];
		firstPlayer.Remove( "addressTimes" );
		var migrated = SuperuserSeenFormat.Read( schema1 );
		Check( failures, "schema 1 reads with last as address time", migrated.Player( "76561199000000003" ).Addresses().Count == 2
			&& migrated.PruneAddresses( Noon, 5 ) == 2 && migrated.Player( "76561199000000003" ).Addresses().Count == 0 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "SeenBook: " + what );
	}
}

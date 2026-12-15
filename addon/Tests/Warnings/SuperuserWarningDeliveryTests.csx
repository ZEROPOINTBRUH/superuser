/// <summary>
/// What a warned player is told (points that count until their window ends, the next step above their points), that a
/// notice survives the trip to their machine and a tampered one is refused, and that the inbox of unseen warnings stays
/// bounded per player and forgets only what that player saw.
/// </summary>
public static class SuperuserWarningDeliveryTests
{
	const string Bob = "76561199000000003";
	const string Carol = "76561199000000006";
	const string Mod = "76561199000000002";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var policy = SuperuserDefaultPunishment.Create().Warnings;
		var ledger = new SuperuserModerationLedger();
		ledger.Log( "a0000001", SuperuserModerationKind.Warn, Bob, Mod, "Spawn camping", "", 1, Now - 30 * Day );
		ledger.Log( "a0000002", SuperuserModerationKind.Warn, Bob, Mod, "Spamming props", "", 2, Now - Day );
		var records = ledger.All();
		var fresh = SuperuserWarningNotice.Of( records[1], ledger, policy, Now );
		var old = SuperuserWarningNotice.Of( records[0], ledger, policy, Now );
		Check( failures, "points count until the end of their window, then not", fresh.Points == 2 && fresh.ActivePoints == 2 && old.Points == 0
			&& SuperuserWarningNotice.Of( records[0], ledger, policy, Now - 1 ).Points == 1 );
		Check( failures, "the next step is the lowest above the active points", fresh.Next == "At 3 points: kick."
			&& fresh.PointsLine() == "+2 points. You have 2 points now; a warning's points last 30 days." );

		var back = SuperuserWarningNotice.Read( SuperuserJson.Parse( fresh.Write().ToJsonString() ), "notice" );
		Check( failures, "a notice reads back as sent", back.Id == "a0000002" && back.Reason == "Spamming props" && back.Created == Now - Day && back.Next == fresh.Next );
		var tampered = fresh.Write();
		tampered["points"] = JsonValue.Create( 500 );
		Check( failures, "a notice with impossible points is refused", Throws( tampered ) );

		var inbox = new SuperuserWarningInbox();
		for ( var i = 0; i < SuperuserWarningInbox.MaximumPerPlayer + 2; i++ ) inbox.Add( Bob, "b" + (1000000 + i), Now + i );
		inbox.Add( Carol, "c0000009", Now + 100 );
		var kept = inbox.For( Bob );
		Check( failures, "a player's inbox keeps the newest when full", kept.Count == SuperuserWarningInbox.MaximumPerPlayer && kept[0] == "b1000002" );
		inbox.Remove( Carol, new List<string> { "b1000005" } );
		inbox.Remove( Bob, new List<string> { "b1000005", "c0000009" } );
		var read = SuperuserWarningInbox.Read( SuperuserJson.Parse( inbox.Write().ToJsonString() ) );
		Check( failures, "a player confirms only their own warnings, and the inbox reads back", read.For( Bob ).Count == SuperuserWarningInbox.MaximumPerPlayer - 1
			&& !read.For( Bob ).Contains( "b1000005" ) && read.For( Carol ).SequenceEqual( new List<string> { "c0000009" } ) );

		var aged = new SuperuserWarningInbox();
		aged.Add( Carol, "c0000001", Now - SuperuserWarningInbox.MaximumAgeDays * Day - 1 );
		aged.Add( Bob, "b0000001", Now );
		Check( failures, "a warning waiting longer than the age limit goes", aged.For( Carol ).Count == 0 && aged.Total == 1 );
		var full = Full();
		var length = full.Write().ToJsonString().Length;
		Check( failures, $"an inbox at its bounds fits one module file ({length} characters)", full.Count == SuperuserWarningInbox.MaximumPlayers
			&& full.Total == SuperuserWarningInbox.MaximumTotal && length <= SuperuserModuleData.MaximumLength );
		var oldestPlayer = SteamId( 0 );
		full.Add( Bob, Guid( 999999 ), Now + Day );
		Check( failures, "a full inbox makes room by dropping the oldest warning, and the oldest player for a new one",
			full.Total < SuperuserWarningInbox.MaximumTotal && !full.For( oldestPlayer ).Contains( Guid( 0 ) ) && full.For( Bob ).Count == 1
			&& full.Count == SuperuserWarningInbox.MaximumPlayers && full.For( SteamId( 1 ) ).Count == 0 );
		return failures;
	}

	// Every player at once, and the rest of the total on the first players (GUID ids, as records get them)
	static SuperuserWarningInbox Full()
	{
		var inbox = new SuperuserWarningInbox();
		var n = 0;
		for ( var i = 0; i < SuperuserWarningInbox.MaximumPlayers; i++ ) inbox.Add( SteamId( i ), Guid( n++ ), Now + n );
		for ( var i = 0; inbox.Total < SuperuserWarningInbox.MaximumTotal; i++ )
			for ( var k = 1; k < SuperuserWarningInbox.MaximumPerPlayer && inbox.Total < SuperuserWarningInbox.MaximumTotal; k++ )
				inbox.Add( SteamId( i ), Guid( n++ ), Now + n );
		return inbox;
	}

	static string SteamId( int i ) => (76561199100000000L + i).ToString();

	static string Guid( int i ) => $"00000000-0000-4000-8000-{i:000000000000}";

	static bool Throws( JsonObject json )
	{
		try
		{
			SuperuserWarningNotice.Read( json, "notice" );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( what );
	}
}

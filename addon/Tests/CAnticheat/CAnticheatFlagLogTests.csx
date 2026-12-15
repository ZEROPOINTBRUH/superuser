/// <summary>The flag log: newest-first pages with totals, evidence kept only for the newest, and its saved parts.</summary>
public static class CAnticheatFlagLogTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var log = new CAnticheatFlagLog();
		for ( int i = 0; i < 45; i++ ) log.Add( Flag( i, i % 3 == 0 ? "names" : "floods" ) );
		var total = new int[1];
		var page = log.Page( "floods", "", "", 1, 20, total );
		Check( failures, "pages count every match and list newest first", total[0] == 30 && page.Count == 10 && page[0].Id == "f14" );
		Check( failures, "counts per check since a time", log.CountSince( "names", "", 1030 ) == 5 );
		Check( failures, "the last flag of a check", log.Last( "names" ).Id == "f42" );
		var search = log.Page( "", "", "player 7", 0, 20, total );
		Check( failures, "search matches the name", total[0] == 1 && search[0].Id == "f7" );

		var expired = new List<string>();
		for ( int i = 45; i < CAnticheatFlagLog.MostWithEvidence + 50; i++ )
		{
			var gone = log.Add( Flag( i, "floods" ) );
			if ( gone is not null ) expired.Add( gone );
		}

		Check( failures, "only the newest keep evidence, and the owner hears which goes", !log.Find( "f45" ).HasEvidence && log.Last( "" ).HasEvidence
			&& expired.Count == 50 && expired[0] == "f0" && log.WithEvidence().Count == CAnticheatFlagLog.MostWithEvidence );

		var parts = log.DirtyParts();
		Check( failures, "every part holding flags is waiting to be saved", parts.Count == 4 && parts[0] == 0 && parts[3] == 3 );
		var texts = new List<string>();
		foreach ( var part in parts )
		{
			texts.Add( log.Part( part ) );
			log.Saved( part );
		}

		log.Add( Flag( 500, "floods" ) );
		parts = log.DirtyParts();
		Check( failures, "a new flag rewrites only the newest part, even when an old flag's evidence expires", parts.Count == 1 && parts[0] == 4 && !log.Find( "f50" ).HasEvidence );
		texts.Add( log.Part( 4 ) );
		texts.Reverse();

		var numbers = new List<long> { 4, 3, 2, 1, 0 };
		var copy = CAnticheatFlagLog.Read( texts, numbers, 4, new List<string>() );
		Check( failures, "the saved parts read back, evidence only on the newest", copy.Count == log.Count && copy.Last( "" ).Id == "f500"
			&& !copy.Find( "f50" ).HasEvidence && copy.Find( "f51" ).HasEvidence && copy.WithEvidence().Count == CAnticheatFlagLog.MostWithEvidence
			&& copy.Find( "f3" ).Check == "names" && copy.DirtyParts().Count == 0 );
		copy.Add( Flag( 501, "floods" ) );
		Check( failures, "numbering goes on after reading", copy.Find( "f501" ).Seq == 201 && copy.DirtyParts()[0] == 4 );

		var full = new CAnticheatFlagLog();
		for ( int i = 0; i < CAnticheatFlagLog.MostFlags + 120; i++ ) full.Add( Flag( i, "floods" ) );
		var obsolete = full.ObsoleteParts();
		Check( failures, "parts whose flags all went can be deleted", obsolete.Count == 2 && obsolete[0] == 0 && obsolete[1] == 1 );
		full.Deleted( 1 );
		Check( failures, "deleted parts aren't offered again", full.ObsoleteParts().Count == 0 );

		// Part 4 damaged, part 3 from a newer version: the rest is kept, and new flags go after the highest part on disk
		var problems = new List<string>();
		// texts are parts 4, 3, 2, 1, 0
		var damaged = new List<string> { texts[0].Substring( 0, 40 ), texts[1].Replace( "\"schema\":2", "\"schema\":3" ), texts[2], texts[3], texts[4] };
		var kept = CAnticheatFlagLog.Read( damaged, numbers, 4, problems );
		kept.Add( Flag( 502, "floods" ) );
		Check( failures, "an unreadable part is left out, the others kept, numbering after it", problems.Count == 2 && kept.Count == 151
			&& kept.Find( "f502" ).Seq == 250 && kept.DirtyParts()[0] == 5 );

		// Part 0 damaged, older than the oldest readable part: it is left out and never offered for deletion
		var oldest = new List<string> { texts[0], texts[1], texts[2], texts[3], "{\"kind\":" };
		var unread = CAnticheatFlagLog.Read( oldest, numbers, 4, new List<string>() );
		var obsoleteNow = unread.ObsoleteParts();
		var left = unread.LeftOut();
		Check( failures, "an unreadable oldest part is listed as left out and never deleted as obsolete", !obsoleteNow.Contains( 0 ) && left.Count == 1 && left[0] == 0 );
		var missing = CAnticheatFlagLog.Read( new List<string> { texts[0], null }, new List<long> { 4, 3 }, 4, new List<string> { "copies damaged" } );
		Check( failures, "a part whose file couldn't be read is left out too", missing.LeftOut().Count == 1 && missing.LeftOut()[0] == 3 && !missing.ObsoleteParts().Contains( 3 ) );

		// A newer version's well-formed part stays in place; a damaged one may be moved
		Check( failures, "a part of another schema is left out but never moved, a damaged one may be", !kept.Movable( 3 ) && kept.Movable( 4 ) && kept.LeftOut().Contains( 3 ) );
		// Evidence isn't swept while a part is left out; once every part reads, orphans go
		var onDisk = new List<string> { "f199", "orphan" };
		Check( failures, "no evidence is swept while a part is left out", unread.StaleEvidence( onDisk ).Count == 0 );
		var stale = copy.StaleEvidence( onDisk );
		Check( failures, "orphaned evidence is swept when every part reads", stale.Count == 1 && stale[0] == "orphan" );

		CheckScreenshots( failures );
		return failures;
	}

	static void CheckScreenshots( List<string> failures )
	{
		var shotLog = new CAnticheatFlagLog();
		var withShot = Flag( 600, "camera" );
		withShot.ScreenshotId = "1796580000-abcdef123456";
		var withoutShot = Flag( 601, "camera" );
		shotLog.Add( withShot );
		shotLog.Add( withoutShot );
		Check( failures, "row omits screenshot when empty and includes it when set", withoutShot.Row()["screenshot"] is null && withShot.Row()["screenshot"].GetValue<string>() == "1796580000-abcdef123456" );
		var shotPart = shotLog.Part( 0 );
		var shotCopy = CAnticheatFlagLog.Read( new List<string> { shotPart }, new List<long> { 0 }, 0, new List<string>() );
		Check( failures, "screenshot id survives part save/read and missing field reads empty", shotCopy.Find( "f600" ).ScreenshotId == "1796580000-abcdef123456" && shotCopy.Find( "f601" ).ScreenshotId == "" );

		var badRow = withShot.Row();
		badRow["screenshot"] = JsonValue.Create( "../bad-id" );
		var badThrown = false;
		try
		{
			CAnticheatFlag.Read( badRow, "bad" );
		}
		catch ( Exception )
		{
			badThrown = true;
		}

		Check( failures, "malformed screenshot id in saved flag is rejected", badThrown );

		var evidence = new CAnticheatEvidence();
		var bundleWith = JsonNode.Parse( evidence.Bundle( Guid.Empty, 10, 1000, "camera", "detail", "", "1796580000-abcdef123456" ) ) as JsonObject;
		var bundleWithout = JsonNode.Parse( evidence.Bundle( Guid.Empty, 10, 1000, "camera", "detail", "", "" ) ) as JsonObject;
		Check( failures, "evidence bundle writes screenshot id only when present", bundleWith["screenshot"].GetValue<string>() == "1796580000-abcdef123456" && bundleWithout["screenshot"] is null );
	}

	static CAnticheatFlag Flag( int i, string check )
	{
		var flag = new CAnticheatFlag();
		flag.Id = "f" + i;
		flag.Check = check;
		flag.SteamId = "7656119800000" + (1000 + i);
		flag.Name = "Player " + i;
		flag.At = 1000 + i;
		flag.Reason = "reason " + i;
		flag.HasEvidence = true;
		return flag;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatFlagLog: " + what );
	}
}

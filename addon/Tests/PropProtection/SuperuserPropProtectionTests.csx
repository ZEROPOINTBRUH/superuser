/// <summary>Prop protection: what the block-lists catch, buddy limits and their file, and when a leaver's props go.</summary>
public static class SuperuserPropProtectionTests
{
	const string Owner = "76561198000000001";
	const string Friend = "76561198000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		Blocklists( failures );
		Buddies( failures );
		Departures( failures );
		return failures;
	}

	static void Blocklists( List<string> failures )
	{
		var models = SuperuserPropProtectionBlocklist.Parse( " Models/Props/OilDrum.vmdl , crate.vmdl;models/citizen_props/*\nfacepunch.barrel,," );
		Check( failures, "entries are parsed and normalized", models.Count == 4 && models[0] == "models/props/oildrum.vmdl" );
		Check( failures, "an exact path, compiled or not", SuperuserPropProtectionBlocklist.Blocks( models, "models/props/oildrum.vmdl_c" ) );
		Check( failures, "a file name in any folder", SuperuserPropProtectionBlocklist.Blocks( models, "models/dev/crate.vmdl" ) );
		Check( failures, "a file name doesn't match part of another", !SuperuserPropProtectionBlocklist.Blocks( models, "models/dev/bigcrate.vmdl" ) );
		Check( failures, "a folder with a star", SuperuserPropProtectionBlocklist.Blocks( models, "models/citizen_props/chair.vmdl" ) );
		Check( failures, "a cloud ident", SuperuserPropProtectionBlocklist.Blocks( models, "Facepunch.Barrel" ) && !SuperuserPropProtectionBlocklist.Blocks( models, "facepunch.barrels" ) );
		var tools = SuperuserPropProtectionBlocklist.Parse( "remover, BalloonTool" );
		Check( failures, "tools by short or type name", SuperuserPropProtectionBlocklist.BlocksTool( tools, "RemoverTool" )
			&& SuperuserPropProtectionBlocklist.BlocksTool( tools, "BalloonTool" ) && !SuperuserPropProtectionBlocklist.BlocksTool( tools, "WeldTool" ) );
		var entities = SuperuserPropProtectionBlocklist.Parse( "dynamite.sent, entities/sents/lights/*" );
		Check( failures, "a pasted entity by its prefab", SuperuserPropProtectionBlocklist.BlocksPrefab( entities, "entities/sents/dynamite.prefab" )
			&& SuperuserPropProtectionBlocklist.BlocksPrefab( entities, "entities/sents/lights/spotlight.prefab" )
			&& !SuperuserPropProtectionBlocklist.BlocksPrefab( entities, "entities/sents/tv/tv.prefab" ) );
		var many = new StringBuilder();
		for ( var i = 0; i < SuperuserPropProtectionBlocklist.MaximumEntries + 10; i++ ) many.Append( $"m{i}.vmdl," );
		Check( failures, "a list is capped", SuperuserPropProtectionBlocklist.Parse( many.ToString() ).Count == SuperuserPropProtectionBlocklist.MaximumEntries );
	}

	static void Buddies( List<string> failures )
	{
		var buddies = new SuperuserPropProtectionBuddies();
		Check( failures, "a buddy is added once", buddies.Add( Owner, Friend ) is null && buddies.Add( Owner, Friend ) is not null );
		Check( failures, "buddies are one way", buddies.Has( Owner, Friend ) && !buddies.Has( Friend, Owner ) );
		Check( failures, "not yourself", buddies.Add( Owner, Owner ) is not null );
		for ( var i = 0; i < SuperuserPropProtectionBuddies.MaximumBuddies; i++ ) buddies.Add( Owner, "7656119810000" + (1000 + i) );
		Check( failures, "a list is capped", buddies.Of( Owner ).Count == SuperuserPropProtectionBuddies.MaximumBuddies );
		var read = SuperuserPropProtectionBuddies.Read( buddies.Write() );
		Check( failures, "the file round-trips", read.Has( Owner, Friend ) && read.Of( Owner ).Count == SuperuserPropProtectionBuddies.MaximumBuddies );
		Check( failures, "removing the last buddy", read.Remove( Owner, Friend ) && !read.Has( Owner, Friend ) );
		Check( failures, "a newer file is refused", Throws( "{\"version\":2,\"owners\":[]}" ) );
		Check( failures, "a bad Steam ID is refused", Throws( "{\"version\":1,\"owners\":[{\"steamId\":\"x\",\"buddies\":[\"" + Friend + "\"]}]}" ) );
	}

	static void Departures( List<string> failures )
	{
		var away = new SuperuserPropProtectionDepartures();
		away.Left( Owner, 1000 );
		away.Left( Friend, 1500 );
		Check( failures, "nobody is due before the time", away.TakeDue( 1599, 600 ).Count == 0 );
		var due = away.TakeDue( 1600, 600 );
		Check( failures, "due after the time, once", due.Count == 1 && due[0] == Owner && away.TakeDue( 1600, 600 ).Count == 0 );
		away.Returned( Friend );
		Check( failures, "a returning player isn't due", away.TakeDue( 99999, 600 ).Count == 0 );
		away.Left( Owner, 1000 );
		Check( failures, "0 minutes never cleans", away.TakeDue( 99999, 0 ).Count == 0 && away.IsAway( Owner ) );
	}

	static bool Throws( string text )
	{
		try
		{
			SuperuserPropProtectionBuddies.Read( text );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PropProtection: " + what );
	}
}

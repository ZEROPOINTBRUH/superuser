/// <summary>The embedded record table round-trips names and text, including line breaks inside a record.</summary>
public static class SuperuserDatabaseTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var keys = new List<string> { "superuser/records/modules/motd/server.a.json", "superuser/index_ranks.json" };
		var values = new List<string> { "{\"kind\":\"moduledata\"}\nsecond", "" };
		var backKeys = new List<string>();
		var backValues = new List<string>();
		var written = SuperuserDatabase.Write( keys, values );
		if ( !written.StartsWith( "SUTR1\npath\nbody\n" ) ) failures.Add( "new table header" );
		SuperuserDatabase.Read( written, backKeys, backValues );
		if ( backKeys.Count != 2 || backKeys[0] != keys[0] || backKeys[1] != keys[1] || backValues[0] != values[0] || backValues[1] != "" )
			failures.Add( "round trip" );
		var legacy = "SUDB1\n1\n5\nhello\n3\nabc\n";
		var legacyKeys = new List<string>();
		var legacyValues = new List<string>();
		SuperuserDatabase.Read( legacy, legacyKeys, legacyValues );
		if ( !SuperuserDatabase.IsPrevious( legacy ) || legacyKeys.Count != 1 || legacyKeys[0] != "hello" || legacyValues[0] != "abc" )
			failures.Add( "old table still reads" );
		var emptyKeys = new List<string>();
		var emptyValues = new List<string>();
		SuperuserDatabase.Read( SuperuserDatabase.Write( emptyKeys, emptyValues ), emptyKeys, emptyValues );
		if ( emptyKeys.Count != 0 ) failures.Add( "empty" );
		try
		{
			SuperuserDatabase.Read( "nope\n", new List<string>(), new List<string>() );
			failures.Add( "bad magic was accepted" );
		}
		catch ( Exception )
		{
		}
		return failures;
	}
}

/// <summary>Binary record journal round trip.</summary>
public static class SuperuserRecordStoreTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var source = new List<string> { "one", "two words", "" };
		var back = SuperuserRecordStore.Read( SuperuserRecordStore.Write( source ) );
		if ( back.Count != 3 || back[0] != "one" || back[1] != "two words" || back[2] != "" ) failures.Add( "round trip " + string.Join( "|", back ) );
		var empty = SuperuserRecordStore.Read( SuperuserRecordStore.Write( new List<string>() ) );
		if ( empty.Count != 0 ) failures.Add( "empty" );
		return failures;
	}
}

/// <summary>The vanish lists every machine reads from the host: junk is dropped, the size is capped.</summary>
public static class SuperuserVanishListTests
{
	const string Staff = "76561199000000003";
	const string Other = "76561199000000004";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var read = SuperuserVanishList.Read( Other + ",x,0123,," + Staff + ",-1," + Staff );
		Check( failures, "only valid Steam IDs are read", read.Count == 2 && read.Contains( Staff ) && read.Contains( Other ) );
		Check( failures, "nothing is read from null or empty text", SuperuserVanishList.Read( null ).Count == 0 && SuperuserVanishList.Read( "" ).Count == 0 );
		Check( failures, "written sorted, without junk or repeats", SuperuserVanishList.Write( new List<string> { Other, "junk", Staff, Other } ) == Staff + "," + Other );

		var many = new List<string>();
		for ( var i = 0; i < SuperuserVanishList.MaximumIds + 10; i++ ) many.Add( (76561199000000000L + i + 1).ToString() );
		var written = SuperuserVanishList.Write( many );
		Check( failures, "at most MaximumIds are written", written.Split( ',' ).Length == SuperuserVanishList.MaximumIds );
		Check( failures, "a full list reads back whole", SuperuserVanishList.Read( written ).Count == SuperuserVanishList.MaximumIds );
		Check( failures, "an oversized text is refused", SuperuserVanishList.Read( written + "," + new string( '1', SuperuserVanishList.MaximumIds * 21 ) ).Count == 0 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Vanish: " + what );
	}
}

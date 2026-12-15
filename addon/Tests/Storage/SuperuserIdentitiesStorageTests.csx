/// <summary>
/// The ban-evasion identities survive a restart: the server's salt is saved on the first start (so hashes made later
/// keep matching), and accounts with their hashes and staff decisions come back from the shards.
/// </summary>
public static class SuperuserIdentitiesStorageTests
{
	const long Noon = 1796472000;
	const string Bob = "76561199000000002";
	const string Robert = "76561199000000009";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var first = Load( store );
		Save( first, store );
		var salt = first.Identities.Salt;
		Check( failures, "a fresh server keeps its salt across a restart", Load( store ).Identities.Salt == salt );

		var ip = SuperuserNetworkHash.Hash( salt, "1.2.3.4" );
		var running = Load( store );
		SuperuserEvasionChanges.Apply( SuperuserEvasionChanges.Identity( Bob, "Bobby", "", Hex( 1 ), ip, "", Noon ), running );
		SuperuserEvasionChanges.Apply( SuperuserEvasionChanges.Link( Robert, Bob, "unlink" ), running );
		Save( running, store );
		var back = Load( store ).Identities;
		var bob = back.Find( Bob );
		Check( failures, "accounts come back from the shards with hashes and decisions", back.Salt == salt && bob is not null && bob.HasIp( ip )
			&& bob.HasToken( Hex( 1 ) ) && bob.LastSeen == Noon && back.Find( Robert ) is not null && back.Find( Robert ).IsDismissed( Bob )
			&& store.Read( "superuser/evasion-identities/accounts-1.a.json" ) is not null );
		return failures;
	}

	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 100 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static void Save( SuperuserData data, SuperuserStore store )
	{
		for ( var call = 0; call < 100 && data.IsDirty; call++ )
		{
			var failed = data.SaveNext( store, Noon );
			if ( failed is not null ) throw new Exception( failed );
		}
	}

	static string Hex( int value ) => value.ToString( "x32" );

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "IdentitiesStorage: " + what );
	}
}

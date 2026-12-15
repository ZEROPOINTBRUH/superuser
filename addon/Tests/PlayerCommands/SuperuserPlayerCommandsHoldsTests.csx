/// <summary>The saved holds: what is written comes back, and a file from another version is refused.</summary>
public static class SuperuserPlayerCommandsHoldsTests
{
	const string Frozen = "76561198000000001";
	const string Carried = "76561198000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var holds = new SuperuserPlayerCommandsHolds( "facepunch.flatgrass" );
		holds.Add( new SuperuserPlayerCommandsHoldRecord( Frozen, "b", new List<long> { 5184, 2439, -3901, 10, 20, 30, -1, -2, -3 } ) );
		holds.Add( new SuperuserPlayerCommandsHoldRecord( Carried, "j", new List<long>() ) );

		var back = SuperuserPlayerCommandsHolds.Read( SuperuserJson.Parse( holds.Write().ToJsonString() ) );
		var first = back.Count == 2 ? back.All()[0] : null;
		var second = back.Count == 2 ? back.All()[1] : null;
		Check( failures, "round trip keeps the map, modes and positions",
			back.Map == "facepunch.flatgrass" && first is not null && first.Frozen && first.Jailed && first.Placed
			&& first.Tenths( 2 ) == -3901 && first.Tenths( 8 ) == -3 && !second.Frozen && second.Jailed && !second.Placed );

		var future = holds.Write();
		future["version"] = JsonValue.Create( SuperuserPlayerCommandsHolds.Version + 1 );
		Check( failures, "a newer version is refused", Throws( () => { SuperuserPlayerCommandsHolds.Read( SuperuserJson.Parse( future.ToJsonString() ) ); } ) );
		Check( failures, "a player held twice is refused", Throws( () => { holds.Add( new SuperuserPlayerCommandsHoldRecord( Frozen, "f", new List<long>() ) ); } ) );
		return failures;
	}

	static bool Throws( System.Action action )
	{
		try
		{
			action();
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Holds: " + what );
	}
}

/// <summary>Who may join a locked or whitelisted server.</summary>
public static class SuperuserPlayerCommandsGateTests
{
	const string Listed = "76561198000000001";
	const string Stranger = "76561198000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var gate = new SuperuserPlayerCommandsGate();
		Check( failures, "open lets everyone in", gate.Refusal( Stranger, false ) is null );

		gate.List( Listed );
		gate.SetMode( SuperuserPlayerCommandsGate.Whitelist, "" );
		Check( failures, "whitelist: listed in, others out, bypass in",
			gate.Refusal( Listed, false ) is null && gate.Refusal( Stranger, false ) is not null && gate.Refusal( Stranger, true ) is null );

		gate.SetMode( SuperuserPlayerCommandsGate.Locked, "Back at 9." );
		Check( failures, "locked: even listed players wait, with the reason",
			gate.Refusal( Listed, false ) == "The server is locked: nobody new can join right now. Back at 9." && gate.Refusal( Listed, true ) is null );

		var back = SuperuserPlayerCommandsGate.Read( SuperuserJson.Parse( gate.Write().ToJsonString() ) );
		Check( failures, "round trip", back.Mode == SuperuserPlayerCommandsGate.Locked && back.Reason == "Back at 9." && back.IsListed( Listed ) );
		Check( failures, "a list entry that isn't a Steam ID is refused", Throws( () => { gate.List( "bob" ); } ) );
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
		if ( !ok ) failures.Add( "Gate: " + what );
	}
}

/// <summary>
/// Honeypots: fake admin network calls (god mode, noclip, give, run a console command, set a convar, become admin)
/// that nothing in the game ever calls (<see cref="CAnticheatHoneypot"/>). A player's machine calling one is proof a
/// cheat menu is driving it.
/// </summary>
public sealed class CAnticheatHoneypotCheck : CAnticheatCheck
{
	const int MostJudged = 64;

	public override string Id() => "honeypot";
	public override string Title() => "Honeypots";
	public override string Description() => "Fake admin calls (god mode, noclip, give weapons, console commands, convars) that no game code uses: a player's game calling one is driven by a cheat menu.";
	public override string Actions() => "log,kick,ban";

	public override void OnTick( int budget )
	{
		var trap = CAnticheatHoneypot.Ensure( Game.ActiveScene );
		if ( trap is null ) return;
		trap.Keep();
		var count = Math.Min( trap.Trips, MostJudged );
		for ( int i = 0; i < count; i++ )
		{
			var player = trap.Caller( i );
			if ( player is null || !Watching( player ) ) continue;
			var call = trap.Call( i );
			var facts = new CAnticheatFacts().Text( "call", call ).Add( "calls waiting", trap.Trips );
			FlagWith( player, $"called the fake admin command {call}, which no game code calls", facts.Json() );
		}

		trap.Take( count );
	}

	public override void OnLeave( Connection player )
	{
		var trap = CAnticheatHoneypot.Find( Game.ActiveScene );
		if ( trap is not null ) trap.Forget( player );
	}

	public override void OnStop()
	{
		CAnticheatHoneypot.Remove( Game.ActiveScene );
	}
}

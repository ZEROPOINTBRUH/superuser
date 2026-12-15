/// <summary>
/// Fake lag: a client that holds its movement back and then sends it in one go shows on the host as a moving player
/// who stops dead for a moment and then jumps ahead to where they would have been, over and over. Honest connections
/// do it now and then; this counts the stalls over a window. Statistical: review only out of the box.
/// </summary>
public sealed class CAnticheatFakeLagCheck : CAnticheatMotionCheck
{
	const int MostSteps = 512;
	const double Moving = 120;

	Dictionary<Guid, CAnticheatCadence> _cadence = new Dictionary<Guid, CAnticheatCadence>();
	Dictionary<Guid, double> _seenAt = new Dictionary<Guid, double>();

	public override string Id() => "fakelag";
	public override string Title() => "Fake lag";
	public override string Description() => "Movement that arrives in bursts: a moving player stalls, then jumps ahead, again and again, so others can't hit them where they are.";
	public override string Actions() => "log,kick,ban";
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "stall", "integer", "Stall (ms)", "A moving player whose position stands still this long and then catches up has stalled.", 60, 2000, "300", "200", "150", false );
		Setting( "stalls", "integer", "Stalls in 10 s", "Stalls in the last 10 seconds before a flag.", 2, 100, "10", "6", "4", false );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var id = player.Id;
		if ( !_cadence.ContainsKey( id ) ) _cadence[id] = new CAnticheatCadence();
		var cadence = _cadence[id];
		var seen = _seenAt.ContainsKey( id ) ? _seenAt[id] : now;
		_seenAt[id] = now;
		var history = History( player ) as CAnticheatHistory;
		if ( excused || fresh || history is null || NoclipAllowed( body ) )
		{
			cadence.Reset();
			return;
		}

		var stall = Number( "stall" ) / 1000.0;
		// Only ticks after the last look, not the whole ring (VM 2026-12-06: 318 us a tick, 2 players)
		var since = history.TickAt( seen );
		var oldest = Math.Min( since < 0 ? history.Ticks - 1 : since - 1, MostSteps );
		for ( int back = oldest; back >= 0; back-- )
		{
			if ( history.TickTime( back ) <= seen ) continue;
			cadence.Step( history.TickTime( back ), history.TickX( back ), history.TickY( back ), history.TickZ( back ), stall, Moving );
		}

		var stalls = cadence.StallsSince( now - 10 );
		if ( stalls < (int)Number( "stalls" ) ) return;
		var facts = new CAnticheatFacts()
			.Add( "stalls in 10 s", stalls )
			.Add( "last stall (ms)", Math.Round( cadence.StallSeconds * 1000.0 ) )
			.Add( "last catch-up (units)", Math.Round( cadence.CatchUp ) )
			.Add( "ping (ms)", (double)player.Ping );
		FlagWith( player, $"{stalls} movement stalls with catch-up jumps in 10 s (last {Math.Round( cadence.StallSeconds * 1000.0 )} ms)", facts.Json() );
		cadence.Reset();
	}

	public override void Forget( Connection player )
	{
		var id = player.Id;
		_cadence.Remove( id );
		_seenAt.Remove( id );
	}
}

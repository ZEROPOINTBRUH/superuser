/// <summary>Per-caller RPC inbox: caps per-caller waiting entries and rate so one spammer never starves other players.</summary>
public static class CAnticheatInboxTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var inbox = new CAnticheatInbox( 64, 4, 6, 1.0 );
		var spammer = Guid.NewGuid();
		var honest = Guid.NewGuid();

		var admitted = 0;
		for ( int i = 0; i < 100; i++ )
			if ( inbox.Admit( spammer, 10.0 ) ) admitted++;
		Check( failures, "a spammer is capped to its per-caller waiting share", admitted == 4 && inbox.Queued == 4 && inbox.WaitingOf( spammer ) == 4 && inbox.Dropped == 96 );
		Check( failures, "an honest caller is still admitted while a spammer is capped", inbox.Admit( honest, 10.0 ) && inbox.Queued == 5 && inbox.WaitingOf( honest ) == 1 );

		// Draining frees waiting slots, but the 1 s rate limit still caps the spammer to 6 total calls in that second
		for ( int i = 0; i < 4; i++ ) inbox.Release( spammer );
		inbox.Release( honest );
		Check( failures, "draining frees waiting slots", inbox.Queued == 0 && inbox.WaitingOf( spammer ) == 0 );

		var more = 0;
		for ( int i = 0; i < 20; i++ )
			if ( inbox.Admit( spammer, 10.2 ) ) more++;
		Check( failures, "rate window caps the spammer even after draining", more == 2 && inbox.WaitingOf( spammer ) == 2 );
		Check( failures, "honest caller is unaffected by the spammer's rate limit", inbox.Admit( honest, 10.2 ) );

		// After the window passes, the caller can send again
		inbox.ClearQueued();
		Check( failures, "caller is admitted again once the rate window expires", inbox.Admit( spammer, 11.5 ) );
		inbox.Forget( spammer );
		inbox.ClearQueued();

		// Rate-only mode (used for camera view reports): no Release needed
		var views = new CAnticheatInbox( 0, 0, 4, 1.0 );
		var acceptedViews = 0;
		for ( int i = 0; i < 10; i++ )
			if ( views.Admit( spammer, 20.0 ) ) acceptedViews++;
		Check( failures, "rate-only mode caps calls per window per caller", acceptedViews == 4 && views.Admit( honest, 20.0 ) );

		// Caller table eviction at MostCallers when callers are idle
		var cap = new CAnticheatInbox( 0, 0, 4, 1.0 );
		for ( int i = 0; i < CAnticheatInbox.MostCallers; i++ ) cap.Admit( Guid.NewGuid(), 30.0 + i * 0.001 );
		Check( failures, "idle caller is evicted when MostCallers is reached", cap.Admit( Guid.NewGuid(), 35.0 ) );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatInbox: " + what );
	}
}

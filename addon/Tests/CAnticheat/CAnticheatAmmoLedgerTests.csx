/// <summary>Shots against the rounds a magazine (and any secondary ammo pool) gave up: honest firing, reloads, secondary fire and late looks stay even; shots without rounds owe.</summary>
public static class CAnticheatAmmoLedgerTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Primary( failures );
		Secondary( failures );
		return failures;
	}

	static void Primary( List<string> failures )
	{
		var honest = new CAnticheatAmmoLedger();
		honest.Seen( 30, -1 );
		for ( int clip = 29; clip >= 0; clip-- )
		{
			honest.Seen( clip, -1 );
			honest.Shot();
		}

		Check( failures, "a magazine fired empty, a round a shot, owes nothing", !honest.Owes( 0 ) && honest.Shots == 30 && honest.Spent == 30 );

		var late = new CAnticheatAmmoLedger();
		late.Seen( 30, -1 );
		late.Seen( 28, -1 );
		late.Shot();
		late.Shot();
		Check( failures, "two rounds seen out before both shots arrive owe nothing", !late.Owes( 0 ) );

		var free = new CAnticheatAmmoLedger();
		free.Seen( 30, -1 );
		for ( int i = 0; i < 3; i++ )
		{
			free.Seen( 30, -1 );
			free.Shot();
		}

		Check( failures, "shots the magazine never paid for owe past the slack", free.Owes( 2 ) && !free.Owes( 3 ) );
		Check( failures, "a reload starts the count again", free.Seen( 30, -1 ) == false && free.Seen( 31, -1 ) && !free.Owes( 0 ) && free.Shots == 0 );

		var empty = new CAnticheatAmmoLedger();
		empty.Seen( 0, -1 );
		empty.Shot();
		empty.Shot();
		Check( failures, "shots from an empty magazine owe", empty.Owes( 1 ) );

		var dropped = new CAnticheatAmmoLedger();
		dropped.Seen( 30, -1 );
		dropped.Seen( 20, -1 );
		for ( int i = 0; i < 5; i++ ) dropped.Shot();
		Check( failures, "rounds lost without shots don't pay for later free shots", dropped.Owes( 2 ) );
	}

	static void Secondary( List<string> failures )
	{
		var grenades = new CAnticheatAmmoLedger();
		grenades.Seen( 30, 6 );
		for ( int sec = 5; sec >= 1; sec-- )
		{
			grenades.Seen( 30, sec );
			grenades.Shot();
		}

		Check( failures, "secondary grenades spending secondary ammo owe nothing on primary", !grenades.Owes( 0 ) && grenades.Shots == 0 && grenades.Balance == 0 );

		var mixed = new CAnticheatAmmoLedger();
		mixed.Seen( 30, 6 );
		mixed.Seen( 29, 6 );
		mixed.Shot();
		mixed.Seen( 29, 5 );
		mixed.Shot();
		mixed.Seen( 28, 5 );
		mixed.Shot();
		mixed.Seen( 28, 4 );
		mixed.Shot();
		Check( failures, "mixed primary and secondary fire owes nothing", !mixed.Owes( 0 ) && mixed.Shots == 2 && mixed.Spent == 2 );
		for ( int i = 0; i < 3; i++ )
		{
			mixed.Seen( 28, 4 );
			mixed.Shot();
		}

		Check( failures, "free shots after mixed fire still owe past slack", mixed.Owes( 2 ) );

		var lateSec = new CAnticheatAmmoLedger();
		lateSec.Seen( 30, 6 );
		lateSec.Shot();
		lateSec.Seen( 30, 5 );
		lateSec.Shot();
		lateSec.Seen( 30, 4 );
		lateSec.Shot();
		lateSec.Seen( 30, 3 );
		Check( failures, "secondary round arriving right after attack settles debt", !lateSec.Owes( 0 ) && lateSec.Balance == 0 );

		var pickup = new CAnticheatAmmoLedger();
		pickup.Seen( 30, 2 );
		pickup.Shot();
		pickup.Shot();
		pickup.Shot();
		pickup.Seen( 30, 6 );
		Check( failures, "secondary pickup does not forgive primary debt", pickup.Owes( 2 ) );

		var secDrop = new CAnticheatAmmoLedger();
		secDrop.Seen( 30, 10 );
		secDrop.Seen( 30, 0 );
		for ( int i = 0; i < 5; i++ ) secDrop.Shot();
		Check( failures, "bulk secondary loss does not pay for more than capped credit of free shots", secDrop.Owes( 2 ) );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "CAnticheatAmmoLedger: " + what );
	}
}

/// <summary>
/// Triggerbot, by statistics (review only). For the first shot of each burst that hit a player, the view is walked back
/// to when it came onto that player's body (the body where the shooter saw it: the victim's past by the time a view
/// takes to travel). When the view held still and the player walked into it, the time from then to the shot is a
/// reaction. A hand needs well over a tenth of a second and varies; a triggerbot fires at once, every time. Flags when
/// enough reactions in a while are both too fast and too alike.
/// Calibration (CS2CD, CC-BY-4.0, 150 matches, 2026-12-06; the view cut to 30 updates a second and played as the host
/// sees it): still-view reactions (off the body 0.2 s or more before, the view turning under 30°/s), per player and
/// match: of 630 honest players with 8 or more, none had a median of 67 ms or less with a spread of 40 ms or less
/// (lowest spread 39 ms); with 6 or more, 3 of 823 did at 67/35, none at 50/30.
/// </summary>
public sealed class CAnticheatTriggerbotCheck : CAnticheatCheck
{
	const double Lookback = 0.6;
	const double After = 0.05;
	// Off the body at least this long before coming onto it: a fresh crossing, not a held angle
	const double Off = 0.2;
	// The view turning slower than this (degrees a second) as the body came onto it: the player walked into it
	const double Still = 30;
	const double Burst = 0.25;
	// A standing player as a cylinder (units)
	const double Radius = 16;
	const double Height = 72;
	const int MostFiresATick = 64;

	CAnticheatAimCursor _cursor = new CAnticheatAimCursor();
	CAnticheatAimSight _sight = new CAnticheatAimSight();
	Dictionary<string, CAnticheatAimTally> _reactions = new Dictionary<string, CAnticheatAimTally>();

	public override string Id() => "triggerbot";
	public override string Title() => "Triggerbot";
	public override string Description() => "Shots fired the instant a player walks into a still crosshair, too fast and too evenly for a hand. For review: it never acts alone.";
	public override string Actions() => "log";
	public override bool StartsOn() => false;
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "shots", "integer", "Reactions to judge", "Still-crosshair reactions within the minutes below before they are judged.", 4, 60, "10", "8", "6", false );
		Setting( "median", "integer", "Median under (ms)", "Flag when the middle reaction is at most this fast…", 0, 300, "50", "67", "50", false );
		Setting( "spread", "integer", "Spread under (ms)", "…and the reactions vary by at most this much (standard deviation).", 0, 200, "30", "35", "30", false );
		Setting( "minutes", "integer", "Minutes counted", "How long a reaction keeps counting.", 1, 120, "10", "10", "20", false );
	}

	public override void OnAttack( Connection player, BaseCombatWeapon weapon )
	{
		_sight.Remember( weapon );
	}

	public override void OnTick( int budget )
	{
		var now = RealTime.Now;
		_sight.Refresh( Game.ActiveScene, now );
		_sight.Round( Connection.All.Count, budget );
		var index = 0;
		foreach ( var player in Connection.All )
			if ( _sight.Picks( index++ ) ) Look( player, now );
		_sight.Next();
	}

	void Look( Connection player, double now )
	{
		if ( !Watching( player ) ) return;
		var history = History( player ) as CAnticheatHistory;
		var id = player.SteamId.ToString();
		var oldest = _cursor.Ready( history, id, now - CAnticheatAimSight.Lag - After - 0.05 );
		var controller = _sight.Controller( player );
		if ( oldest < 0 || _sight.Seated( controller ) ) return;
		var volley = -1.0;
		for ( int back = oldest; back >= _cursor.Newest && oldest - back < MostFiresATick; back-- )
		{
			if ( !history.FireHit( back ) || history.FireTime( back ) == volley ) continue;
			volley = history.FireTime( back );
			if ( !FirstOfBurst( history, back ) || !Judged( history.FireWeapon( back ) ) ) continue;
			var victim = _sight.Named( history.FireVictim( back ) );
			var target = victim is null ? null : History( victim ) as CAnticheatHistory;
			if ( target is null ) continue;
			var reaction = Reaction( history, target, history.FireTime( back ) + CAnticheatAimSight.Lag, _sight.EyeHeight( controller ), player.Ping / 1000.0 );
			if ( reaction >= 0 ) Count( player, id, reaction, now, history.FireWeapon( back ), victim.DisplayName );
		}
	}

	// A stock gun of the server's judged list (addon guns may aim or home by design)
	bool Judged( string weapon )
	{
		var gun = _sight.Weapon( weapon );
		return gun is not null && WeaponJudged( gun );
	}

	static bool FirstOfBurst( CAnticheatHistory history, int back )
	{
		var at = history.FireTime( back );
		for ( int earlier = back + 1; earlier < history.Fires; earlier++ )
		{
			var then = history.FireTime( earlier );
			if ( at - then > Burst ) return true;
			if ( !history.FireHit( earlier ) && at - then > 0.02 ) return false;
		}

		return true;
	}

	/// <summary>
	/// Seconds from the view coming onto the target's body to the shot at <paramref name="shot"/> (on the view's
	/// timeline), or -1 when the view wasn't on the body at the shot, was already on it (a held angle), or swept onto it.
	/// </summary>
	double Reaction( CAnticheatHistory shooter, CAnticheatHistory target, double shot, double eye, double ping )
	{
		// What the shooter's screen showed of the target: its past by the view's delay both ways and the ping
		var behind = 2 * CAnticheatAimSight.Lag + Math.Clamp( ping, 0, 0.5 );
		var step = CAnticheatAimSight.Step;
		if ( Beside( shooter, target, shot, eye, behind ) != 0 ) return -1;
		var on = shot;
		for ( int k = 1; k * step <= Lookback; k++ )
		{
			var at = shot - k * step;
			var miss = Beside( shooter, target, at, eye, behind );
			if ( miss < 0 ) return -1;
			if ( miss == 0 )
			{
				on = at;
				continue;
			}

			// Came onto the body between `at` and `on`: fresh, and with the view still?
			for ( int j = 1; j * step < Off; j++ )
				if ( Beside( shooter, target, at - j * step, eye, behind ) == 0 ) return -1;
			if ( !shooter.Seek( at ) ) return -1;
			var p = shooter.SeekPitch;
			var y = shooter.SeekYaw;
			if ( !shooter.Seek( on ) ) return -1;
			var sweep = CAnticheatAim.Between( p, y, shooter.SeekPitch, shooter.SeekYaw ) / step;
			return sweep < Still ? shot - on : -1;
		}

		return -1;
	}

	// Degrees the view at `at` passes beside the target's body (0: on it), or -1 when the moment isn't held any more
	static double Beside( CAnticheatHistory shooter, CAnticheatHistory target, double at, double eye, double behind )
	{
		if ( !target.Seek( at - behind ) ) return -1;
		var fx = target.SeekX;
		var fy = target.SeekY;
		var fz = target.SeekZ;
		if ( !shooter.Seek( at ) ) return -1;
		return CAnticheatAim.Beside( shooter.SeekX, shooter.SeekY, shooter.SeekZ + eye, shooter.SeekPitch, shooter.SeekYaw, fx, fy, fz, Radius, Height );
	}

	void Count( Connection player, string id, double reaction, double now, string weapon, string victim )
	{
		if ( !_reactions.ContainsKey( id ) ) _reactions[id] = new CAnticheatAimTally();
		var tally = _reactions[id];
		tally.Add( now, reaction * 1000 );
		var since = now - Number( "minutes" ) * 60;
		var count = tally.Count( since );
		if ( count < (int)Number( "shots" ) ) return;
		var median = tally.Median( since );
		var spread = tally.Deviation( since );
		if ( median > Number( "median" ) || spread > Number( "spread" ) ) return;
		var reason = $"{count} shots in {Number( "minutes" )} min fired {Math.Round( median )} ms after a player came into a still crosshair, varying only {Math.Round( spread )} ms; a hand needs longer and varies more";
		var facts = new CAnticheatFacts();
		facts.Text( "reactions (ms), newest first", tally.List( since, 20 ) );
		facts.Add( "median (ms)", Math.Round( median ) );
		facts.Add( "spread (ms)", Math.Round( spread ) );
		facts.Text( "weapon", weapon );
		facts.Text( "last victim", victim );
		Note( player, reason, facts.Json() );
		tally.Clear();
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		_cursor.Forget( id );
		_reactions.Remove( id );
	}

	public override void OnStop()
	{
		_cursor.Clear();
		_reactions.Clear();
	}
}

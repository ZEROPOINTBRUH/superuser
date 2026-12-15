/// <summary>
/// Aimbot, by statistics over the player's hits (review only: it flags, never acts alone). For the first shot of each
/// burst that hit, the flick that brought the view onto the target is measured (<see cref="CAnticheatAimFlick"/>), and
/// three machine signatures are counted: a snap (a large turn in no time at all), a steady flick (one constant speed,
/// the plainest smoothing), and a gap-closing flick (fastest first, then each step a fixed share of the last: smoothing
/// by a factor). The share of hits on the head is watched too.
/// Calibration (CS2CD, CC-BY-4.0, 150 matches, 2026-12-06; the view cut to 30 updates a second and played as the host
/// sees it; first shots of a burst that hurt): 3,520 honest flicks. Snaps of 30° or more within two updates (0.067 s):
/// 1 honest (one player), 6 by 5 labelled cheaters; 40°: none honest. Steady flicks (4+ updates, 15°+, speed spread
/// under 0.08): 5 honest, at most 1 a player. Gap-closing flicks (spread of ratios under 0.1): 1 honest in 3,520.
/// Headshot share over 30+ hits: honest p99.9 0.60, none at 0.85 (937 players); labelled cheaters 9 of 50 at 0.85.
/// </summary>
public sealed class CAnticheatAimbotCheck : CAnticheatCheck
{
	const double Before = 0.6;
	const double After = 0.05;
	// The flick ends at the view nearest the shot within this long before it
	const double Landing = 0.15;
	// A turn faster than this (degrees a second) is part of a flick; slower steps up to Settle seconds end it
	const double Moving = 60;
	const double Settle = 0.12;
	// A gap-closing aimbot's tail (each step a share of the last) stays under Moving for longer than Settle
	const double ClosingSettle = 0.3;
	// Shots this soon after another are a burst's later shots: their flick is the burst's
	const double Burst = 0.25;
	const double SteadyDegrees = 15;
	const double ClosingDegrees = 8;
	const int ShapeSteps = 4;
	const double SteadySpread = 0.08;
	const double ClosingSpread = 0.1;
	const int MostFiresATick = 64;

	CAnticheatAimCursor _cursor = new CAnticheatAimCursor();
	CAnticheatAimPath _path = new CAnticheatAimPath();
	CAnticheatAimFlick _flick = new CAnticheatAimFlick();
	// The share and hits behind the last headshot flag (the tally starts over on a flag)
	double _headShare;
	int _headHits;
	CAnticheatAimSight _sight = new CAnticheatAimSight();
	Dictionary<string, CAnticheatAimTally> _snaps = new Dictionary<string, CAnticheatAimTally>();
	Dictionary<string, CAnticheatAimTally> _steady = new Dictionary<string, CAnticheatAimTally>();
	Dictionary<string, CAnticheatAimTally> _closing = new Dictionary<string, CAnticheatAimTally>();
	Dictionary<string, CAnticheatAimTally> _heads = new Dictionary<string, CAnticheatAimTally>();

	public override string Id() => "aimbot";
	public override string Title() => "Aimbot";
	public override string Description() => "Flicks onto targets no hand makes (a big turn in no time, one steady speed, or closing the gap by a fixed share each step) and too many hits on the head. For review: it never acts alone.";
	public override string Actions() => "log";
	public override bool StartsOn() => false;
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "snap", "number", "Snap size (degrees)", "A turn at least this big that lands on the shot within the time below counts as a snap.", 10, 90, "40", "30", "25", false );
		Setting( "snap.ms", "integer", "Snap time (ms)", "The longest time a snap may take; two network updates is 67 ms.", 20, 200, "70", "70", "70", true );
		Setting( "snaps", "integer", "Snaps to flag", "Snaps within the minutes below before a flag.", 1, 20, "2", "2", "2", false );
		Setting( "steady", "integer", "Steady flicks to flag", "Flicks at one unchanging speed within the minutes below before a flag.", 1, 20, "4", "3", "3", false );
		Setting( "closing", "integer", "Gap-closing flicks to flag", "Flicks closing a fixed share of the gap each step within the minutes below before a flag.", 1, 20, "4", "3", "2", false );
		Setting( "minutes", "integer", "Minutes counted", "How long a flick keeps counting.", 1, 120, "10", "10", "20", false );
		Setting( "head.share", "number", "Headshot share", "Flag when at least this share of the hits on players went to the head.", 0.3, 1, "0.9", "0.85", "0.8", false );
		Setting( "head.hits", "integer", "Hits before the share counts", "Hits on players within the head minutes before the share is judged.", 10, 120, "40", "30", "20", false );
		Setting( "head.minutes", "integer", "Head minutes", "How long a hit counts towards the headshot share.", 5, 240, "30", "30", "60", true );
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
		if ( oldest < 0 || _sight.Seated( _sight.Controller( player ) ) ) return;
		var volley = -1.0;
		for ( int back = oldest; back >= _cursor.Newest && oldest - back < MostFiresATick; back-- )
		{
			// One judgement per volley: the first claimed pellet of a frame
			if ( !history.FireHit( back ) || history.FireTime( back ) == volley ) continue;
			volley = history.FireTime( back );
			Judge( player, id, history, back, now );
		}
	}

	void Judge( Connection player, string id, CAnticheatHistory history, int back, double now )
	{
		var weapon = history.FireWeapon( back );
		if ( !Judged( weapon ) || _sight.Pellets( weapon ) > 1 || _sight.Named( history.FireVictim( back ) ) is null ) return;
		Tally( _heads, id ).Add( now, history.FireHead( back ) ? 1 : 0 );
		var why = Heads( id, now );
		var heads = why != "";
		if ( !heads && FirstOfBurst( history, back ) ) why = Flick( id, history, back, now );
		if ( why == "" ) return;
		var facts = new CAnticheatFacts();
		facts.Text( "weapon", weapon );
		facts.Text( "victim", history.FireVictim( back ) );
		if ( heads )
		{
			// Only what this flag measured: the share and hits before the count started over
			facts.Add( "head share", Math.Round( _headShare, 2 ) );
			facts.Add( "hits counted", _headHits );
			Note( player, why, facts.Json() );
			return;
		}

		facts.Add( "flick (degrees)", Math.Round( _flick.Degrees, 1 ) );
		facts.Add( "flick (ms)", Math.Round( _flick.Seconds * 1000 ) );
		facts.Add( "flick top speed (degrees/s)", Math.Round( _flick.TopSpeed ) );
		facts.Add( "flick top acceleration (degrees/s²)", Math.Round( _flick.TopAcceleration ) );
		facts.Add( "flick speed spread", Math.Round( _flick.SpeedSpread, 3 ) );
		facts.Add( "flick ratio spread", Math.Round( _flick.RatioSpread, 3 ) );
		var since = now - Number( "minutes" ) * 60;
		facts.Add( "snaps", Tally( _snaps, id ).Count( since ) );
		facts.Add( "steady flicks", Tally( _steady, id ).Count( since ) );
		facts.Add( "gap-closing flicks", Tally( _closing, id ).Count( since ) );
		Note( player, why, facts.Json() );
	}

	// No attack heard from them in the moments before this one's frame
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

	// The headshot share once enough hits counted (then the count starts over)
	string Heads( string id, double now )
	{
		var heads = Tally( _heads, id );
		var since = now - Number( "head.minutes" ) * 60;
		var hits = heads.Count( since );
		var share = heads.Mean( since );
		if ( hits < (int)Number( "head.hits" ) || share < Number( "head.share" ) ) return "";
		_headShare = share;
		_headHits = hits;
		heads.Clear();
		return $"{Math.Round( share * 100 )}% of {hits} hits on players went to the head in {Number( "head.minutes" )} min (flag at {Math.Round( Number( "head.share" ) * 100 )}%)";
	}

	// Measures the flick onto this hit and counts its signature; the reason when one reached its count
	string Flick( string id, CAnticheatHistory history, int back, double now )
	{
		var dx = history.FireHitX( back ) - history.FireOriginX( back );
		var dy = history.FireHitY( back ) - history.FireOriginY( back );
		var dz = history.FireHitZ( back ) - history.FireOriginZ( back );
		var at = history.FireTime( back ) + CAnticheatAimSight.Lag;
		if ( !_path.Fill( history, at - Before, at + After, CAnticheatAimSight.Step ) ) return "";
		var end = _path.Nearest( CAnticheatAim.PitchOf( dx, dy, dz ), CAnticheatAim.YawOf( dx, dy ), _path.Count - 1 - (int)Math.Round( (Landing + After) / _path.Step ) );
		var since = now - Number( "minutes" ) * 60;
		var minutes = Number( "minutes" );
		_flick.Measure( _path, end, Moving, Settle );
		if ( !_flick.Found || !Shaped() )
		{
			_flick.Measure( _path, end, Moving, ClosingSettle );
			if ( _flick.Found && Closing() ) return ClosingCounted( id, now, since, minutes );
			return "";
		}

		if ( Snap() )
			return Counted( _snaps, id, now, since, "snaps", $"snaps onto hits in {minutes} min: {Math.Round( _flick.Degrees )}° in {Math.Round( _flick.Seconds * 1000 )} ms, no hand turns that far that fast" );
		if ( Steady() )
			return Counted( _steady, id, now, since, "steady", $"flicks onto hits in {minutes} min at one unchanging speed (spread {Math.Round( _flick.SpeedSpread, 3 )}); a hand speeds up and slows down" );
		return Closing() ? ClosingCounted( id, now, since, minutes ) : "";
	}

	bool Snap() => _flick.Degrees >= Number( "snap" ) && _flick.Seconds * 1000 <= Number( "snap.ms" ) + 1;
	bool Steady() => _flick.Steps >= ShapeSteps && _flick.Degrees >= SteadyDegrees && _flick.SpeedSpread <= SteadySpread;
	bool Closing() => _flick.Steps >= ShapeSteps && _flick.Degrees >= ClosingDegrees && _flick.FastestFirst && _flick.RatioSpread <= ClosingSpread && _flick.Ratio >= 0.3 && _flick.Ratio <= 0.92;
	bool Shaped() => Snap() || Steady() || Closing();

	string ClosingCounted( string id, double now, double since, double minutes ) =>
		Counted( _closing, id, now, since, "closing", $"flicks onto hits in {minutes} min closing {Math.Round( (1 - _flick.Ratio) * 100 )}% of the gap every update, fastest first" );

	string Counted( Dictionary<string, CAnticheatAimTally> kind, string id, double now, double since, string setting, string words )
	{
		var tally = Tally( kind, id );
		tally.Add( now, _flick.Degrees );
		var count = tally.Count( since );
		if ( count < (int)Number( setting ) ) return "";
		tally.Clear();
		return $"{count} {words}";
	}

	// A stock gun of the server's judged list (addon guns may aim or home by design)
	bool Judged( string weapon )
	{
		var gun = _sight.Weapon( weapon );
		return gun is not null && WeaponJudged( gun );
	}

	static CAnticheatAimTally Tally( Dictionary<string, CAnticheatAimTally> kind, string id )
	{
		if ( !kind.ContainsKey( id ) ) kind[id] = new CAnticheatAimTally();
		return kind[id];
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		_cursor.Forget( id );
		_snaps.Remove( id );
		_steady.Remove( id );
		_closing.Remove( id );
		_heads.Remove( id );
	}

	public override void OnStop()
	{
		_cursor.Clear();
		_snaps.Clear();
		_steady.Clear();
		_closing.Clear();
		_heads.Clear();
	}
}

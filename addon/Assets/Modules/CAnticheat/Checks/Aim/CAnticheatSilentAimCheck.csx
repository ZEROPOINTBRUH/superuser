/// <summary>
/// Silent aim: a hit whose direction, as the player's machine claimed it, points where their view never was. The cheat
/// turns the bullet onto the target and leaves the camera alone, so the view everyone sees stays off it. Each claimed
/// hit is compared with the player's view over the moments around the shot (the view arrives a little after the shot,
/// see <see cref="CAnticheatAimSight.Lag"/>); a hit further off than the weapon's spread allows counts, and enough of
/// them in a while flag the player.
/// Calibration: OSAntiCheat (MIT, SilentAimDetector) found the honest tail of view-to-hit error at the first shot of a
/// burst ends at 8° (0 of 3,486 at 10° or more) and speaks after 3 hits in 20 min; s&amp;box's claims carry the shot's
/// own direction, so the honest error is the spread cone plus the view's timing, both allowed for here.
/// </summary>
public sealed class CAnticheatSilentAimCheck : CAnticheatCheck
{
	// The view is read from before the shot until after it arrived (seconds around the shot's time plus the lag)
	const double Before = 0.25;
	const double After = 0.2;
	const int MostFiresATick = 64;

	CAnticheatAimCursor _cursor = new CAnticheatAimCursor();
	CAnticheatAimPath _path = new CAnticheatAimPath();
	CAnticheatAimSight _sight = new CAnticheatAimSight();
	Dictionary<string, CAnticheatAimTally> _off = new Dictionary<string, CAnticheatAimTally>();

	public override string Id() => "silentaim";
	public override string Title() => "Silent aim";
	public override string Description() => "Hits whose direction, as the player's game reported it, points where their view never was: the bullet is aimed, the camera isn't.";
	public override string Actions() => "log,kick,ban";
	public override bool StartsOn() => false;
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "degrees", "number", "Degrees off the view", "How far past the weapon's spread a hit may land from everywhere the view was around the shot before it counts.", 3, 45, "15", "10", "6", false );
		Setting( "hits", "integer", "Off-view hits to flag", "Hits that far off the view, within the minutes below, before a flag.", 1, 20, "4", "3", "2", false );
		Setting( "minutes", "integer", "Minutes counted", "How long an off-view hit keeps counting.", 1, 120, "20", "20", "30", false );
		Setting( "range", "number", "Least distance (units)", "Closer hits are left out: up close a small turn moves the hit a long way.", 0, 2000, "128", "128", "96", true );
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
		for ( int back = oldest; back >= _cursor.Newest && oldest - back < MostFiresATick; back-- )
			if ( history.FireHit( back ) ) Judge( player, id, history, back, now );
	}

	void Judge( Connection player, string id, CAnticheatHistory history, int back, double now )
	{
		var weapon = history.FireWeapon( back );
		if ( !Judged( weapon ) || _sight.Pellets( weapon ) > 1 ) return;
		var dx = history.FireHitX( back ) - history.FireOriginX( back );
		var dy = history.FireHitY( back ) - history.FireOriginY( back );
		var dz = history.FireHitZ( back ) - history.FireOriginZ( back );
		if ( CAnticheatHistory.Length( dx, dy, dz ) < Number( "range" ) ) return;
		var pitch = CAnticheatAim.PitchOf( dx, dy, dz );
		var yaw = CAnticheatAim.YawOf( dx, dy );
		var at = history.FireTime( back ) + CAnticheatAimSight.Lag;
		if ( !_path.Fill( history, at - Before, at + After, CAnticheatAimSight.Step ) ) return;
		var gap = _path.Gap( pitch, yaw );
		var allowed = _sight.Cone( weapon ) + Number( "degrees" );
		if ( gap <= allowed ) return;
		var tally = Tally( id );
		tally.Add( now, gap );
		var since = now - Number( "minutes" ) * 60;
		var hits = tally.Count( since );
		if ( hits < (int)Number( "hits" ) ) return;
		var reason = $"{hits} hits in {Number( "minutes" )} min landed off their view (up to {Math.Round( gap )}°, allowed {Math.Round( allowed, 1 )}°)";
		var facts = new CAnticheatFacts();
		facts.Add( "off-view hits", hits );
		facts.Text( "degrees off, newest first", tally.List( since, 10 ) );
		facts.Add( "allowed (degrees)", Math.Round( allowed, 1 ) );
		facts.Text( "weapon", weapon );
		facts.Text( "victim", history.FireVictim( back ) );
		FlagWith( player, reason, facts.Json() );
		tally.Clear();
	}

	// A stock gun of the server's judged list (addon guns may aim or home by design)
	bool Judged( string weapon )
	{
		var gun = _sight.Weapon( weapon );
		return gun is not null && WeaponJudged( gun );
	}

	CAnticheatAimTally Tally( string id )
	{
		if ( !_off.ContainsKey( id ) ) _off[id] = new CAnticheatAimTally();
		return _off[id];
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		_cursor.Forget( id );
		_off.Remove( id );
	}

	public override void OnStop()
	{
		_cursor.Clear();
		_off.Clear();
	}
}

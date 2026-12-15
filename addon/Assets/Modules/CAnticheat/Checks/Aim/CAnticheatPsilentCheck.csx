/// <summary>
/// pSilent ("perfect silent"): the view jumps onto the target for the one moment the shot is sent and straight back,
/// so the player's own screen never shows it. On the host the view then has a spike in it: one update on the shot's
/// direction, the updates before and after it both far from it but close to each other. A hand can turn there and back,
/// but not within the span allowed (two network updates).
/// Calibration (CS2CD, CC-BY-4.0, 150 matches, 2026-12-06; the view cut to 30 updates a second and played as the host
/// sees it): spikes of 5° or more with the shot on the spike and the turn back inside 0.08 s: 310,154 shots; honest
/// players at most 1 per match (2 players), the one player with 4 showed true one-tick spikes at the shot in the raw
/// 64 Hz data (an unlabelled cheater), a labelled cheater had 6. Hence 5° and 2 per 10 minutes.
/// </summary>
public sealed class CAnticheatPsilentCheck : CAnticheatCheck
{
	const double Around = 0.3;
	const double Nearby = 0.15;
	// The shot's direction may sit this far from the spike, beyond the weapon's spread
	const double AimSlack = 2;
	const int MostFiresATick = 64;

	CAnticheatAimCursor _cursor = new CAnticheatAimCursor();
	CAnticheatAimPath _path = new CAnticheatAimPath();
	CAnticheatAimSight _sight = new CAnticheatAimSight();
	Dictionary<string, CAnticheatAimTally> _spikes = new Dictionary<string, CAnticheatAimTally>();

	public override string Id() => "psilent";
	public override string Title() => "pSilent";
	public override string Description() => "The view jumps onto the target just for the shot and straight back: the cheat aims for one moment the player never sees.";
	public override string Actions() => "log,kick,ban";
	public override bool StartsOn() => false;
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "degrees", "number", "Least jump (degrees)", "How far the view must jump to the shot and back to count.", 3, 45, "8", "5", "5", false );
		Setting( "jumps", "integer", "Jumps to flag", "Jumps within the minutes below before a flag.", 1, 20, "3", "2", "2", false );
		Setting( "minutes", "integer", "Minutes counted", "How long a jump keeps counting.", 1, 120, "10", "10", "30", false );
		Setting( "span", "number", "Seconds there and back", "The longest time from leaving to coming back that counts as a jump; two network updates is 0.067 s.", 0.03, 0.2, "0.08", "0.08", "0.08", true );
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
		var oldest = _cursor.Ready( history, id, now - CAnticheatAimSight.Lag - Around - 0.05 );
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
		var at = history.FireTime( back ) + CAnticheatAimSight.Lag;
		if ( !_path.Fill( history, at - Around, at + Around, CAnticheatAimSight.Step ) ) return;
		var first = (int)Math.Round( (Around - Nearby) / _path.Step );
		var jump = _path.SnapBack( CAnticheatAim.PitchOf( dx, dy, dz ), CAnticheatAim.YawOf( dx, dy ), first, _sight.Cone( weapon ) + AimSlack, Number( "degrees" ), Number( "span" ) );
		if ( jump <= 0 ) return;
		var tally = Tally( id );
		tally.Add( now, jump );
		var since = now - Number( "minutes" ) * 60;
		var jumps = tally.Count( since );
		if ( jumps < (int)Number( "jumps" ) ) return;
		var reason = $"{jumps} shots in {Number( "minutes" )} min with the view jumping onto the shot and straight back within {Number( "span" )} s ({Math.Round( tally.Mean( since ) )}° on average)";
		var facts = new CAnticheatFacts();
		facts.Add( "jumps", jumps );
		facts.Text( "jump sizes (degrees), newest first", tally.List( since, 10 ) );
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
		if ( !_spikes.ContainsKey( id ) ) _spikes[id] = new CAnticheatAimTally();
		return _spikes[id];
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		_cursor.Forget( id );
		_spikes.Remove( id );
	}

	public override void OnStop()
	{
		_cursor.Clear();
		_spikes.Clear();
	}
}

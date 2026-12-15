/// <summary>
/// Fly and noclip: rising higher off the last footing than a jump carries, staying in the air without coming down,
/// sitting inside the map's walls, or noclipping where Sandbox doesn't allow it. Allowed noclip, seats, physgun holds
/// and shoves, explosions, ladders and water are excused.
/// </summary>
public sealed class CAnticheatFlyCheck : CAnticheatMotionCheck
{
	// The body's box for the inside-the-walls test: narrower and shorter than the player, so touching a wall isn't inside it
	const float InsideRadius = 6f;
	const float InsideLow = 20f;
	const float InsideHigh = 52f;
	const double StallSeconds = 0.3;

	Dictionary<Guid, CAnticheatAirtime> _air = new Dictionary<Guid, CAnticheatAirtime>();
	Dictionary<Guid, double> _insideSince = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _noclipSince = new Dictionary<Guid, double>();

	public override string Id() => "fly";
	public override string Title() => "Fly and noclip";
	public override string Description() => "Flying (rising beyond a jump, or hanging in the air), sitting inside the map's walls, or noclipping where Sandbox doesn't allow it.";
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "rise", "integer", "Highest rise (units)", "How high above their last footing a player may get without being thrown.", 64, 1024, "220", "160", "120", false );
		Setting( "air", "number", "Air time before falling (s)", "After this long in the air a player must be coming down.", 0.5, 10, "3", "2", "1.5", false );
		Setting( "drop", "integer", "Least drop in a second (units)", "After the air time, a player must have come down at least this much in the last second.", 0, 400, "40", "80", "120", true );
		Setting( "inside", "number", "Time inside walls (s)", "Inside the map's walls for this long without noclip is flagged.", 0.1, 10, "1", "0.5", "0.3", false );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var id = player.Id;
		if ( !_air.ContainsKey( id ) ) _air[id] = new CAnticheatAirtime();
		var air = _air[id];
		var at = body.WorldPosition;
		var history = History( player ) as CAnticheatHistory;
		var noclip = NoclipAllowed( body );
		// Water holds a swimmer up (its volumes are triggers, so the footing trace finds nothing under them)
		if ( excused || fresh || noclip || history is null || history.Ticks == 0 || history.TickGrounded( 0 ) || OnLadder( at ) || InWater( at ) )
		{
			air.Ground( at.z );
			_insideSince.Remove( id );
			if ( !fresh ) Noclipping( player, body, now, id );
			return;
		}

		var verdict = air.Air( now, at.z, Number( "rise" ), Number( "air" ), 1.0, Number( "drop" ) );
		if ( verdict == CAnticheatAirtime.Rose ) Report( player, air, $"rose {Math.Round( air.Rise )} units above their last footing without a launch" );
		else if ( verdict == CAnticheatAirtime.Hovered && !Stalled( player, now ) ) Report( player, air, $"stayed {Math.Round( air.Seconds, 1 )} s in the air and came down only {Math.Round( air.Drop )} units in the last second" );
		if ( verdict != CAnticheatAirtime.None ) air.Ground( at.z );
		Inside( player, body, at, now, id );
		Noclipping( player, body, now, id );
	}

	// Hanging perfectly still in the air is the player's updates stalling, not a hover (see CAnticheatHistory.AirStill)
	bool Stalled( Connection player, double now )
	{
		var history = History( player ) as CAnticheatHistory;
		return history is not null && history.AirStill( now - 1.5, now ) >= StallSeconds;
	}

	void Report( Connection player, CAnticheatAirtime air, string reason )
	{
		var facts = new CAnticheatFacts()
			.Add( "seconds in the air", Math.Round( air.Seconds * 100.0 ) / 100.0 )
			.Add( "above last footing (units)", Math.Round( air.Rise ) )
			.Add( "down in the last second (units)", Math.Round( air.Drop ) );
		FlagWith( player, reason, facts.Json() );
	}

	// The middle of the body inside the map's solid geometry (props, doors and players don't count)
	void Inside( Connection player, GameObject body, Vector3 at, double now, Guid id )
	{
		var box = new BBox( new Vector3( -InsideRadius, -InsideRadius, InsideLow ), new Vector3( InsideRadius, InsideRadius, InsideHigh ) );
		var trace = Game.ActiveScene.Trace.Box( box, at, at ).IgnoreDynamic().WithoutTags( "player", "playercontroller", "trigger", "playerclip", "ragdoll" ).Run();
		if ( !trace.StartedSolid )
		{
			_insideSince.Remove( id );
			return;
		}

		if ( !_insideSince.ContainsKey( id ) ) _insideSince[id] = now;
		var seconds = now - _insideSince[id];
		if ( seconds < Number( "inside" ) ) return;
		var wall = trace.GameObject is null ? "the world" : trace.GameObject.Name;
		var facts = new CAnticheatFacts().Add( "seconds inside", Math.Round( seconds * 100.0 ) / 100.0 ).Text( "inside", wall )
			.Text( "at", $"{Math.Round( at.x )}, {Math.Round( at.y )}, {Math.Round( at.z )}" );
		FlagWith( player, $"inside the map's walls ({wall}) for {Math.Round( seconds, 1 )} s without noclip", facts.Json() );
		_insideSince.Remove( id );
	}

	// Noclip on although Sandbox doesn't allow it them (Sandbox turns it off on their machine; a cheat keeps it)
	void Noclipping( Connection player, GameObject body, double now, Guid id )
	{
		var sandbox = body.Components.Get<Player>();
		if ( sandbox is null || !sandbox.IsNoclipping || ServerSettings.CanNoclip( player ) )
		{
			_noclipSince.Remove( id );
			return;
		}

		if ( !_noclipSince.ContainsKey( id ) ) _noclipSince[id] = now;
		if ( now - _noclipSince[id] < 1.0 ) return;
		FlagWith( player, "noclipping although Sandbox doesn't allow them noclip", new CAnticheatFacts().Add( "seconds", Math.Round( now - _noclipSince[id], 1 ) ).Json() );
		_noclipSince.Remove( id );
	}

	public override void Forget( Connection player )
	{
		var id = player.Id;
		_air.Remove( id );
		_insideSince.Remove( id );
		_noclipSince.Remove( id );
	}
}

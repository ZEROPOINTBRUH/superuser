/// <summary>
/// Air jumps: a player gaining about a jump's upward speed while in the air, with nothing under their feet before it,
/// at it (a wider look, ragdolls and props the host sees a little off included) or just after it, and nothing that
/// throws players behind it (explosions, seats, physguns, ladders, water, allowed noclip, staff commands). The engine
/// lets a player jump only from the ground or just after leaving it, so a jump in mid-air is a cheat. Blocking puts
/// the player back where they last stood. Right after a spawn flags are only logged.
/// </summary>
public sealed class CAnticheatAirJumpCheck : CAnticheatMotionCheck
{
	// Vertical speed is read over this span either side of a tick. The host sees a remote player's height smoothed by
	// interpolation: on the VM (2026-12-06, 60 updates/s) a client's mid-air jump of 300 read 197-259 units/s over 50 ms
	// spans but 272-295 over 100 ms, so 100 ms reads the whole kick
	const double Span = 0.1;
	// After the kick the player stays off the ground at least this long (a step up onto a ledge isn't a jump)
	const double After = 0.12;
	// The wider support test at the kick: anything this far below the feet, or this far around them, held them
	const float SupportDepth = 24f;
	const float SupportRadius = 20f;
	// Every movement check leaves a player alone this long after being put back
	const double PutBackSeconds = 1.5;
	const double StallSeconds = 0.3;
	// The engine's jump speed, when a controller reads none
	const double EngineJump = 268.3281572999747;

	Dictionary<Guid, double> _doneTo = new Dictionary<Guid, double>();
	Dictionary<Guid, double> _spawnedAt = new Dictionary<Guid, double>();
	CAnticheatAirJump _find = new CAnticheatAirJump();

	public override string Id() => "airjump";
	public override string Title() => "Air jump";
	public override string Description() => "Jumping again in mid-air (double jumps, air walking): an upward kick of about a jump's speed with nothing under the feet.";
	// Log only out of the box: map jump pads and addon movement (jetpacks, double-jump items) push players up in the
	// air on their own machine and read as air jumps (owners who want the put-back choose block)
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "kick", "number", "Least upward kick (share of a jump)", "A gain in upward speed in the air at least this share of the player's jump speed is a jump.", 0.2, 2, "0.8", "0.65", "0.5", false );
		Setting( "grace", "number", "Grace past the late-jump time (s)", "The engine lets a player jump for a moment after walking off an edge (the controller's coyote time: 0.19 s in Sandbox); a jump within that time and this much more isn't an air jump.", 0, 1, "0.1", "0.06", "0.04", true );
		Setting( "spawn", "integer", "Log only after spawning (s)", "Flags this soon after a player spawns are logged, never acted on.", 0, 120, "10", "5", "5", false );
		Setting( "staff", "number", "Staff move grace (s)", "A player's kicks this soon after a staff command moved or pushed them (bring, goto, send, slap) are forgiven.", 0, 30, "5", "3", "2", true );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var id = player.Id;
		var latest = now - After;
		var since = _doneTo.ContainsKey( id ) ? _doneTo[id] : latest;
		if ( fresh ) _spawnedAt[id] = now;
		var history = History( player ) as CAnticheatHistory;
		var at = body.WorldPosition;
		if ( history is null || excused || fresh || latest <= since || NoclipAllowed( body ) || Noclipping( body ) || OnLadder( at ) || InWater( at ) || MovedLately( id, now, Number( "staff" ) ) )
		{
			_doneTo[id] = Math.Max( since, latest );
			return;
		}

		_doneTo[id] = latest;
		var controller = body.Components.Get<PlayerController>();
		var jump = controller is null || controller.JumpSpeed <= 0 ? EngineJump : controller.JumpSpeed;
		var grace = (controller is null ? 0.0 : Math.Max( 0.0, controller.CoyoteTime )) + Number( "grace" );
		var gravity = -Game.ActiveScene.PhysicsWorld.Gravity.z;
		if ( gravity <= 0 ) return;
		// A stall of the player's updates in the air makes the catch-up look like a kick (see CAnticheatHistory.AirStill)
		if ( history.AirStill( since - 2 * Span - grace, latest + After ) >= StallSeconds ) return;
		if ( !_find.Find( history, since, latest, Span, grace, After, gravity, Number( "kick" ) * jump ) ) return;
		if ( Supported( body ) ) return;
		Report( player, history, now, jump, id );
		_doneTo[id] = now;
	}

	void Report( Connection player, CAnticheatHistory history, double now, double jump, Guid id )
	{
		var kick = Math.Round( _find.Kick );
		var air = Math.Round( _find.Airborne * 100.0 ) / 100.0;
		var facts = new CAnticheatFacts()
			.Add( "upward kick (units/s)", kick )
			.Add( "jump speed (units/s)", Math.Round( jump ) )
			.Add( "in the air before it (s)", air )
			.Add( "above last footing (units)", Math.Round( _find.FromZ - _find.BackZ ) )
			.Text( "last footing", $"{Math.Round( _find.BackX )}, {Math.Round( _find.BackY )}, {Math.Round( _find.BackZ )}" );
		var reason = $"jumped in mid-air: +{kick} units/s upward after {air} s off the ground (a jump is {Math.Round( jump )})";
		var spawned = _spawnedAt.ContainsKey( id ) ? _spawnedAt[id] : -1000.0;
		if ( now - spawned < Number( "spawn" ) )
		{
			Note( player, reason + ", just after spawning", facts.Json() );
			return;
		}

		if ( !FlagWith( player, reason, facts.Json() ) ) return;
		var net = CAnticheatNet.Ensure( Game.ActiveScene );
		if ( net is null ) return;
		net.SendPutBack( player, new Vector3( _find.BackX, _find.BackY, _find.BackZ ) );
		history.Excuse( now + PutBackSeconds );
	}

	// Something under or right around the feet just before the kick that the host's per-frame footing missed: a ragdoll,
	// or a prop a little off where the player's machine had it
	bool Supported( GameObject body )
	{
		var from = new Vector3( _find.FromX, _find.FromY, _find.FromZ );
		var feet = new BBox( new Vector3( -SupportRadius, -SupportRadius, 0f ), new Vector3( SupportRadius, SupportRadius, 4f ) );
		var trace = Game.ActiveScene.Trace.Box( feet, from + Vector3.Up * 4f, from + Vector3.Down * SupportDepth )
			.IgnoreGameObjectHierarchy( body.Root )
			.WithoutTags( "trigger" )
			.Run();
		return trace.Hit || trace.StartedSolid;
	}

	// Noclip on, allowed or not: flying is the fly check's
	static bool Noclipping( GameObject body )
	{
		var sandbox = body.Components.Get<Player>();
		return sandbox is not null && sandbox.IsNoclipping;
	}

	public override void OnStop()
	{
		CAnticheatNet.Remove( Game.ActiveScene );
	}

	public override void Forget( Connection player )
	{
		var id = player.Id;
		_doneTo.Remove( id );
		_spawnedAt.Remove( id );
	}
}

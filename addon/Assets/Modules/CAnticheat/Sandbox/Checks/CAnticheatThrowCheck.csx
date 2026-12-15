/// <summary>
/// Throw and launch speed: the player's own machine says how hard to throw. A hand throw sends the velocity it wants
/// (Sandbox's is the hand's throw speed, 500 units/s, the way the player looks) and a physgun launch sends the force
/// (2000 units/s); the host applies either as it comes. This check reads each moving body's speed just before and just
/// after the push and holds the change against what the tool throws. Blocking takes the excess off (or restores the
/// prior velocity on invalid forces), so the object flies at what the tool allows.
/// </summary>
public sealed class CAnticheatThrowCheck : CAnticheatPropCheck
{
	// Sandbox's Physgun.LaunchForce: the speed one launch adds (units/s)
	const float LaunchSpeed = 2000f;
	const int MostPending = 64;
	const int MostRootBodies = 16;

	List<Rigidbody> _bodies = new List<Rigidbody>();
	List<Vector3> _before = new List<Vector3>();
	List<Connection> _who = new List<Connection>();
	List<float> _limits = new List<float>();
	List<bool> _launches = new List<bool>();

	public override string Id() => "throw";
	public override string Title() => "Throw speed";
	public override string Description() => "Objects thrown by hand or launched with the physgun much faster than the hand or the physgun throws: the player's game names the speed and the server applies it. Blocking takes the excess off the throw.";

	public override void Define()
	{
		Setting( "slack", "integer", "Speed slack (%)", "How much faster than the tool's own throw an object may leave.", 0, 400, "50", "25", "10", false );
		Setting( "margin", "integer", "Speed margin (units/s)", "Speed on top of the slack, for knocks and gravity in the same physics step.", 0, 2000, "300", "200", "100", true );
	}

	public override void Join( Component hook )
	{
		var props = hook as CAnticheatPropHook;
		if ( props is not null ) props.Throw = this;
	}

	/// <summary>
	/// A physgun launch, freeze or unfreeze the player's machine asked for (the host asks the object first, then pushes):
	/// record every moving body on the root (ragdolls, vehicles, multi-part props included) before the push lands.
	/// </summary>
	public void Launching( GameObject root, IPhysgunEvent.GrabEvent e )
	{
		if ( e.Cancelled || root is null || !Watching( e.Grabber ) ) return;
		var seen = 0;
		foreach ( var body in root.Components.GetAll<Rigidbody>( FindMode.EverythingInSelfAndDescendants ) )
		{
			if ( ++seen > MostRootBodies ) break;
			Remember( body, e.Grabber, LaunchSpeed, true );
		}
	}

	/// <summary>A hand let go of an object to throw it (the push lands right after).</summary>
	public void Thrown( GameObject root, Player player )
	{
		var who = player.Network.Owner;
		if ( root is null || !Watching( who ) ) return;
		var carry = player.Components.Get<PlayerCarry>();
		var body = carry is null ? null : carry.HeldBody;
		if ( body is null || !body.IsValid() || body.GameObject.Root != root )
			body = root.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants );
		Remember( body, who, carry is null ? 500f : carry.ThrowSpeed, false );
	}

	void Remember( Rigidbody body, Connection who, float limit, bool launch )
	{
		if ( body is null || !body.IsValid() || !body.MotionEnabled || _bodies.Count >= MostPending ) return;
		for ( int i = 0; i < _bodies.Count; i++ )
			if ( _bodies[i] == body ) return;
		var vel = body.Velocity;
		if ( vel.IsNaN || vel.IsInfinity ) vel = Vector3.Zero;
		_bodies.Add( body );
		_before.Add( vel );
		_who.Add( who );
		_limits.Add( limit );
		_launches.Add( launch );
	}

	/// <summary>Once a physics step: the push of each throw noted since has landed.</summary>
	public void Settle()
	{
		if ( _bodies.Count == 0 ) return;
		try
		{
			for ( int i = 0; i < _bodies.Count; i++ ) Judge( _bodies[i], _before[i], _who[i], _limits[i], _launches[i] );
		}
		finally
		{
			ClearTransient();
		}
	}

	public override void ClearTransient()
	{
		if ( _bodies.Count == 0 ) return;
		_bodies.Clear();
		_before.Clear();
		_who.Clear();
		_limits.Clear();
		_launches.Clear();
	}

	void Judge( Rigidbody body, Vector3 before, Connection who, float limit, bool launch )
	{
		// A freeze stops the body: no push to judge
		if ( body is null || !body.IsValid() || !body.MotionEnabled || !Watching( who ) ) return;
		var after = body.Velocity;
		var push = after - before;
		var change = push.Length;
		var invalid = after.IsNaN || after.IsInfinity || push.IsNaN || push.IsInfinity || float.IsNaN( change ) || float.IsInfinity( change );
		var allowed = limit * (1f + (float)Number( "slack" ) / 100f) + (float)Number( "margin" );
		if ( !invalid && change <= allowed ) return;
		var name = CAnticheatReach.Name( body.GameObject.Root );
		var tool = launch ? "launched with the physgun" : "thrown by hand";
		var facts = new CAnticheatFacts()
			.Text( "object", name )
			.Add( "tool's throw (units/s)", Math.Round( limit ) )
			.Add( "allowed (units/s)", Math.Round( allowed ) );
		if ( invalid ) facts.Text( "speed added (units/s)", "invalid" );
		else facts.Add( "speed added (units/s)", Math.Round( change ) );
		var speedText = invalid ? "an invalid speed" : $"{Math.Round( change )} units/s";
		if ( !FlagWith( who, $"{name} {tool} at {speedText}, the {(launch ? "physgun" : "hand")} throws at {Math.Round( limit )}", facts.Json() ) ) return;
		body.Velocity = invalid || change <= 0.001f ? before : before + push.Normal * allowed;
	}
}

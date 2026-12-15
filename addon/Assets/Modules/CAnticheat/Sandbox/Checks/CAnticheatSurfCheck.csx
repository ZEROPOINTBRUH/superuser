/// <summary>
/// Prop surf and prop fly: riding something the player moves themselves. Standing on a prop their own hand carries, one
/// their own physgun holds (including props welded to it), or an object their own game moves (one their machine owns),
/// and being lifted or carried by it; or a body fixed to something that isn't a seat (sitting fixes the body to the
/// seat; anything else carries the player wherever it goes, and the movement checks take it for a seat).
/// </summary>
public sealed class CAnticheatSurfCheck : CAnticheatMotionCheck
{
	const int MostPlayers = 256;

	Dictionary<Guid, Guid> _rideRoot = new Dictionary<Guid, Guid>();
	Dictionary<Guid, double> _rideSince = new Dictionary<Guid, double>();
	Dictionary<Guid, Vector3> _rideFrom = new Dictionary<Guid, Vector3>();
	Dictionary<Guid, double> _fixedSince = new Dictionary<Guid, double>();
	List<GameObject> _scratchRoots = new List<GameObject>();
	HashSet<Guid> _scratchVisited = new HashSet<Guid>();

	public override string Id() => "surf";
	public override string Title() => "Prop surf";
	public override string Description() => "Riding something the player moves themselves: a prop their own hand carries, one their own physgun holds (or something welded to it), or an object their own game moves, lifting or carrying them; or a body fixed to something that isn't a seat. Log only out of the box.";
	public override string DefaultAction() => "log";
	public override string Actions() => "log,kick,ban";

	public override void Define()
	{
		Setting( "seconds", "number", "Ride time (s)", "How long a player rides it before the lift or the speed is judged.", 0.2, 10, "1.5", "1", "0.5", false );
		Setting( "rise", "integer", "Lift (units)", "How far up a ride may carry the player in that time.", 16, 1024, "128", "96", "64", false );
		Setting( "seat", "number", "Fixed without a seat (s)", "How long a body may stay fixed to something that isn't a seat.", 0.2, 30, "2", "1", "0.5", false );
	}

	public override void Look( Connection player, GameObject body, double now, bool excused, bool fresh )
	{
		var owner = body.Components.Get<Player>();
		if ( fresh || owner is null )
		{
			Forget( player );
			return;
		}

		// A body fixed to something reads as seated to the movement checks: looked at whatever excuses the player
		Fixed( player, body, now );
		var root = excused ? null : CAnticheatReach.Underfoot( owner );
		var how = root is null ? null : Ridden( player, owner, root );
		if ( how is null )
		{
			_rideRoot.Remove( player.Id );
			return;
		}

		Ride( player, body, root, how, now );
	}

	// What makes the ridden object (or a prop welded to it) the player's own doing (null when nothing does)
	string Ridden( Connection player, Player owner, GameObject root )
	{
		if ( root == owner.GameObject.Root ) return null;
		if ( root.Network.Owner is not null && root.Network.Owner.Id == player.Id ) return "move with their own game";
		var carry = owner.Components.Get<PlayerCarry>();
		var held = carry is null ? null : carry.Held;
		if ( held is not null && held.IsValid() && CAnticheatReach.Connected( root, held.Root, _scratchRoots, _scratchVisited ) ) return "carry";
		var gun = CAnticheatReach.PhysgunOf( player );
		if ( gun is null ) return null;
		if ( CAnticheatReach.ActivelyHolds( gun, root ) ) return "hold with the physgun";
		var grabbed = gun._state.GameObject;
		if ( grabbed is not null && grabbed.IsValid() && CAnticheatReach.Connected( root, grabbed.Root, _scratchRoots, _scratchVisited ) ) return "hold with the physgun";
		var hovered = gun._stateHovered;
		if ( hovered.Pulling && hovered.GameObject is not null && hovered.GameObject.IsValid()
			&& CAnticheatReach.Connected( root, hovered.GameObject.Root, _scratchRoots, _scratchVisited ) ) return "hold with the physgun";
		return null;
	}

	void Ride( Connection player, GameObject body, GameObject root, string how, double now )
	{
		var id = player.Id;
		var at = body.WorldPosition;
		if ( !_rideRoot.ContainsKey( id ) || _rideRoot[id] != root.Id )
		{
			if ( !_rideRoot.ContainsKey( id ) && _rideRoot.Count >= MostPlayers ) return;
			_rideRoot[id] = root.Id;
			_rideSince[id] = now;
			_rideFrom[id] = at;
			return;
		}

		var time = now - _rideSince[id];
		if ( time < Number( "seconds" ) ) return;
		var from = _rideFrom[id];
		_rideSince[id] = now;
		_rideFrom[id] = at;
		var rise = at.z - from.z;
		var across = Math.Sqrt( (at.x - from.x) * (at.x - from.x) + (at.y - from.y) * (at.y - from.y) );
		var fast = FullSpeed( body ) * 1.5 * time;
		if ( rise < Number( "rise" ) && across <= fast ) return;
		var name = CAnticheatReach.Name( root );
		var facts = new CAnticheatFacts()
			.Text( "ridden", name )
			.Text( "how", how )
			.Add( "rose (units)", Math.Round( rise ) )
			.Add( "across (units)", Math.Round( across ) )
			.Add( "in (s)", Math.Round( time, 1 ) );
		FlagWith( player, $"rode {name}, which they {how}, {Math.Round( rise )} units up and {Math.Round( across )} across in {Math.Round( time, 1 )} s", facts.Json() );
	}

	// A body fixed to something: sitting fixes it to a seat; anything else carries the player past the movement checks
	void Fixed( Connection player, GameObject body, double now )
	{
		var id = player.Id;
		var parent = body.Parent;
		// Sandbox's own test for sitting: something to sit on above the body
		if ( parent is null || body.Root == body || body.GetComponentInParent<ISitTarget>( false ) is not null )
		{
			_fixedSince.Remove( id );
			return;
		}

		if ( !_fixedSince.ContainsKey( id ) )
		{
			if ( _fixedSince.Count < MostPlayers ) _fixedSince[id] = now;
			return;
		}

		var time = now - _fixedSince[id];
		if ( time < Number( "seat" ) ) return;
		_fixedSince[id] = now;
		var name = CAnticheatReach.Name( body.Root );
		var facts = new CAnticheatFacts().Text( "fixed to", name ).Add( "for (s)", Math.Round( time, 1 ) );
		FlagWith( player, $"rode {name} without a seat (their body is fixed to it) for {Math.Round( time, 1 )} s", facts.Json() );
	}

	public override void Forget( Connection player )
	{
		_rideRoot.Remove( player.Id );
		_rideSince.Remove( player.Id );
		_rideFrom.Remove( player.Id );
		_fixedSince.Remove( player.Id );
	}
}

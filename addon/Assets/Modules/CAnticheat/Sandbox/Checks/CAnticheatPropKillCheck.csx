/// <summary>
/// Prop kills: hurting other players with props the player threw or holds (Sandbox remembers who handled a prop for a
/// few seconds after it was let go). Behaviour, not proof, so it flags for review. Props a player's blast flung
/// (Gameplay's flung tag) aren't throws; servers whose prop protection lets prop kills through, and servers with PvP
/// off (nobody can be hurt), are left alone. Prop protection's prop-kill rule stops the damage itself; this check
/// records who keeps trying, deduplicating rapid bounces from one incident. Blocking stops the hit.
/// </summary>
public sealed class CAnticheatPropKillCheck : CAnticheatCheck
{
	// Gameplay's tag on a body a player's blast flung (SuperuserGameplayHooks.FlungTag): their hit, not a throw
	const string FlungTag = "superuser_flung";
	// PropProtection's prop-kill rule: "off" lets prop kills through on purpose
	const string PropKillSetting = "propprotection.prop_kill";
	const double ReadSeconds = 5;
	// One bouncing or multi-part prop hitting the same victim within this window counts as one incident
	const double HitCooldown = 1.0;
	const int MostPairs = 512;

	CAnticheatRate _hits = new CAnticheatRate();
	Dictionary<string, double> _lastHit = new Dictionary<string, double>();
	List<string> _expired = new List<string>();
	List<GameObject> _connected = new List<GameObject>();
	HashSet<Guid> _visited = new HashSet<Guid>();
	bool _killsAllowed;
	double _readAt = -100;

	public override string Id() => "propkill";
	public override string Title() => "Prop kills";
	public override string Description() => "Players who keep hurting others with props they threw or hold. Log only out of the box (it judges behaviour); left alone while prop protection lets prop kills through or PvP is off.";
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "hits", "integer", "Hits on players", "Prop hits on other players, in the window below, before a flag.", 1, 50, "4", "3", "2", false );
		Setting( "window", "integer", "Window (s)", "The time over which prop hits are counted.", 10, 600, "60", "60", "120", false );
	}

	public override void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		var info = e.DamageInfo;
		var victim = e.Victim;
		if ( info is null || victim is null || !victim.IsValid() || info.Tags is null || !info.Tags.Has( "impact" ) ) return;
		var target = victim.Root.Components.Get<Player>();
		var attacker = info.Attacker;
		if ( target is null || attacker is null || !attacker.IsValid() ) return;
		var prop = attacker.Root;
		// Only props a player handled in the last seconds (Sandbox's throw memory), never one a blast flung
		if ( prop.Components.Get<Player>() is not null || prop.Tags.Has( FlungTag ) || !Handled( prop ) ) return;
		var by = e.Instigator;
		var thrower = by is null || !by.IsValid() ? null : by.Components.Get<Player>();
		var who = thrower is null ? null : thrower.Network.Owner;
		var hurt = target.Network.Owner;
		if ( who is null || (hurt is not null && hurt.Id == who.Id) || !Watching( who ) || Allowed() ) return;
		var now = RealTime.Now;
		var victimId = hurt is null ? victim.Root.Id.ToString() : hurt.Id.ToString();
		if ( Debounced( who.Id.ToString() + "|" + victimId, now ) ) return;
		var window = Number( "window" );
		var count = _hits.Hit( who.Id.ToString(), now, window );
		if ( count < Number( "hits" ) ) return;
		var name = CAnticheatReach.Name( prop );
		var victimName = hurt is null ? CAnticheatReach.Name( victim.Root ) : hurt.DisplayName;
		var facts = new CAnticheatFacts()
			.Add( "hits", count )
			.Add( "in (s)", window )
			.Text( "prop", name )
			.Text( "victim", victimName )
			.Add( "damage", Math.Round( info.Damage, 1 ) );
		if ( FlagWith( who, $"hit players with props they threw or held {count} times in {window} s (latest: {name} into {victimName})", facts.Json() ) ) e.Cancelled = true;
	}

	bool Debounced( string pair, double now )
	{
		if ( _lastHit.ContainsKey( pair ) && now - _lastHit[pair] < HitCooldown ) return true;
		if ( _lastHit.Count >= MostPairs && !_lastHit.ContainsKey( pair ) ) PrunePairs( now );
		if ( _lastHit.Count < MostPairs || _lastHit.ContainsKey( pair ) ) _lastHit[pair] = now;
		return false;
	}

	void PrunePairs( double now )
	{
		_expired.Clear();
		foreach ( var key in _lastHit.Keys )
			if ( now - _lastHit[key] >= HitCooldown ) _expired.Add( key );
		for ( int i = 0; i < _expired.Count; i++ ) _lastHit.Remove( _expired[i] );
		if ( _lastHit.Count >= MostPairs ) _lastHit.Clear();
	}

	// Handled by a player in the last seconds (Sandbox's throw memory), or bidirectionally joined to one (and not blast-flung)
	bool Handled( GameObject prop )
	{
		CAnticheatReach.CollectConnected( prop, _connected, _visited );
		var handled = false;
		for ( int i = 0; i < _connected.Count; i++ )
		{
			var root = _connected[i];
			if ( root.Tags.Has( FlungTag ) ) return false;
			if ( DamageBlame.GetThrownVelocity( root ).HasValue ) handled = true;
		}

		return handled;
	}

	// PvP off (nobody can be hurt) or prop protection letting prop kills through: the server allows it
	bool Allowed()
	{
		var now = RealTime.Now;
		if ( now - _readAt >= ReadSeconds )
		{
			_readAt = now;
			try
			{
				_killsAllowed = Superuser.SettingValue( PropKillSetting ) == "off";
			}
			catch ( Exception )
			{
				// Prop protection isn't running
				_killsAllowed = false;
			}
		}

		return _killsAllowed || !ServerSettings.AllowPvp;
	}

	public override void OnLeave( Connection player )
	{
		var prefix = player.Id.ToString();
		_hits.Forget( prefix );
		_expired.Clear();
		foreach ( var key in _lastHit.Keys )
			if ( key.StartsWith( prefix + "|" ) || key.EndsWith( "|" + prefix ) ) _expired.Add( key );
		for ( int i = 0; i < _expired.Count; i++ ) _lastHit.Remove( _expired[i] );
	}
}

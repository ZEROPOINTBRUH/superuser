/// <summary>
/// What the aim checks read from the game, kept by each of them: the players' controllers (found again once a second),
/// whether one sits in a seat or vehicle (its view is then turned with the seat, so the aim rules can't read it), eye
/// heights, and each weapon's spread cone and pellets, read once per weapon from its settings.
/// </summary>
public sealed class CAnticheatAimSight
{
	/// <summary>
	/// Seconds the host shows a player's view behind the shots it hears from them: the engine plays synced values two
	/// network updates late (30 updates a second), while shots arrive as they are sent.
	/// </summary>
	public const double Lag = 2.0 / 30.0;

	/// <summary>The network's update interval: the host learns a player's view this often.</summary>
	public const double Step = 1.0 / 30.0;

	const double RefreshSeconds = 1;
	const int MostPlayers = 256;
	const int MostWeapons = 128;

	Dictionary<string, PlayerController> _controllers = new Dictionary<string, PlayerController>();
	Dictionary<string, Connection> _byName = new Dictionary<string, Connection>();
	Dictionary<string, double> _cones = new Dictionary<string, double>();
	Dictionary<string, int> _pellets = new Dictionary<string, int>();
	Dictionary<string, GameObject> _objects = new Dictionary<string, GameObject>();
	double _refreshedAt = -100;
	int _start;
	int _count;
	int _budget;

	/// <summary>Leave fires through this time out, even for players not visited during a slowdown.</summary>
	public double SkipThrough { get; private set; }

	/// <summary>Starts a round of at most <paramref name="budget"/> players when the host's view history is reliable.</summary>
	public bool Round( CAnticheatCheck check, double now, int budget )
	{
		var module = check.Runtime as CAnticheatModule;
		if ( module is null || !module.AimReady ) return false;
		SkipThrough = module.AimHealth.ResumeAt;
		Refresh( Game.ActiveScene, now );
		_count = Math.Max( Connection.All.Count, 1 );
		_budget = Math.Max( budget, 1 );
		_start = _start % _count;
		return true;
	}

	/// <summary>Whether the round looks at the player at <paramref name="index"/> in the list of players online.</summary>
	public bool Picks( int index ) => (index - _start + _count) % _count < _budget;

	/// <summary>Ends the round: the next one starts after the players this one looked at.</summary>
	public void Next()
	{
		_start = (_start + _budget) % _count;
	}

	/// <summary>Finds the players' controllers again when a second has passed.</summary>
	public void Refresh( Scene scene, double now )
	{
		if ( scene is null || now - _refreshedAt < RefreshSeconds ) return;
		_refreshedAt = now;
		_controllers.Clear();
		_byName.Clear();
		var seen = 0;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
		{
			if ( ++seen > MostPlayers ) break;
			var owner = controller.GameObject.Network.Owner;
			if ( owner is null ) continue;
			_controllers[owner.SteamId.ToString()] = controller;
			_byName[owner.DisplayName ?? ""] = owner;
		}
	}

	public PlayerController Controller( Connection player )
	{
		var id = player is null ? null : player.SteamId.ToString();
		return id is not null && _controllers.ContainsKey( id ) ? _controllers[id] : null;
	}

	/// <summary>The player of that name (a hit's victim), or null for anything else.</summary>
	public Connection Named( string name ) => name is not null && _byName.ContainsKey( name ) ? _byName[name] : null;

	/// <summary>No controller, or sitting (a chair or a vehicle): the synced view is then turned with the seat.</summary>
	public bool Seated( PlayerController controller )
	{
		if ( controller is null || !controller.IsValid() ) return true;
		return controller.Mode is Sandbox.Movement.SitMoveMode;
	}

	/// <summary>Eye height above the feet (crouching lowers it).</summary>
	public double EyeHeight( PlayerController controller )
	{
		if ( controller is null || !controller.IsValid() ) return 64;
		return controller.EyePosition.z - controller.WorldPosition.z;
	}

	/// <summary>
	/// Notes the weapon that just attacked (by its object's name, as the history records it) and, the first time, reads
	/// its spread cone and pellets.
	/// </summary>
	public void Remember( BaseCombatWeapon weapon )
	{
		if ( weapon is null || !weapon.IsValid() ) return;
		var name = weapon.GameObject.Name ?? "";
		if ( _objects.ContainsKey( name ) || _objects.Count < MostWeapons ) _objects[name] = weapon.GameObject;
		if ( _cones.ContainsKey( name ) || _cones.Count >= MostWeapons ) return;
		var cone = 0.0;
		var pellets = 1;
		try
		{
			var values = weapon.Serialize() as JsonObject;
			var ballistics = values is null ? null : values["Ballistics"] as JsonObject;
			if ( ballistics is not null )
			{
				cone = Widest( ballistics["SpreadBase"] ) + Widest( ballistics["SpreadGrowth"] );
				pellets = ballistics["Pellets"] is null ? 1 : (int)Number( ballistics["Pellets"].ToString() );
			}

			cone *= weapon.SpreadScale;
		}
		catch ( Exception e )
		{
			Log.Warning( $"CAnticheat: the weapon {name} couldn't be read: {e.Message}" );
		}

		_cones[name] = cone;
		_pellets[name] = Math.Max( pellets, 1 );
	}

	/// <summary>The widest a weapon's shots stray from the view (degrees; 0 when it hasn't fired yet).</summary>
	public double Cone( string weapon ) => weapon is not null && _cones.ContainsKey( weapon ) ? _cones[weapon] : 0;

	/// <summary>The weapon's object last heard attacking under that name (null when none, or gone): for the weapon lists.</summary>
	public GameObject Weapon( string weapon )
	{
		if ( weapon is null || !_objects.ContainsKey( weapon ) ) return null;
		var thing = _objects[weapon];
		return thing is not null && thing.IsValid() ? thing : null;
	}

	public int Pellets( string weapon ) => weapon is not null && _pellets.ContainsKey( weapon ) ? _pellets[weapon] : 1;

	// "0.2,0.2" (x wide, y tall): the larger
	static double Widest( JsonNode node )
	{
		if ( node is null ) return 0;
		var parts = node.ToString().Split( ',' );
		var most = 0.0;
		for ( int i = 0; i < parts.Length && i < 4; i++ ) most = Math.Max( most, Math.Abs( Number( parts[i] ) ) );
		return most;
	}

	// A number as the engine writes it ("-0.300000012", "1E-05"); 0 when it isn't one
	static double Number( string text )
	{
		var value = 0.0;
		var place = 0.0;
		var sign = 1.0;
		var exponent = 0;
		var exponentSign = 1;
		var inExponent = false;
		var digits = 0;
		foreach ( var c in (text ?? "").Trim().Trim( '"' ) )
		{
			if ( c == '-' && !inExponent && digits == 0 ) sign = -1.0;
			else if ( c == '-' && inExponent ) exponentSign = -1;
			else if ( c == '.' && place == 0 && !inExponent ) place = 0.1;
			else if ( (c == 'E' || c == 'e') && digits > 0 && !inExponent ) inExponent = true;
			else if ( c >= '0' && c <= '9' && inExponent ) exponent = Math.Min( exponent * 10 + (c - '0'), 300 );
			else if ( c >= '0' && c <= '9' )
			{
				digits++;
				if ( place > 0 )
				{
					value += (c - '0') * place;
					place *= 0.1;
				}
				else value = value * 10 + (c - '0');
			}
			else if ( c != '+' ) return 0;
		}

		return sign * value * Math.Pow( 10, exponentSign * exponent );
	}
}

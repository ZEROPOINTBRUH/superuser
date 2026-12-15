/// <summary>
/// What CAnticheat needs to know about the players online: each one's rank and immunity (from Superuser's shared
/// rank list, read again only when it changes), who counts as staff (a rank above everyone's default), and their
/// histories: position, aim and footing each host frame from each player's controller, attacks and claimed hits as they come.
/// </summary>
public sealed class CAnticheatPlayers
{
	const double HookSeconds = 1;
	// Ticks at most 100 a second, so a fast host keeps several seconds in the ring
	const double TickGap = 0.01;
	const float FootRadius = 12f;
	const float GroundReach = 6f;
	// Held props aren't floors: a prop this far under the feet counts as under them (a jump lifts the feet ~45 units,
	// so a prop pulled in below an airborne player is let go before it reaches them)
	const float FloorDepth = 32f;
	const int MostPlayers = 256;

	string _ranksText;
	Dictionary<string, string> _ranks = new Dictionary<string, string>();
	Dictionary<string, long> _immunity = new Dictionary<string, long>();
	Dictionary<string, string> _floors = new Dictionary<string, string>();
	double _hookedAt = -100;

	/// <summary>The player's rank id ("" when unknown).</summary>
	public string Rank( Scene scene, string steamId )
	{
		Refresh( scene );
		return steamId is not null && _ranks.ContainsKey( steamId ) ? _ranks[steamId] : "";
	}

	/// <summary>Whether the player holds a rank above the least immunity online: staff, for the name check.</summary>
	public bool IsStaff( Scene scene, string steamId )
	{
		Refresh( scene );
		return steamId is not null && _immunity.ContainsKey( steamId ) && _immunity[steamId] > 0;
	}

	/// <summary>The names of the staff online, but for <paramref name="except"/> (a Steam ID).</summary>
	public List<string> StaffNames( Scene scene, string except )
	{
		var names = new List<string>();
		foreach ( var connection in Connection.All )
		{
			var id = connection.SteamId.ToString();
			if ( id != except && IsStaff( scene, id ) ) names.Add( connection.DisplayName );
		}

		return names;
	}

	void Refresh( Scene scene )
	{
		var host = SuperuserHost.Find( scene );
		var text = host is null ? "" : host.Ranks ?? "";
		if ( text == _ranksText ) return;
		_ranksText = text;
		_ranks.Clear();
		_immunity.Clear();
		if ( text == "" ) return;
		try
		{
			var players = (JsonNode.Parse( text ) as JsonObject)["players"] as JsonArray;
			for ( int i = 0; players is not null && i < players.Count && i < MostPlayers; i++ )
			{
				var player = players[i] as JsonObject;
				if ( player is null ) continue;
				var id = player["steamId"].GetValue<string>();
				_ranks[id] = player["rank"].GetValue<string>();
				_immunity[id] = player["immunity"].GetValue<long>();
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "CAnticheat: the rank list couldn't be read: " + e.Message );
		}
	}

	/// <summary>
	/// Records every player's position, aim and footing into their history, once a host frame, and hooks new players'
	/// weapons (about once a second). With <paramref name="floors"/>, a moving prop just under a player's feet is
	/// watched, so a physgun grab of it reaches <see cref="StandsOver"/> (held props aren't floors).
	/// </summary>
	public void Sample( Scene scene, CAnticheatEvidence evidence, CAnticheatModule module, bool floors )
	{
		var now = RealTime.Now;
		var hook = now - _hookedAt >= HookSeconds;
		if ( hook ) _hookedAt = now;
		var seen = 0;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
		{
			if ( ++seen > MostPlayers ) return;
			var owner = controller.GameObject.Network.Owner;
			if ( owner is null ) continue;
			var history = evidence.History( owner.Id, now );
			if ( history is null ) continue;
			if ( hook ) CAnticheatFireHook.Attach( controller.GameObject, module );
			var at = controller.WorldPosition;
			var aim = controller.EyeAngles;
			if ( now - history.TickedAt < TickGap ) continue;
			var under = Under( scene, controller, at );
			// Standing: something within a few units of the feet (the world, a prop or another player)
			var grounded = under.Hit && under.EndPosition.z >= at.z - GroundReach;
			// Angles the controller can't produce (the angles check flags them) keep the last real ones: the aim maths
			// never see a NaN or a look past straight down
			var real = CAnticheatAnglesCheck.Impossible( aim.pitch, aim.yaw, controller.PitchClamp, 0.5 ) == "";
			var pitch = real ? aim.pitch : history.Ticks > 0 ? history.TickPitch( 0 ) : 0f;
			var yaw = real ? aim.yaw : history.Ticks > 0 ? history.TickYaw( 0 ) : 0f;
			history.Tick( now, at.x, at.y, at.z, pitch, yaw, grounded );
			if ( floors && under.Hit && under.Component is Rigidbody && under.GameObject is not null ) Floor( owner, under.GameObject.Root );
		}
	}

	// Hooks a prop someone stands over (once per change of what is under them: hooking finds the host each time)
	void Floor( Connection owner, GameObject root )
	{
		var id = owner.Id.ToString();
		var rootId = root.Id.ToString();
		if ( _floors.ContainsKey( id ) && _floors[id] == rootId ) return;
		if ( _floors.Count >= MostPlayers ) _floors.Clear();
		_floors[id] = rootId;
		Superuser.Watch( root );
	}

	/// <summary>Whether <paramref name="player"/> stands on or just over <paramref name="root"/> (a physgun grab of it is refused: held props aren't floors).</summary>
	public bool StandsOver( Scene scene, Connection player, GameObject root )
	{
		var seen = 0;
		foreach ( var controller in scene.GetAllComponents<PlayerController>() )
		{
			if ( ++seen > MostPlayers ) return false;
			if ( controller.GameObject.Network.Owner != player ) continue;
			var under = Under( scene, controller, controller.WorldPosition );
			return under.Hit && under.GameObject is not null && under.GameObject.Root == root;
		}

		return false;
	}

	// The first thing under the feet within FloorDepth (never the player's own body, triggers or ragdolls)
	static SceneTraceResult Under( Scene scene, PlayerController controller, Vector3 at )
	{
		var feet = new BBox( new Vector3( -FootRadius, -FootRadius, 0f ), new Vector3( FootRadius, FootRadius, 2f ) );
		return scene.Trace.Box( feet, at + Vector3.Up * 4f, at + Vector3.Down * FloorDepth )
			.IgnoreGameObjectHierarchy( controller.GameObject.Root )
			.WithoutTags( "trigger", "ragdoll" )
			.Run();
	}

	/// <summary>A hit claimed for the attacking player (from the damage the host is about to apply).</summary>
	public void Hit( CAnticheatEvidence evidence, Connection attacker, string weapon, string victim, Vector3 origin, Vector3 position, float damage, bool head )
	{
		var history = evidence.History( attacker.Id, RealTime.Now );
		if ( history is null ) return;
		var direction = (position - origin).Normal;
		history.Fire( RealTime.Now, true, weapon, origin.x, origin.y, origin.z, direction.x, direction.y, direction.z, victim, position.x, position.y, position.z, damage, head );
	}

	/// <summary>An attack the host heard from a player's weapon, along the weapon's aim as the host sees it.</summary>
	public void Attack( CAnticheatEvidence evidence, Connection attacker, string weapon, Ray aim )
	{
		var history = evidence.History( attacker.Id, RealTime.Now );
		if ( history is null ) return;
		var o = aim.Position;
		var d = aim.Forward;
		history.Fire( RealTime.Now, false, weapon, o.x, o.y, o.z, d.x, d.y, d.z, "", 0f, 0f, 0f, 0f, false );
	}
}

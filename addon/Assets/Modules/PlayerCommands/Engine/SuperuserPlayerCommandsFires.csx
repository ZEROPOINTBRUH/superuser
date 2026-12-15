/// <summary>
/// Burning players on the host: the engine's ignite effect (/prefabs/engine/ignite.prefab, the flames props get) on a
/// player's body for a while, then put out. The prefab's own <c>FireDamage</c> is taken off: on a player it measured
/// about 75 damage in half a second, a kill rather than a burn. Burning does the <see cref="DamageSetting"/> damage a
/// second, tagged fire and burn like the engine's, in steps of about <see cref="DamageSeconds"/>; each step is the
/// time burnt since the last one, so a burn of N seconds does N times that damage, however the frames fall.
/// </summary>
public sealed class SuperuserPlayerCommandsFires
{
	public const string Prefab = "/prefabs/engine/ignite.prefab";
	public const string FlameTag = "superuser_burn_flames";
	public const int MaximumBurning = 64;
	public const string DamageSetting = "playercommands.burndamage";
	public const float DefaultDamage = 5f;
	public const float DamageSeconds = 0.5f;
	List<string> _ids = new List<string>();
	List<GameObject> _flames = new List<GameObject>();
	List<Player> _bodies = new List<Player>();
	List<float> _until = new List<float>();
	List<float> _hurtAt = new List<float>();

	public bool IsBurning( string steamId ) => Index( steamId ) >= 0;

	/// <summary>
	/// The burn damage setting; its default while the setting isn't declared yet (scripts reloaded with this setting new
	/// declare it only when the module next starts).
	/// </summary>
	public static float DamagePerSecond()
	{
		try
		{
			return (float)Superuser.SettingNumber( DamageSetting );
		}
		catch ( Exception )
		{
			return DefaultDamage;
		}
	}

	/// <summary>Sets the player alight until <c>seconds</c> from now (longer if already burning). Null when lit, else why not.</summary>
	public string Ignite( Player player, string steamId, float seconds )
	{
		var until = RealTime.Now + seconds;
		var index = Index( steamId );
		if ( index >= 0 )
		{
			_until[index] = MathF.Max( _until[index], until );
			return null;
		}

		if ( _ids.Count >= MaximumBurning ) return $"At most {MaximumBurning} players can burn at once.";
		var config = new CloneConfig();
		config.Parent = player.GameObject;
		config.Transform = new Transform( Vector3.Zero );
		config.StartEnabled = false;
		var flames = GameObject.Clone( Prefab, config );
		if ( flames is null || !flames.IsValid() ) return "The fire effect couldn't be loaded.";
		flames.Flags = flames.Flags | GameObjectFlags.NotSaved;
		flames.Tags.Add( FlameTag );
		foreach ( var damage in flames.Components.GetAll<FireDamage>( FindMode.EverythingInSelfAndDescendants ).ToList() ) damage.Destroy();
		foreach ( var emitter in flames.Components.GetAll<ParticleModelEmitter>( FindMode.EverythingInSelfAndDescendants ) )
			emitter.Target = player.Body;
		flames.Enabled = true;
		if ( Networking.IsActive ) flames.NetworkSpawn();
		_ids.Add( steamId );
		_flames.Add( flames );
		_bodies.Add( player );
		_until.Add( until );
		_hurtAt.Add( RealTime.Now );
		return null;
	}

	/// <summary>Puts the player out; false when they weren't burning.</summary>
	public bool Extinguish( string steamId )
	{
		var index = Index( steamId );
		if ( index < 0 ) return false;
		RemoveAt( index );
		return true;
	}

	/// <summary>Burns, and puts out fires whose time is up or whose body is gone.</summary>
	public void Update()
	{
		if ( _ids.Count == 0 ) return;
		var now = RealTime.Now;
		var perSecond = DamagePerSecond();
		for ( var i = _ids.Count - 1; i >= 0; i-- )
		{
			if ( !_flames[i].IsValid() || !_bodies[i].IsValid() )
			{
				RemoveAt( i );
				continue;
			}

			var ending = now >= _until[i];
			var upTo = ending ? _until[i] : now;
			var burnt = upTo - _hurtAt[i];
			if ( ending || burnt >= DamageSeconds )
			{
				_hurtAt[i] = upTo;
				if ( burnt > 0f && perSecond > 0f ) Burn( _bodies[i], perSecond * burnt );
			}

			if ( ending && i < _ids.Count ) RemoveAt( i );
		}
	}

	static void Burn( Player body, float damage )
	{
		var burn = new DamageInfo( damage, null, null );
		burn.Tags.Add( "fire" );
		burn.Tags.Add( "burn" );
		body.OnDamage( burn );
	}

	public void Clear()
	{
		for ( var i = _ids.Count - 1; i >= 0; i-- ) RemoveAt( i );
	}

	/// <summary>Removes any leftover flame effects in the scene when the module starts.</summary>
	public void Clean( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var flame in scene.FindAllWithTag( FlameTag ).ToList() )
			if ( flame.IsValid() && !flame.IsDestroyed ) flame.Destroy();
	}
	void RemoveAt( int index )
	{
		if ( _flames[index].IsValid() ) _flames[index].Destroy();
		_ids.RemoveAt( index );
		_flames.RemoveAt( index );
		_bodies.RemoveAt( index );
		_until.RemoveAt( index );
		_hurtAt.RemoveAt( index );
	}

	int Index( string steamId )
	{
		for ( var i = 0; i < _ids.Count; i++ )
			if ( _ids[i] == steamId ) return i;
		return -1;
	}
}

/// <summary>
/// The fire of an unowned explosive prop a player set alight, on the host, in place of the engine's
/// <see cref="FireDamage"/> (turned off beside it): the same burn, but each hit names that player. The engine's fire hits
/// with no attacker, which clears the prop's <see cref="Prop.LastAttacker"/>, and the prop's explosion takes its attacker
/// from there, so without this a player's dynamite set off map barrels whose blasts counted as the world's. With it, the
/// blast (and every blast it sets off in turn) is the player's: damage protection, the "from players" scale and
/// Sandbox's PvP switch apply. Nothing changes owner. Never networked or saved.
/// </summary>
public sealed class SuperuserGameplayBurn : Component
{
	const float Interval = 0.2f;

	public float DamagePerSecond { get; set; }
	public GameObject Attacker { get; set; }

	float _hitAt;

	/// <summary>The host: hands a prop's fire over to this, naming the player.</summary>
	public static void Take( FireDamage fire, GameObject attacker )
	{
		var burn = fire.GameObject.Components.Create<SuperuserGameplayBurn>();
		burn.Flags = burn.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		burn.DamagePerSecond = fire.DamagePerSecond;
		burn.Attacker = attacker;
		burn._hitAt = Time.Now - 0.1f;
		fire.Enabled = false;
	}

	/// <summary>
	/// The host, when Gameplay stops or before a save: every fire goes back to the engine's. With lists, each fire and
	/// the player it named are added to them, to take back afterwards.
	/// </summary>
	public static void ReturnAll( Scene scene, List<FireDamage> fires, List<GameObject> attackers )
	{
		if ( scene is null ) return;
		foreach ( var burn in scene.GetAllComponents<SuperuserGameplayBurn>().ToList() )
		{
			var fire = burn.GameObject.Components.Get<FireDamage>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf );
			if ( fire is not null )
			{
				fire.Enabled = true;
				if ( fires is not null && burn.Attacker.IsValid() )
				{
					fires.Add( fire );
					attackers.Add( burn.Attacker );
				}
			}

			burn.Destroy();
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || Time.Now - _hitAt <= Interval ) return;
		_hitAt = Time.Now;
		var damage = new DamageInfo();
		damage.Position = WorldPosition;
		damage.Origin = WorldPosition;
		damage.Damage = DamagePerSecond * Interval;
		damage.Attacker = Attacker.IsValid() ? Attacker : null;
		damage.Tags.Add( "fire" );
		damage.Tags.Add( "burn" );
		foreach ( var target in GameObject.Root.Components.GetAll<Component.IDamageable>( FindMode.EnabledInSelfAndDescendants ).ToList() )
			target.OnDamage( damage );
	}
}

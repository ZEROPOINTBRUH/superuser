/// <summary>
/// Gameplay (Sandbox): movement speeds, health and armour, damage scaling, starting weapons and weapon lists, toolgun
/// modes, what may be spawned and game speed, each overridable per rank through Superuser's settings; and protection
/// of higher ranks from lower ranks' physguns, hands, toolguns and (optionally) damage.
/// </summary>
public sealed class SuperuserGameplayModule : SuperuserModule
{
	public override string Id() => "gameplay";
	public override string Title() => "Gameplay";
	public override string Description() => "Speeds, health, damage, weapons, tools, spawning and game speed per rank; protects higher ranks.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		SuperuserGameplaySettings.Declare();
		SuperuserGameplayCommands.Register();
		SuperuserGameplayNet.Create( Game.ActiveScene );
	}

	public override void Stop()
	{
		SuperuserGameplayNet.Remove( Game.ActiveScene );
	}

	public override void OnCommand( string command, Connection caller ) => SuperuserGameplayCommands.Run( command, caller );

	public override void OnLeave( Connection player )
	{
		var net = SuperuserGameplayNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		var hooks = net.Components.Get<SuperuserGameplayHooks>();
		if ( hooks is not null ) hooks.Limits.Left( player );
	}

	public override void OnSettingChanged( string key )
	{
		var net = SuperuserGameplayNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Changed();
		if ( key == SuperuserGameplaySettings.MaxHealth || key == SuperuserGameplaySettings.MaxArmour ) SuperuserGameplayHooks.Cap( Game.ActiveScene );
		if ( key == SuperuserGameplaySettings.WeaponsAllowed || key == SuperuserGameplaySettings.WeaponsDenied ) SuperuserGameplayHooks.StripWeapons( Game.ActiveScene );
	}

	public override void OnPhysgunGrab( Connection grabber, GameObject target )
	{
		if ( Refuses( grabber, target, SuperuserGameplaySettings.ProtectPhysgun ) ) Superuser.Cancel();
	}

	public override void OnCarry( Connection player, GameObject target )
	{
		if ( Refuses( player, target, SuperuserGameplaySettings.ProtectCarry ) ) Superuser.Cancel();
	}

	static bool Refuses( Connection actor, GameObject target, string key )
	{
		var net = SuperuserGameplayNet.Find( Game.ActiveScene );
		return net is not null && net.Refuses( actor, target, key );
	}
}

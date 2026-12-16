/// <summary>Opt-in server HUD replacements. No network object or client work with both displays off.</summary>
public sealed class SuperuserBetterHudModule : SuperuserModule
{
	SuperuserBetterHudNet _net;

	public override string Id() => "better-hud";
	public override bool EnabledByDefault() => false;
	public override string Title() => "Better HUD";
	public override string Description() => "Floating health, armor and ammo counters with segmented bars and independent idle dimming.";
	public override string Author() => "chomnr";

	public override void Start()
	{
		Superuser.Setting( "better-hud.vitals", "bool", "false", 0, 0, "", "Health and armor", "", "Floating HP and AP",
			"Show health and armor changes, pulse below 25% health and hide depleted armor. Respects the player's HUD settings.", false );
		Superuser.Setting( "better-hud.ammo", "bool", "false", 0, 0, "", "Ammo", "", "Floating ammo display",
			"Replace Sandbox's ammo counter. Players who hide ammo or the HUD still see neither.", false );
		Superuser.Setting( "better-hud.dim", "bool", "true", 0, 0, "", "Idle dimming", "", "Gradual dimming",
			"Fade each idle counter independently. Low health always stays visible.", false );
		Superuser.Setting( "better-hud.delay", "number", "4", 0, 30, "", "Idle dimming", "", "Idle delay (seconds)",
			"Time at full brightness before fading starts.", false );
		Superuser.Setting( "better-hud.duration", "number", "2", 0.25, 10, "", "Idle dimming", "", "Fade duration (seconds)",
			"How long the transition to idle opacity takes.", false );
		Superuser.Setting( "better-hud.opacity", "integer", "45", 10, 100, "", "Idle dimming", "", "Idle opacity (%)",
			"How visible the counter stays while idle.", false );
		Superuser.Setting( "better-hud.bloom", "bool", "true", 0, 0, "", "Effects", "", "Soft bloom",
			"Add a soft white glow to the numbers and illuminated segments.", false );
		Superuser.Setting( "better-hud.spawn", "bool", "true", 0, 0, "", "Effects", "", "Spawn animation",
			"Slide the counters into place and light the bars in sequence when you spawn.", false );
		Superuser.Setting( "better-hud.chromatic", "bool", "true", 0, 0, "", "Effects", "", "Heavy damage color split",
			"Briefly separate the red and cyan edges when a hit costs at least 20% of max health across HP and armor.", false );
		Apply();
	}

	public override void OnSettingChanged( string key ) => Apply();

	void Apply()
	{
		var ammo = Superuser.SettingBool( "better-hud.ammo" );
		var vitals = Superuser.SettingBool( "better-hud.vitals" );
		if ( !ammo && !vitals )
		{
			Stop();
			return;
		}
		var create = !_net.IsValid();
		if ( create )
		{
			var holder = Game.ActiveScene.CreateObject( true );
			holder.Name = "Superuser Better HUD";
			holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
			Superuser.Own( holder );
			_net = holder.Components.Create<SuperuserBetterHudNet>();
		}
		_net.ShowAmmo = ammo;
		_net.ShowVitals = vitals;
		_net.Bloom = Superuser.SettingBool( "better-hud.bloom" );
		_net.SpawnAnimation = Superuser.SettingBool( "better-hud.spawn" );
		_net.Chromatic = Superuser.SettingBool( "better-hud.chromatic" );
		_net.Delay = (float)Superuser.SettingNumber( "better-hud.delay" );
		_net.Duration = (float)Superuser.SettingNumber( "better-hud.duration" );
		_net.IdleOpacity = Superuser.SettingBool( "better-hud.dim" ) ? (float)Superuser.SettingNumber( "better-hud.opacity" ) / 100f : 1f;
		if ( create && Networking.IsActive ) _net.GameObject.NetworkSpawn( true, null );
	}

	public override void Stop()
	{
		if ( _net.IsValid() ) _net.GameObject.Destroy();
		_net = null;
	}
}

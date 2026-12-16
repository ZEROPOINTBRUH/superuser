public static class SuperuserGameplayWireTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		if ( !SuperuserGameplayWireRules.Explosive( "HandGrenadeWeapon", "shootinput" ) ||
			!SuperuserGameplayWireRules.Explosive( "Mp5Weapon", "SecondaryInput" ) ||
			SuperuserGameplayWireRules.Explosive( "Mp5Weapon", "ShootInput" ) ||
			SuperuserGameplayWireRules.Explosive( "RpgWeapon", "SecondaryInput" ) ||
			SuperuserGameplayWireRules.Explosive( "ThrusterEntity", "Activate" ) )
			failures.Add( "Wiring: only explosive inputs should be disconnected, case insensitively." );

		if ( !SuperuserGameplayWireRules.Explosive( "HandGrenadeWeapon", SuperuserGameplayWireRules.NativeInput( "Shoot" ) ) ||
			!SuperuserGameplayWireRules.LightInput( "PointLightEntity", SuperuserGameplayWireRules.NativeInput( "Trigger" ) ) ||
			!SuperuserGameplayWireRules.LightInput( "SpotLightEntity", SuperuserGameplayWireRules.NativeInput( "Turn On" ) ) ||
			!SuperuserGameplayWireRules.LightInput( "WireLight", "RGB" ) ||
			SuperuserGameplayWireRules.LightInput( "TVEntity", "On" ) )
			failures.Add( "Wiring: native and bridged inputs should agree without blocking unrelated switches." );

		var list = "WireIgniter.A, motorentity.toggle, PointLightEntity.TurnOn";
		if ( !SuperuserGameplayWireRules.Listed( list, "MotorEntity", "Toggle" ) ||
			SuperuserGameplayWireRules.Listed( list, "WireIgniter", "Extinguish" ) ||
			SuperuserGameplayWireRules.Listed( list, "PointLightEntity", "Turn" ) ||
			SuperuserGameplayWireRules.Listed( list, "SpotLightEntity", "TurnOn" ) ||
			SuperuserGameplayWireRules.Listed( "", "MotorEntity", "Toggle" ) )
			failures.Add( "Wiring: blocked input names must match the entire component and input pair." );
		return failures;
	}
}

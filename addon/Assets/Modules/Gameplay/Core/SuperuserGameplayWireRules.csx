/// <summary>Signal input ids, not localized titles. Only the grenade launcher on the SG-5 is explosive.</summary>
public static class SuperuserGameplayWireRules
{
	public static bool Explosive( string device, string input )
	{
		if ( device == "DynamiteEntity" ) return Same( input, "Activate" );
		if ( device == "HandGrenadeWeapon" || device == "RpgWeapon" ) return Same( input, "ShootInput" );
		if ( device == "Mp5Weapon" ) return Same( input, "SecondaryInput" );
		if ( device == "WireExplosive" || device == "WireSimpleExplosive" ) return Same( input, "Detonate" );
		return device == "WireDetonator" && Same( input, "Trigger" );
	}

	public static bool LightInput( string device, string input )
	{
		if ( device == "WireLight" || device == "WireLamp" )
			return Same( input, "On" ) || Same( input, "Radius" ) || Same( input, "Distance" ) || Same( input, "FOV" )
				|| Same( input, "Red" ) || Same( input, "Green" ) || Same( input, "Blue" ) || Same( input, "RGB" );
		if ( device != "PointLightEntity" && device != "SpotLightEntity" ) return false;
		return Same( input, "On" ) || Same( input, "Toggle" ) || Same( input, "TurnOn" ) || Same( input, "TurnOff" );
	}

	// Wirebox's Sandbox adapter exposes a different name for some of the game's inputs.
	public static string NativeInput( string input )
	{
		if ( input == "Shoot" ) return "ShootInput";
		if ( input == "Secondary" ) return "SecondaryInput";
		if ( input == "Trigger" ) return "Toggle";
		if ( input == "Turn On" ) return "TurnOn";
		if ( input == "Turn Off" ) return "TurnOff";
		return input;
	}

	public static bool Listed( string list, string device, string input )
	{
		if ( string.IsNullOrEmpty( list ) ) return false;
		var key = device + "." + input;
		foreach ( var item in list.Split( ',' ) )
			if ( Same( item.Trim(), key ) ) return true;
		return false;
	}

	static bool Same( string a, string b ) => string.Equals( a, b, System.StringComparison.OrdinalIgnoreCase );
}

/// <summary>
/// Sandbox's own server settings (its replicated game ConVars), written out from Sandbox's source because scripts
/// can't read a ConVar's type, range or value through <c>ServerSettings.Setting.Property</c>. Each has its kind,
/// [Range], [Step], an enum's names, its default and the group and section of Sandbox's settings page, and
/// <see cref="Read"/> reads its current value through the typed static that holds it (all but the limits).
/// Mirrors the 36 replicated server game settings in facepunch.sandbox (2026-12-16). New or third-party settings
/// are listed as text without a current value and are never replayed.
/// </summary>
public static class SuperuserSandboxSettingTable
{
	const string Players = "Sandbox: Gameplay · Players";
	const string World = "Sandbox: Gameplay · World";
	const string Props = "Sandbox: Gameplay · Props";
	const string Driving = "Sandbox: Gameplay · Prop Driving";
	const string Limits = "Sandbox: Limits · Per-player ceilings for all ranks";
	const string Other = "Sandbox: Other";
	const int ReadPlaces = 5;

	/// <summary>
	/// The setting by ConVar name, or null when this table doesn't know it. A new object each call: nothing holds script
	/// objects in a collection across a hotload (the engine's upgrader can't recreate them there).
	/// </summary>
	public static SuperuserSandboxSetting Find( string key )
	{
		switch ( key )
		{
			case "sandbox.allow.godmode": return Flag( key, "false", Players );
			case "sandbox.allow.pvp": return Flag( key, "true", Players );
			case "sandbox.allow.noclip": return Flag( key, "true", Players );
			case "sandbox.reequiplast": return Flag( key, "false", Players );
			case "sandbox.spawnprotection": return Number( key, 0, 30, 1, "5", Players );
			case "sandbox.allow.physgunplayers": return Flag( key, "true", Players );
			case "sandbox.falldamage_realistic": return Flag( key, "false", Players );
			case "sandbox.noclip_speed": return Number( key, 0.1, 10, 0.1, "1", Players );
			case "sandbox.gravity": return Number( key, 0, 2000, 10, "850", World );
			case "sandbox.keepcorpses.players": return Flag( key, "false", World );
			case "sandbox.keepcorpses.npcs": return Flag( key, "false", World );
			case "sandbox.carry": return Flag( key, "true", Props );
			case "sandbox.carry.maxmass": return Number( key, 0, 1000, 0, "80", Props );
			case "sandbox.allow.drive": return Flag( key, "true", Props );
			case "sandbox.allow.builder": return Flag( key, "true", Props );
			case "sandbox.drive.physics": return new SuperuserSandboxSetting( key, "choice", 0, 0, 0, "Disabled,PerPlayer,Forced", "PerPlayer", Driving );
			case "sandbox.drive.speed": return Number( key, 50, 2000, 10, "300", Driving );
			case "sandbox.drive.sprint": return Number( key, 1, 10, 0.01, "1.66", Driving );
			case "sandbox.limit.props": return Limit( key, 400, "200" );
			case "sandbox.limit.explosives": return Limit( key, 48, "24" );
			case "sandbox.limit.constraints": return Limit( key, 2000, "1000" );
			case "sandbox.limit.balloons": return Limit( key, 200, "100" );
			case "sandbox.limit.emitters": return Limit( key, 40, "20" );
			case "sandbox.limit.thrusters": return Limit( key, 100, "50" );
			case "sandbox.limit.hoverballs": return Limit( key, 100, "50" );
			case "sandbox.limit.wheels": return Limit( key, 100, "50" );
			case "sandbox.limit.cameras": return Limit( key, 20, "10" );
			case "sandbox.limit.dynamite": return Limit( key, 20, "10" );
			case "sandbox.limit.lights": return Limit( key, 16, "8" );
			case "sandbox.limit.npcs": return Limit( key, 20, "10" );
			case "sandbox.limit.vehicles": return Limit( key, 8, "4" );
			case "sandbox.limit.ragdolls": return Limit( key, 20, "10" );
			case "sandbox.limit.builder": return Limit( key, 8196, "512" );
			case "sandbox.limit.entities": return Limit( key, 200, "100" );
			case "sandbox.developer.entities": return Flag( key, "false", Other );
			case "sandbox.ownership.checks": return Flag( key, "false", Other );
		}

		return null;
	}

	static SuperuserSandboxSetting Flag( string key, string defaultValue, string group ) => new SuperuserSandboxSetting( key, "bool", 0, 0, 0, "", defaultValue, group );

	static SuperuserSandboxSetting Number( string key, double minimum, double maximum, double step, string defaultValue, string group ) =>
		new SuperuserSandboxSetting( key, "number", minimum, maximum, step, "", defaultValue, group );

	// Sandbox's per-player limits: whole numbers from -1 (unlimited)
	static SuperuserSandboxSetting Limit( string key, double maximum, string defaultValue ) =>
		new SuperuserSandboxSetting( key, "integer", -1, maximum, 1, "", defaultValue, Limits );

	/// <summary>
	/// The setting's current value as Superuser writes values, or null when scripts can't read it: Sandbox's limits live
	/// on LimitsSystem, which Sandbox keeps internal, and no script route reaches its statics (TypeDescription's
	/// GetStaticValue/GetValue/GetStaticProperty, ConsoleSystem.GetValue and the members of ServerSettings.CreateRows'
	/// rows are all refused at run time), so a limit's value is the one Superuser last saw Sandbox apply.
	/// </summary>
	public static string Read( string key )
	{
		switch ( key )
		{
			case "sandbox.allow.godmode": return Bool( ServerSettings.AllowGodMode );
			case "sandbox.allow.pvp": return Bool( ServerSettings.AllowPvp );
			case "sandbox.allow.noclip": return Bool( ServerSettings.AllowNoclip );
			case "sandbox.reequiplast": return Bool( ServerSettings.ReEquipLast );
			case "sandbox.spawnprotection": return Float( Player.SpawnProtection );
			case "sandbox.allow.physgunplayers": return Bool( Player.AllowPhysgunPlayers );
			case "sandbox.falldamage_realistic": return Bool( PlayerFallDamage.RealisticFallDamage );
			case "sandbox.noclip_speed": return Float( NoclipMoveMode.SpeedScale );
			case "sandbox.gravity": return Float( GameManager.Gravity );
			case "sandbox.keepcorpses.players": return Bool( ServerSettings.KeepPlayerCorpses );
			case "sandbox.keepcorpses.npcs": return Bool( ServerSettings.KeepNpcCorpses );
			case "sandbox.carry": return Bool( PlayerCarry.AllowCarry );
			case "sandbox.carry.maxmass": return Float( PlayerCarry.MaxMass );
			case "sandbox.allow.drive": return Bool( Player.AllowDrive );
			case "sandbox.allow.builder": return Bool( BuilderPolicy.AllowBuilder );
			case "sandbox.drive.physics": return DrivePhysics();
			case "sandbox.drive.speed": return Float( Player.DriveSpeed );
			case "sandbox.drive.sprint": return Float( Player.DriveSprintMultiplier );
			case "sandbox.developer.entities": return Bool( ServerSettings.DeveloperEntities );
			case "sandbox.ownership.checks": return Bool( Ownable.OwnershipChecks );
		}

		return null;
	}

	static string Bool( bool value ) => value ? "true" : "false";

	// A float ConVar without its float noise (1.66f reads 1.6599999…): Sandbox's steps go down to 0.01
	static string Float( float value ) =>
		double.IsFinite( (double)value ) ? SuperuserArgumentParser.Format( Math.Round( (double)value, ReadPlaces ) ) : "";

	static string DrivePhysics()
	{
		var mode = Player.DrivePhysics;
		if ( mode == DrivePhysicsMode.Disabled ) return "Disabled";
		if ( mode == DrivePhysicsMode.Forced ) return "Forced";
		return mode == DrivePhysicsMode.PerPlayer ? "PerPlayer" : "";
	}
}

/// <summary>
/// The Gameplay module's settings, declared with Superuser (shown in the Settings section, changed with set/reset, rank
/// overrides and presets kept by Superuser). Speeds, health, damage, weapons, tools, spawning and protection can be
/// overridden per rank; game speed and the equal-rank rule are server-wide. For speeds and health, 0 keeps the game's own value.
/// </summary>
public static class SuperuserGameplaySettings
{
	public const string WalkSpeed = "gameplay.walk_speed";
	public const string RunSpeed = "gameplay.run_speed";
	public const string CrouchSpeed = "gameplay.crouch_speed";
	public const string JumpSpeed = "gameplay.jump_speed";
	public const string Acceleration = "gameplay.acceleration_time";
	public const string Deceleration = "gameplay.deceleration_time";
	public const string AllowNoclip = "gameplay.allow_noclip";
	public const string AllowCarry = "gameplay.allow_carry";

	public const string MaxHealth = "gameplay.max_health";
	public const string SpawnHealth = "gameplay.spawn_health";
	public const string MaxArmour = "gameplay.max_armour";
	public const string SpawnArmour = "gameplay.spawn_armour";

	public const string DamageScale = "gameplay.damage_scale";
	public const string PvpScale = "gameplay.pvp_damage_scale";
	public const string HeadshotScale = "gameplay.headshot_damage_scale";
	public const string FallScale = "gameplay.fall_damage_scale";
	public const string NpcScale = "gameplay.npc_damage_scale";

	public const string Loadout = "gameplay.loadout";
	public const string WeaponsAllowed = "gameplay.weapons_allowed";
	public const string WeaponsDenied = "gameplay.weapons_denied";
	public const string ToolsAllowed = "gameplay.tools_allowed";
	public const string ToolsDenied = "gameplay.tools_denied";

	public const string SpawnProps = "gameplay.spawn_props";
	public const string SpawnEntities = "gameplay.spawn_entities";
	public const string SpawnNpcs = "gameplay.spawn_npcs";
	public const string SpawnVehicles = "gameplay.spawn_vehicles";
	public const string SpawnDupes = "gameplay.spawn_dupes";
	public const string SpawnCloud = "gameplay.spawn_cloud";

	public const string GameSpeed = "gameplay.game_speed";

	public const string ProtectPhysgun = "gameplay.protect_physgun";
	public const string ProtectCarry = "gameplay.protect_carry";
	public const string ProtectTool = "gameplay.protect_tool";
	public const string ProtectDamage = "gameplay.protect_damage";
	public const string EqualRankMayAct = "gameplay.equal_rank_may_act";

	const string Section = "settings";

	/// <summary>Declares every setting; in the module's Start.</summary>
	public static void Declare()
	{
		DeclareMovement();
		DeclareHealth();
		DeclareDamage();
		DeclareItems();
		DeclareSpawning();
		SuperuserGameplayLimits.Declare();
		SuperuserGameplayWire.Declare();
		DeclareProtection();
		Superuser.Setting( GameSpeed, "number", "1", 0.1, 4, "", "World", Section, "Game speed",
			"How fast time runs for everyone: 1 is normal, 0.5 half speed, 2 double.", false );
		DeclarePresets();
	}

	// Standard: the game as it ships. Build: nobody gets hurt, everything may be spawned.
	static void DeclarePresets()
	{
		Superuser.SettingPreset( "standard", DamageScale, "1" );
		Superuser.SettingPreset( "standard", FallScale, "1" );
		Superuser.SettingPreset( "standard", GameSpeed, "1" );
		Superuser.SettingPreset( "standard", AllowNoclip, "true" );
		Superuser.SettingPreset( "standard", AllowCarry, "true" );
		Superuser.SettingPreset( "build", DamageScale, "0" );
		Superuser.SettingPreset( "build", FallScale, "0" );
		Superuser.SettingPreset( "build", GameSpeed, "1" );
		Superuser.SettingPreset( "build", AllowNoclip, "true" );
		Superuser.SettingPreset( "build", AllowCarry, "true" );
		foreach ( var key in new[] { SpawnProps, SpawnEntities, SpawnNpcs, SpawnVehicles, SpawnDupes, SpawnCloud } )
		{
			Superuser.SettingPreset( "standard", key, key == SpawnCloud ? "false" : "true" );
			Superuser.SettingPreset( "build", key, "true" );
		}
	}

	static void DeclareMovement()
	{
		const string group = "Movement";
		Superuser.Setting( WalkSpeed, "integer", "0", 0, 2000, "", group, Section, "Walk speed", "Units per second at the normal pace. 0 keeps the game's own (275 in Sandbox).", false );
		Superuser.Setting( RunSpeed, "integer", "0", 0, 4000, "", group, Section, "Run speed", "Units per second while holding the run key. 0 keeps the game's own (475 in Sandbox).", false );
		Superuser.Setting( CrouchSpeed, "integer", "0", 0, 2000, "", group, Section, "Crouch speed", "Units per second while crouched. 0 keeps the game's own (110 in Sandbox).", false );
		Superuser.Setting( JumpSpeed, "integer", "0", 0, 3000, "", group, Section, "Jump strength", "Upward speed of a jump. 0 keeps the game's own (300 in Sandbox).", false );
		Superuser.Setting( Acceleration, "number", "0", 0, 5, "", group, Section, "Acceleration time", "Seconds to reach full speed. 0 keeps the game's own.", true );
		Superuser.Setting( Deceleration, "number", "0", 0, 5, "", group, Section, "Deceleration time", "Seconds to come to a stop. 0 keeps the game's own.", true );
		Superuser.Setting( AllowNoclip, "bool", "true", 0, 0, "", group, Section, "Noclip", "Players can toggle noclip (while the server's Allow Noclip is on).", false );
		Superuser.Setting( AllowCarry, "bool", "true", 0, 0, "", group, Section, "Carry props", "Players can pick up and carry props with their hands (while the server's Carry Props is on).", false );
	}
	static void DeclareHealth()
	{
		const string group = "Health";
		Superuser.Setting( MaxHealth, "integer", "0", 0, 100000, "", group, Section, "Max health", "The most health a player can have. 0 keeps the game's own.", false );
		Superuser.Setting( SpawnHealth, "integer", "0", 0, 100000, "", group, Section, "Spawn health", "Health on spawning, up to the max. 0 spawns at full health.", false );
		Superuser.Setting( MaxArmour, "integer", "0", 0, 100000, "", group, Section, "Max armour", "The most armour a player can have. 0 keeps the game's own.", true );
		Superuser.Setting( SpawnArmour, "integer", "0", 0, 100000, "", group, Section, "Spawn armour", "Armour on spawning, up to the max. 0 keeps the game's own.", false );
	}

	static void DeclareDamage()
	{
		const string group = "Damage";
		Superuser.Setting( DamageScale, "number", "1", 0, 10, "", group, Section, "Damage taken", "Multiplies all damage these players take: 0 none, 1 normal, 2 double.", false );
		Superuser.Setting( PvpScale, "number", "1", 0, 10, "", group, Section, "Damage from players", "Multiplies damage from other players.", false );
		Superuser.Setting( HeadshotScale, "number", "1", 0, 10, "", group, Section, "Headshot damage", "Multiplies headshot damage, on top of the game's own headshot bonus.", true );
		Superuser.Setting( FallScale, "number", "1", 0, 10, "", group, Section, "Fall damage", "Multiplies fall damage: 0 turns it off.", false );
		Superuser.Setting( NpcScale, "number", "1", 0, 10, "", group, Section, "Damage from NPCs", "Multiplies damage from NPCs.", true );
	}

	static void DeclareItems()
	{
		Superuser.Setting( Loadout, "list", "", 0, 0, "", "Weapons", Section, "Starting weapons",
			"Weapons given on spawn instead of the game's own, by name (physgun, toolgun, m4a1); 'none' gives nothing. Empty keeps the game's own.", false );
		Superuser.Setting( WeaponsAllowed, "list", "", 0, 0, "", "Weapons", Section, "Only these weapons",
			"When set, players can only hold these weapons; others are taken away. Empty allows every weapon.", true );
		Superuser.Setting( WeaponsDenied, "list", "", 0, 0, "", "Weapons", Section, "Blocked weapons",
			"Weapons players can't hold: taken away, and refused on pickup, spawn and start.", false );
		Superuser.Setting( ToolsAllowed, "list", "", 0, 0, "", "Tools", Section, "Only these tools",
			"When set, players can only use these toolgun modes (remover, weld, balloon). Empty allows every tool.", true );
		Superuser.Setting( ToolsDenied, "list", "", 0, 0, "", "Tools", Section, "Blocked tools", "Toolgun modes this rank can't use, e.g. inflator, rope, button. Denies win over the allow list.", false );
	}

	static void DeclareSpawning()
	{
		const string group = "Spawning";
		Superuser.Setting( SpawnProps, "bool", "true", 0, 0, "", group, Section, "Props", "Players can spawn props.", false );
		Superuser.Setting( SpawnEntities, "bool", "true", 0, 0, "", group, Section, "Entities", "Players can spawn entities (lights, dynamite, buttons, ...).", false );
		Superuser.Setting( SpawnNpcs, "bool", "true", 0, 0, "", group, Section, "NPCs", "Players can spawn NPCs.", false );
		Superuser.Setting( SpawnVehicles, "bool", "true", 0, 0, "", group, Section, "Vehicles", "Players can spawn vehicles.", false );
		Superuser.Setting( SpawnDupes, "bool", "true", 0, 0, "", group, Section, "Dupes", "Players can paste saved contraptions. A dupe is also checked for the props, entities, NPCs and vehicles it holds.", true );
		Superuser.Setting( SpawnCloud, "bool", "false", 0, 0, "", group, Section, "Workshop content", "Allow spawning cloud packages and dupes that reference them. Installed server addons and dupes using only local assets are separate.", false );
	}

	static void DeclareProtection()
	{
		const string group = "Protection";
		Superuser.Setting( ProtectPhysgun, "bool", "true", 0, 0, "", group, Section, "Physgun", "Lower ranks can't physgun these players.", false );
		Superuser.Setting( ProtectCarry, "bool", "true", 0, 0, "", group, Section, "Pick up", "Lower ranks can't pick these players up.", true );
		Superuser.Setting( ProtectTool, "bool", "true", 0, 0, "", group, Section, "Toolgun", "Lower ranks can't use the toolgun on these players.", false );
		Superuser.Setting( ProtectDamage, "bool", "false", 0, 0, "", group, Section, "Damage", "Lower ranks can't hurt these players, also with their dynamite or explosive props (even when someone else shoots one off), or with what their blasts set off or fling (map barrels, dynamite, unowned props).", false );
		Superuser.Setting( EqualRankMayAct, "bool", "false", 0, 0, "", group, Section, "Equal ranks", "Staff of the same rank may do these to each other.", true );
	}

	/// <summary>A whole-number setting for a player, clamped to 0..<c>maximum</c>.</summary>
	public static int Whole( string key, Connection player, int maximum )
	{
		var value = Superuser.SettingNumberFor( key, player );
		return double.IsNaN( value ) ? 0 : (int)Math.Clamp( Math.Round( value ), 0.0, (double)maximum );
	}

	public static float Number( string key, Connection player )
	{
		var value = Superuser.SettingNumberFor( key, player );
		return double.IsNaN( value ) ? 0f : (float)value;
	}
}

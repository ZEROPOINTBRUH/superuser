/// <summary>
/// Shorthand Sandbox rule commands registered by the Gameplay module: toggling noclip, building blocks, prop carrying,
/// prop driving, spawning (all or by kind, server-wide or per rank), PvP, god mode and physgunning players, plus
/// gravity, noclip speed and spawn protection. Every change delegates through Superuser's <c>set</c> command so
/// permissions, rank immunity, journaling, Sandbox replication, Undo and the Settings menu all stay in sync.
/// </summary>
public static class SuperuserGameplayCommands
{
	static readonly List<string> ToggleChoices = new List<string> { "on", "off", "true", "false" };
	static readonly List<string> SpawnKeys = new List<string>
	{
		SuperuserGameplaySettings.SpawnProps,
		SuperuserGameplaySettings.SpawnEntities,
		SuperuserGameplaySettings.SpawnNpcs,
		SuperuserGameplaySettings.SpawnVehicles,
		SuperuserGameplaySettings.SpawnDupes,
		SuperuserGameplaySettings.SpawnCloud
	};

	/// <summary>Registers every Sandbox shortcut command; called from <see cref="SuperuserGameplayModule.Start"/>.</summary>
	public static void Register()
	{
		Toggle( "allownoclip", "noclip", "Allow or deny noclip server-wide, or for one rank.", true );
		Toggle( "allowbuild", "build", "Allow or deny building blocks server-wide or for one rank.", true );
		Toggle( "allowcarry", "carry", "Allow or deny carrying props by hand server-wide, or for one rank.", true );
		Toggle( "allowdrive", "drive", "Allow or deny driving props server-wide.", false );
		Toggle( "allowpvp", "pvp", "Allow or deny player-vs-player damage server-wide.", false );
		Toggle( "allowgodmode", "godmode", "Allow or deny Sandbox's god mode command server-wide.", false );
		Toggle( "allowphysgunplayers", "physgunplayers", "Allow or deny lifting players server-wide or for one rank. Leave Sandbox enabled for rank exceptions.", true );
		SuperuserGameplayZones.Register();
		Toggle( "chatalerts", "quietchat", "Turn Superuser staff chat notifications (CAnticheat, join alerts, save notices) on or off.", false );
		Toggle( "acalerts", "canticheatalerts", "Turn CAnticheat staff chat alerts on or off.", false );
		Superuser.Command( new SuperuserCommandDescriptor( "allowspawn", SuperuserPermissions.SettingsEdit,
			"Allow or deny spawning (all, props, entities, npcs, vehicles, dupes or cloud), server-wide or for one rank.",
			SuperuserExecutionPolicy.ChangesState )
			.Alias( "spawn" )
			.Argument( SuperuserArgumentDescriptor.Choice( "value", "on or off; leave out to toggle.", ToggleChoices ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Text( "what", "all, props, entities, npcs, vehicles, dupes, cloud, or a rank name." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Text( "rank", "Optional rank to override." ).Optional() ) );
		Number( "gravity", "Show or set Sandbox gravity (0 to 2000; default 850).", 0, 2000 );
		Number( "noclipspeed", "Show or set Sandbox noclip speed scale (0.1 to 10; default 1).", 0.1, 10 );
		Number( "spawnprotection", "Show or set Sandbox spawn protection seconds (0 to 30; default 5).", 0, 30 );
	}

	static void Toggle( string name, string alias, string description, bool withRank )
	{
		var descriptor = new SuperuserCommandDescriptor( name, SuperuserPermissions.SettingsEdit, description, SuperuserExecutionPolicy.ChangesState )
			.Alias( alias )
			.Argument( SuperuserArgumentDescriptor.Choice( "value", "on or off; leave out to toggle.", ToggleChoices ).Optional() );
		if ( withRank ) descriptor.Argument( SuperuserArgumentDescriptor.Text( "rank", "Optional rank to override." ).Optional() );
		Superuser.Command( descriptor );
	}

	static void Number( string name, string description, double min, double max )
	{
		Superuser.Command( new SuperuserCommandDescriptor( name, SuperuserPermissions.SettingsEdit, description, SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Number( "amount", "New value; leave out to show the current value." ).Between( min, max ).Optional() ) );
	}

	/// <summary>Runs one of the Sandbox commands from <see cref="SuperuserGameplayModule.OnCommand"/>.</summary>
	public static void Run( string command, Connection caller )
	{
		switch ( command )
		{
			case "allownoclip": RunToggle( caller, "sandbox.allow.noclip", SuperuserGameplaySettings.AllowNoclip ); return;
			case "allowbuild": RunToggle( caller, "sandbox.allow.builder", SuperuserGameplayLimits.Build ); return;
			case "propzone": SuperuserGameplayZones.Run( caller ); return;
			case "allowcarry": RunToggle( caller, "sandbox.carry", SuperuserGameplaySettings.AllowCarry ); return;
			case "allowdrive": RunToggle( caller, "sandbox.allow.drive", null ); return;
			case "allowpvp": RunToggle( caller, "sandbox.allow.pvp", null ); return;
			case "allowgodmode": RunToggle( caller, "sandbox.allow.godmode", null ); return;
			case "allowphysgunplayers": RunToggle( caller, "sandbox.allow.physgunplayers", SuperuserGameplayLimits.Lift ); return;
			case "chatalerts": RunModuleToggle( caller, SuperuserCoreSettings.AlertsChat ); return;
			case "acalerts": RunModuleToggle( caller, "canticheat.alerts" ); return;
			case "allowspawn": RunSpawn( caller ); return;
			case "gravity": RunNumber( caller, "sandbox.gravity", "Gravity" ); return;
			case "noclipspeed": RunNumber( caller, "sandbox.noclip_speed", "Noclip speed" ); return;
			case "spawnprotection": RunNumber( caller, "sandbox.spawnprotection", "Spawn protection" ); return;
		}
	}

	static void RunModuleToggle( Connection caller, string key )
	{
		var wanted = Superuser.HasArg( "value" ) ? BoolText( Superuser.ArgText( "value" ) ) : (Superuser.SettingBool( key ) ? "false" : "true");
		ApplyOne( caller, $"set {key} {wanted}" );
	}
	static void RunToggle( Connection caller, string gameKey, string rankKey )
	{
		var rank = rankKey is not null && Superuser.HasArg( "rank" ) ? Superuser.ArgText( "rank" ).Trim().ToLowerInvariant() : "";
		var key = rank != "" ? rankKey : gameKey;
		string wanted;
		if ( Superuser.HasArg( "value" ) )
		{
			wanted = BoolText( Superuser.ArgText( "value" ) );
		}
		else
		{
			var current = rank != "" ? Superuser.SettingBool( rankKey ) : SuperuserSandboxSettingTable.Read( gameKey ) == "true";
			wanted = current ? "false" : "true";
		}

		ApplyOne( caller, SetLine( key, wanted, rank ) );
	}

	static void RunNumber( Connection caller, string gameKey, string label )
	{
		if ( !Superuser.HasArg( "amount" ) )
		{
			var current = SuperuserSandboxSettingTable.Read( gameKey ) ?? "unknown";
			Superuser.Reply( $"{label} is {current}." );
			return;
		}

		var value = SuperuserArgumentParser.Format( Superuser.ArgNumber( "amount" ) );
		ApplyOne( caller, $"set {gameKey} {value}" );
	}

	static void RunSpawn( Connection caller )
	{
		var what = Superuser.HasArg( "what" ) ? Superuser.ArgText( "what" ).Trim().ToLowerInvariant() : "all";
		var rank = Superuser.HasArg( "rank" ) ? Superuser.ArgText( "rank" ).Trim().ToLowerInvariant() : "";
		var single = SpawnKey( what );
		if ( what != "all" && single is null && rank == "" )
		{
			rank = what;
			what = "all";
		}
		else if ( what != "all" && single is null )
		{
			Superuser.Refuse( "invalid", $"Unknown spawn type '{what}'. Choose: all, props, entities, npcs, vehicles, dupes or cloud." );
			return;
		}

		var keys = single is not null ? new List<string> { single } : SpawnKeys;
		var wanted = Superuser.HasArg( "value" ) ? BoolText( Superuser.ArgText( "value" ) ) : (AnySpawnOn( keys ) ? "false" : "true");
		if ( keys.Count == 1 )
		{
			ApplyOne( caller, SetLine( keys[0], wanted, rank ) );
			return;
		}

		ApplyMany( caller, keys, wanted, rank );
	}

	static void ApplyMany( Connection caller, List<string> keys, string wanted, string rank )
	{
		var changed = 0;
		for ( int i = 0; i < keys.Count; i++ )
		{
			var json = JsonNode.Parse( Superuser.RunAnswer( caller, SetLine( keys[i], wanted, rank ) ) ) as JsonObject;
			var outcome = json is null || json["outcome"] is null ? "failed" : json["outcome"].GetValue<string>();
			var text = json is null || json["text"] is null ? "" : json["text"].GetValue<string>();
			if ( outcome == "nochange" ) continue;
			if ( outcome != "success" )
			{
				Superuser.Refuse( outcome, text == "" ? "Couldn't change spawning settings." : text );
				return;
			}

			changed++;
			AddUndo( json );
		}

		var target = rank == "" ? "" : $" for {rank}";
		if ( changed == 0 )
		{
			Superuser.Refuse( "nochange", $"Spawning is already {(wanted == "true" ? "on" : "off")}{target}." );
			return;
		}

		Superuser.Reply( $"Spawning is now {(wanted == "true" ? "on" : "off")}{target} ({changed} setting(s) updated)." );
	}

	static void ApplyOne( Connection caller, string line )
	{
		var json = JsonNode.Parse( Superuser.RunAnswer( caller, line ) ) as JsonObject;
		var outcome = json is null || json["outcome"] is null ? "failed" : json["outcome"].GetValue<string>();
		var text = json is null || json["text"] is null ? "Done." : json["text"].GetValue<string>();
		if ( outcome != "success" )
		{
			Superuser.Refuse( outcome, text );
			return;
		}

		AddUndo( json );
		Superuser.Reply( text );
	}

	static void AddUndo( JsonObject json )
	{
		if ( json is null || json["undo"] is null ) return;
		var undo = json["undo"].GetValue<string>();
		if ( string.IsNullOrEmpty( undo ) ) return;
		foreach ( var line in undo.Split( '\n' ) )
			if ( !string.IsNullOrWhiteSpace( line ) ) Superuser.Undo( line.Trim() );
	}

	static string SetLine( string key, string value, string rank )
		=> rank == "" ? $"set {key} {value}" : $"set {key} {value} {SuperuserSettingActions.RankFlag} {rank}";

	static string BoolText( string raw )
	{
		var lower = (raw ?? "").Trim().ToLowerInvariant();
		return lower == "on" || lower == "true" ? "true" : "false";
	}

	static bool AnySpawnOn( List<string> keys )
	{
		for ( int i = 0; i < keys.Count; i++ )
			if ( Superuser.SettingBool( keys[i] ) ) return true;
		return false;
	}

	static string SpawnKey( string what )
	{
		switch ( what )
		{
			case "props": return SuperuserGameplaySettings.SpawnProps;
			case "entities": return SuperuserGameplaySettings.SpawnEntities;
			case "npcs": return SuperuserGameplaySettings.SpawnNpcs;
			case "vehicles": return SuperuserGameplaySettings.SpawnVehicles;
			case "dupes": return SuperuserGameplaySettings.SpawnDupes;
			case "cloud": return SuperuserGameplaySettings.SpawnCloud;
		}

		return null;
	}
}

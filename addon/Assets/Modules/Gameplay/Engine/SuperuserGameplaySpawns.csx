/// <summary>
/// What a spawn is (a weapon, an NPC, a vehicle, a dupe, a prop or another entity, and whether it comes from the
/// Workshop) and whether the player's rank may spawn it, from the spawner Sandbox is about to use.
/// </summary>
public static class SuperuserGameplaySpawns
{
	// Objects a dupe may spawn for its contents check
	const int MaximumDupeObjects = 4096;

	/// <summary>Why the player may not spawn this, or null when they may.</summary>
	public static string Refusal( Connection player, ISpawner spawner )
	{
		if ( Superuser.SettingBoolFor( SuperuserGameplayLimits.BypassRules, player ) ) return null;
		if ( spawner is BuilderSpawner && !Superuser.SettingBoolFor( SuperuserGameplayLimits.Build, player ) ) return "Building blocks are disabled for your rank.";
		var kind = Kind( spawner );
		if ( kind == "weapon" )
		{
			var name = SuperuserGameplayHooks.WeaponName( spawner.Prefab );
			var allowed = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsAllowed, player );
			var denied = Superuser.SettingFor( SuperuserGameplaySettings.WeaponsDenied, player );
			if ( !SuperuserGameplayNames.Allows( name, allowed, denied ) ) return $"You can't use the {name} here.";
		}
		else if ( !Superuser.SettingBoolFor( Key( kind ), player ) ) return $"You can't spawn {Plural( kind )} here.";

		if ( IsCloud( spawner ) && !Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnCloud, player ) )
			return "You can't spawn Workshop content here.";
		return null;
	}

	/// <summary>weapon, npc, vehicle, dupe, prop or entity.</summary>
	public static string Kind( ISpawner spawner )
	{
		if ( spawner is DuplicatorSpawner ) return "dupe";
		if ( spawner is BuilderSpawner ) return "prop";
		var kind = PrefabKind( spawner.Prefab );
		if ( kind is not null ) return kind;
		return spawner is PropSpawner || spawner is MountSpawner ? "prop" : "entity";
	}

	// weapon, npc or vehicle by what the prefab carries; null for anything else (or no prefab)
	static string PrefabKind( GameObject prefab )
	{
		if ( prefab is null ) return null;
		if ( prefab.Components.Get<BaseCombatWeapon>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "weapon";
		if ( prefab.Components.Get<BaseNpc>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "npc";
		if ( prefab.Components.Get<FourWheelVehicle>( FindMode.Enabled | FindMode.Disabled | FindMode.InSelf | FindMode.InDescendants ) is not null ) return "vehicle";
		return null;
	}

	// Downloaded from the Workshop: a package ident rather than a file of the game or a mounted game, or a dupe that
	// installs Workshop packages for its objects
	static bool IsCloud( ISpawner spawner )
	{
		if ( spawner is MountPrefabSpawner || spawner is MountSpawner ) return false;
		var dupe = spawner as DuplicatorSpawner;
		if ( dupe is not null ) return dupe.Dupe is not null && dupe.Dupe.Packages is not null && dupe.Dupe.Packages.Count > 0;
		return !string.IsNullOrEmpty( spawner.FullIdent );
	}

	/// <summary>
	/// What a dupe brought, judged on the objects it spawned (decoded, so nothing in its file can hide them): each
	/// component's kind (NPC, vehicle, prop, entity) is checked against its switch (read once; nothing is walked when all
	/// four allow). Null when every kind is allowed, else the first refused kind, or "large" when there are more objects
	/// than the check goes through.
	/// </summary>
	public static string SpawnedRefusal( Connection player, List<GameObject> spawned )
	{
		if ( spawned is null || Superuser.SettingBoolFor( SuperuserGameplayLimits.BypassRules, player ) ) return null;
		var props = Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnProps, player );
		var entities = Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnEntities, player );
		var npcs = Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnNpcs, player );
		var vehicles = Superuser.SettingBoolFor( SuperuserGameplaySettings.SpawnVehicles, player );
		if ( props && entities && npcs && vehicles ) return null;
		var inSelf = FindMode.Enabled | FindMode.Disabled | FindMode.InSelf;
		var stack = new List<GameObject>();
		foreach ( var go in spawned )
			if ( go is not null && go.IsValid() ) stack.Add( go );
		var visited = 0;
		while ( stack.Count > 0 )
		{
			if ( ++visited > MaximumDupeObjects ) return "large";
			var go = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			// an NPC or a vehicle is judged as one, not by the props and parts it is made of
			var whole = go.Components.Get<BaseNpc>( inSelf ) is not null ? "npc" : go.Components.Get<FourWheelVehicle>( inSelf ) is not null ? "vehicle" : null;
			if ( whole is not null )
			{
				if ( !Allows( whole, props, entities, npcs, vehicles ) ) return whole;
				continue;
			}

			foreach ( var component in go.Components.GetAll() )
			{
				var kind = ComponentKind( component );
				if ( kind is not null && !Allows( kind, props, entities, npcs, vehicles ) ) return kind;
			}

			foreach ( var child in go.Children )
				if ( child is not null && child.IsValid() ) stack.Add( child );
		}

		return null;
	}

	static bool Allows( string kind, bool props, bool entities, bool npcs, bool vehicles )
	{
		if ( kind == "npc" ) return npcs;
		if ( kind == "vehicle" ) return vehicles;
		if ( kind == "prop" ) return props;
		return entities;
	}

	/// <summary>The chat line for a refused kind from <see cref="SpawnedRefusal"/>.</summary>
	public static string DupeLine( string kind ) => kind == "large"
		? "That dupe is too large to check here."
		: $"That dupe holds {Plural( kind )}, which you can't spawn here.";

	static string ComponentKind( Component component )
	{
		if ( component is Prop ) return "prop";
		var name = component.ToString();
		return name is not null && name.EndsWith( "Entity" ) ? "entity" : null;
	}

	static string Key( string kind )
	{
		if ( kind == "npc" ) return SuperuserGameplaySettings.SpawnNpcs;
		if ( kind == "vehicle" ) return SuperuserGameplaySettings.SpawnVehicles;
		if ( kind == "dupe" ) return SuperuserGameplaySettings.SpawnDupes;
		if ( kind == "prop" ) return SuperuserGameplaySettings.SpawnProps;
		return SuperuserGameplaySettings.SpawnEntities;
	}

	static string Plural( string kind )
	{
		if ( kind == "npc" ) return "NPCs";
		if ( kind == "entity" ) return "entities";
		return kind + "s";
	}
}

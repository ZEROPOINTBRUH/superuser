/// <summary>One live placement. Never attach a script or a tag to the saved object itself.</summary>
public sealed class SuperuserGameplayPlacement
{
	public GameObject Object { get; private set; }
	public Guid Key { get; private set; }
	public Connection Owner { get; set; }
	public int Kind { get; private set; }
	public Vector3 LastOutside { get; set; }
	public bool HasOutside { get; set; }

	public SuperuserGameplayPlacement( GameObject go, int kind )
	{
		Object = go;
		Key = go.Id;
		Kind = kind;
	}

	public bool IsProp => Kind == SuperuserGameplayBudget.Props || Kind == SuperuserGameplayBudget.Blocks || Kind == SuperuserGameplayBudget.Buttons;

	public static int KindOf( GameObject go, bool root )
	{
		var here = FindMode.Enabled | FindMode.Disabled | FindMode.InSelf;
		if ( go.Components.Get<BuilderProp>( here ) is not null ) return SuperuserGameplayBudget.Blocks;
		if ( go.Components.Get<ButtonEntity>( here ) is not null ) return SuperuserGameplayBudget.Buttons;
		if ( go.Components.Get<RopeGibDropper>( here ) is not null ) return SuperuserGameplayBudget.Ropes;
		if ( go.Components.Get<BaseNpc>( here ) is not null ) return SuperuserGameplayBudget.Npcs;
		if ( go.Components.Get<FourWheelVehicle>( here ) is not null ) return SuperuserGameplayBudget.Vehicles;
		if ( go.Components.Get<PointLightEntity>( here ) is not null || go.Components.Get<SpotLightEntity>( here ) is not null ) return SuperuserGameplayBudget.Lights;
		if ( go.Components.Get<Prop>( here ) is not null ) return SuperuserGameplayBudget.Props;
		if ( !root || go.Tags.Has( "constraint" ) || go.Components.Get<BaseCombatWeapon>( here ) is not null || go.Components.Get<Player>( here ) is not null ) return -1;
		return SuperuserGameplayBudget.Entities;
	}
}

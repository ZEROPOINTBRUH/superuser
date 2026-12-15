/// <summary>
/// Put on each player's root by the host itself (never networked or saved): hears the player's weapons attack (the
/// engine posts each volley to the weapon's object and its ancestors on every machine) and records the fire in the
/// player's history, aimed along the weapon's aim ray as the host sees it.
/// </summary>
public sealed class CAnticheatFireHook : Component, BaseCombatWeapon.IEvents
{
	public CAnticheatModule Module { get; set; }

	public void OnWeaponEvent( BaseCombatWeapon weapon, string name )
	{
		var module = Module;
		if ( module is null || weapon is null || name != "attack" ) return;
		module.Attacked( GameObject, weapon );
	}

	/// <summary>Hooks a player's root on the host (once).</summary>
	public static void Attach( GameObject player, CAnticheatModule module )
	{
		if ( player is null || !player.IsValid() ) return;
		var root = player.Root;
		var hook = root.Components.Get<CAnticheatFireHook>();
		if ( hook is null )
		{
			hook = root.Components.Create<CAnticheatFireHook>();
			hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		}

		hook.Module = module;
	}
}

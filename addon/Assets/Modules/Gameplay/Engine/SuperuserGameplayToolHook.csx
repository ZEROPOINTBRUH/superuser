/// <summary>
/// Put on each player's root by every machine itself (never networked or saved): Sandbox asks the player's object
/// whether a toolgun may select it, on the tool user's machine. Refused when the host says this player's rank is
/// protected and the user's rank is lower (<see cref="SuperuserGameplayNet.RefusesTool"/>).
/// </summary>
public sealed class SuperuserGameplayToolHook : Component, IToolgunEvent
{
	public void OnToolgunSelect( IToolgunEvent.SelectEvent e )
	{
		if ( e.Cancelled ) return;
		var net = SuperuserGameplayNet.Find( Scene );
		if ( net is not null && net.RefusesTool( e.User, GameObject ) ) e.Cancelled = true;
	}

	/// <summary>Hooks a player's root on this machine (once).</summary>
	public static void Attach( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return;
		var root = target.Root;
		if ( root.Components.Get<SuperuserGameplayToolHook>() is not null ) return;
		var hook = root.Components.Create<SuperuserGameplayToolHook>();
		hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
	}
}

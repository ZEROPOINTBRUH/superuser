/// <summary>
/// Put on an object's root by each machine itself (never networked or saved): Sandbox asks the grabbed object whether a
/// physgun grab or a hand pickup may happen, on the grabber's machine and on the grabbed object's. On the host the
/// modules answer; elsewhere a player grab follows the refusals the host published.
/// </summary>
public sealed class SuperuserSandboxGrabHook : Component, IPhysgunEvent, ICarryEvent
{
	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( e.Cancelled ) return;
		var host = SuperuserHost.Find( Scene );
		if ( host is null ) return;
		var refused = host.State is null
			? SuperuserSandboxGrabs.Refused( host.NoGrab, e.Grabber, GameObject )
			: host.State.Modules.Grabbing( host.State, host.Adapter, e.Grabber, GameObject, false );
		if ( refused ) e.Cancelled = true;
	}

	public void OnCarryGrab( PlayerCarryEvent e )
	{
		if ( e.Cancelled ) return;
		var host = SuperuserHost.Find( Scene );
		if ( host is null || host.State is null ) return;
		var player = e.Player is null ? null : e.Player.Network.Owner;
		if ( host.State.Modules.Grabbing( host.State, host.Adapter, player, GameObject, true ) ) e.Cancelled = true;
	}

	/// <summary>Hooks an object's root on this machine (once).</summary>
	public static void Attach( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return;
		var root = target.Root;
		if ( root.Components.Get<SuperuserSandboxGrabHook>() is not null ) return;
		var hook = root.Components.Create<SuperuserSandboxGrabHook>();
		hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
	}
}

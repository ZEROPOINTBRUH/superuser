/// <summary>
/// Put on the root of every physics object by the host while anyone is vanished (never networked or saved): Sandbox
/// asks the grabbed object's root whether a physgun grab may happen, and re-asks on the host for players' grabs, so the
/// host refuses a vanished player's physgun on props whatever their game claims. Only vanish decides here; the
/// modules hear grabs through <see cref="SuperuserSandboxGrabHook"/> as before.
/// </summary>
public sealed class SuperuserSandboxVanishGrab : Component, IPhysgunEvent
{
	public const int MostObjects = 8192;

	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( e.Cancelled ) return;
		var host = SuperuserHost.Find( Scene );
		if ( host is not null && host.State is not null && host.State.Vanish.Quiets( e.Grabber ) ) e.Cancelled = true;
	}

	/// <summary>
	/// The host: every physics object's root (other than players') gets the hook, once: Rigidbody roots, and the roots of
	/// ragdolls and corpses (ModelPhysics), whose bodies the physgun grabs through the ragdoll's root.
	/// </summary>
	public static void AttachAll( Scene scene )
	{
		var seen = 0;
		foreach ( var body in scene.GetAllComponents<Rigidbody>() )
		{
			if ( ++seen > MostObjects ) return;
			Hook( body.GameObject.Root );
		}

		foreach ( var ragdoll in scene.GetAllComponents<ModelPhysics>() )
		{
			if ( ++seen > MostObjects ) return;
			Hook( ragdoll.GameObject.Root );
		}
	}

	static void Hook( GameObject root )
	{
		if ( root.Components.Get<Player>() is not null || root.Components.Get<SuperuserSandboxVanishGrab>() is not null ) return;
		var hook = root.Components.Create<SuperuserSandboxVanishGrab>();
		hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
	}
}

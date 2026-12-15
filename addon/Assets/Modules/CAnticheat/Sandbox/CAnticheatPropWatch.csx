/// <summary>
/// On a physics object's root, on the host only (never networked or saved), put there by <see cref="CAnticheatPropHook"/>.
/// Sandbox asks the object before a physgun holds, launches, freezes or unfreezes it and before a hand picks it up, and
/// tells it when a hand throws it; the watch passes each to the prop checks through the hook.
/// </summary>
public sealed class CAnticheatPropWatch : Component, IPhysgunEvent, ICarryEvent
{
	/// <summary>The hook of the CAnticheat run that put it here (null or gone: the watch does nothing).</summary>
	public CAnticheatPropHook Hook { get; set; }

	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		var hook = Hook;
		if ( hook is null || !hook.IsValid() || e is null || !Networking.IsHost ) return;
		hook.PhysgunAsked( GameObject, e );
	}

	public void OnCarryGrab( PlayerCarryEvent e )
	{
		var hook = Hook;
		if ( hook is null || !hook.IsValid() || e is null || !Networking.IsHost ) return;
		hook.CarryAsked( GameObject, e );
	}

	public void OnCarryDrop( Player player, bool thrown )
	{
		var hook = Hook;
		if ( hook is null || !hook.IsValid() || !thrown || player is null || !Networking.IsHost ) return;
		hook.Thrown( GameObject, player );
	}

	/// <summary>Watches the root of <paramref name="target"/> for <paramref name="hook"/> (a root with no physics body is left alone).</summary>
	public static void Attach( GameObject target, CAnticheatPropHook hook )
	{
		if ( target is null || !target.IsValid() || target.IsDestroyed ) return;
		var root = target.Root;
		var watch = root.Components.Get<CAnticheatPropWatch>();
		if ( watch is null )
		{
			if ( root.Components.Get<Rigidbody>( FindMode.EverythingInSelfAndDescendants ) is null ) return;
			watch = root.Components.Create<CAnticheatPropWatch>();
			watch.Flags = watch.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		}

		watch.Hook = hook;
	}
}

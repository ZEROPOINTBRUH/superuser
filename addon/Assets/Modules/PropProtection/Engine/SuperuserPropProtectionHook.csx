/// <summary>
/// On an object's root, never saved. Sandbox asks the object before a physgun grab, a hand pickup or a tool selection,
/// on the player's machine and on the host: the host decides with its state, other machines with the rules it
/// published and the hook's <see cref="Owner"/>. The host puts a networked one on every owned root the moment it owns
/// it (<see cref="Claim"/>), so it arrives with the object and names its owner even after they leave; other machines
/// put a local one (<see cref="Attach"/>) on owned roots that have none yet. On the host it also notes when the object
/// is held and let go.
/// </summary>
public sealed class SuperuserPropProtectionHook : Component, IPhysgunEvent, ICarryEvent, IToolgunEvent
{
	/// <summary>The owner's Steam ID, set by the host; "" on a local hook or an object nobody owns (Sandbox's Ownable decides then).</summary>
	[Sync( SyncFlags.FromHost )] public string Owner { get; set; } = "";

	/// <summary>Put on by this machine alone (not networked).</summary>
	public bool Local { get; set; }

	public void OnPhysgunGrab( IPhysgunEvent.GrabEvent e )
	{
		if ( e.Cancelled || Carried ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		if ( net is null ) return;
		if ( !net.MayTouch( e.Grabber, GameObject, SuperuserPropProtectionNet.GuardPhysgun, Owner ) ) e.Cancelled = true;
		else net.Grabbing( GameObject, e.Grabber );
	}

	public void OnPhysgunPickup()
	{
		Handled( true );
	}

	public void OnPhysgunDrop()
	{
		Handled( false );
	}

	public void OnCarryGrab( PlayerCarryEvent e )
	{
		if ( e.Cancelled || Carried ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		var player = e.Player is null ? null : e.Player.Network.Owner;
		if ( net is not null && !net.MayTouch( player, GameObject, SuperuserPropProtectionNet.GuardCarry, Owner ) ) e.Cancelled = true;
	}

	public void OnCarryPickup( Player player )
	{
		Handled( true );
	}

	public void OnCarryDrop( Player player, bool thrown )
	{
		Handled( false );
	}

	public void OnToolgunSelect( IToolgunEvent.SelectEvent e )
	{
		if ( e.Cancelled || Carried ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		if ( net is not null && !net.MayTouch( e.User, GameObject, SuperuserPropProtectionNet.GuardToolgun, Owner ) ) e.Cancelled = true;
	}

	// Sandbox asks a player's whole hierarchy: a hook that ended up inside another object (an old one on a weapon
	// someone picked up) must not answer for its carrier
	bool Carried => GameObject.Root.Id != GameObject.Id;

	void Handled( bool held )
	{
		if ( Carried ) return;
		var net = SuperuserPropProtectionNet.Find( Scene );
		if ( net is not null ) net.Handled( GameObject, held );
	}

	/// <summary>Hooks an object's root on this machine alone (once).</summary>
	public static void Attach( GameObject target )
	{
		if ( target is null || !target.IsValid() ) return;
		var root = target.Root;
		if ( root.Components.Get<SuperuserPropProtectionHook>() is not null ) return;
		var hook = root.Components.Create<SuperuserPropProtectionHook>();
		hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		hook.Local = true;
	}

	/// <summary>On the host: the root's networked hook names this owner ("" for nobody) on every machine; made (replacing a local one) and sent now if missing.</summary>
	public static void Claim( GameObject root, string owner )
	{
		var hook = root.Components.Get<SuperuserPropProtectionHook>();
		if ( hook is not null && hook.Local )
		{
			hook.Destroy();
			hook = null;
		}

		if ( hook is not null )
		{
			if ( hook.Owner != owner ) hook.Owner = owner;
			return;
		}

		hook = root.Components.Create<SuperuserPropProtectionHook>();
		hook.Flags = hook.Flags | ComponentFlags.NotSaved;
		hook.Owner = owner;
		if ( root.Network.Active ) root.Network.Refresh( hook );
	}
}

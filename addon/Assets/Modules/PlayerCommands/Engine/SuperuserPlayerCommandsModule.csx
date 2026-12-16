/// <summary>
/// Player commands for Sandbox: slay, slap, ignite, freeze, jail, teleports, spectate, respawn, unstuck, strip, god,
/// health and armour, cleanup, taking back spawns, map change and restart, server lock and whitelist, announcements and
/// scheduled actions. Frozen and jailed players can't spawn, use tools or grab anything; nobody can grab a frozen or
/// jailed player; god mode stops all damage. Holds are saved: they come back after a module restart, a script reload or
/// a server restart, and while the module is turned off nobody is held.
/// </summary>
public sealed class SuperuserPlayerCommandsModule : SuperuserModule
{
	public override string Id() => "playercommands";
	public override string Title() => "Player commands";
	public override string Description() => "Slay, freeze, jail, teleport, spectate, god, health, cleanup, map change, server lock, announcements and scheduled actions.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		SuperuserPlayerCommandsCatalog.Register();
		var net = SuperuserPlayerCommandsNet.Ensure( Game.ActiveScene );
		if ( net.World is null ) throw new Exception( "Player commands start only on the host." );
	}

	public override void Stop()
	{
		var net = SuperuserPlayerCommandsNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		if ( net.World is not null ) net.World.Cleanup.Finish( true );
		net.GameObject.Destroy();
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserPlayerCommandsNet.Ensure( Game.ActiveScene );
		var world = net.World;
		if ( world is null )
		{
			Superuser.Refuse( "unsupported", "Player commands are still starting; try again in a moment." );
			return;
		}

		switch ( command )
		{
			case "slay":
			case "slap":
			case "ignite":
			case "extinguish":
			case "god":
			case "ungod":
			case "hp":
			case "armour":
			case "strip":
			case "respawn":
				SuperuserPlayerCommandsBodyCommands.Run( net, world, caller, command );
				return;
			case "freeze":
			case "unfreeze":
			case "jail":
			case "unjail":
			case "bring":
			case "goto":
			case "send":
			case "teleport":
			case "return":
			case "unstuck":
			case "spectate":
			case "unspectate":
				SuperuserPlayerCommandsMoveCommands.Run( net, world, caller, command );
				return;
		}

		SuperuserPlayerCommandsServerCommands.Run( net, world, caller, command );
	}

	public override void OnDamage( GameObject victim, GameObject attacker )
	{
		var world = World();
		var owner = victim is null || victim.Network is null ? null : victim.Network.Owner;
		if ( world is not null && owner is not null && victim.Components.Get<Player>() is not null && world.Shields( world.Ids.Id( owner ) ) )
			Superuser.Cancel();
	}

	public override void OnSpawn( Connection player )
	{
		RefuseHeld( player );
	}

	public override void OnTool( Connection player, GameObject target )
	{
		RefuseHeld( player );
	}

	public override void OnPhysgunGrab( Connection grabber, GameObject target )
	{
		RefuseGrab( grabber, target );
	}

	public override void OnCarry( Connection player, GameObject target )
	{
		RefuseGrab( player, target );
	}

	// Frozen and jailed players don't spawn, use tools or grab
	void RefuseHeld( Connection player )
	{
		var world = World();
		if ( world is not null && player is not null && world.Held( world.Ids.Id( player ) ) is not null ) Superuser.Cancel();
	}

	// ... and nobody moves them or their cell
	void RefuseGrab( Connection grabber, GameObject target )
	{
		RefuseHeld( grabber );
		var world = World();
		if ( world is null || target is null ) return;
		var root = target.Root;
		if ( root.Tags.Has( SuperuserPlayerCommandsCage.Tag ) )
		{
			Superuser.Cancel();
			return;
		}

		var owner = root.Components.Get<Player>() is null || root.Network is null ? null : root.Network.Owner;
		if ( owner is not null && world.Held( world.Ids.Id( owner ) ) is not null ) Superuser.Cancel();
	}

	static SuperuserPlayerCommandsWorld World()
	{
		var net = SuperuserPlayerCommandsNet.Find( Game.ActiveScene );
		return net is null ? null : net.World;
	}
}

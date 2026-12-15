/// <summary>Commands on a player's body: slay, slap, ignite and extinguish, god mode, health, armour, strip, respawn.</summary>
public static class SuperuserPlayerCommandsBodyCommands
{
	const float SlapSpeed = 320f;

	public static void Run( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, string command )
	{
		var target = SuperuserPlayerCommandsAsk.Target( "target", caller );
		if ( target is null ) return;
		var name = SuperuserPlayerCommandsAsk.Name( target );
		var id = SuperuserPlayerCommandsBodies.Id( target );
		var undoTarget = SuperuserPlayerCommandsAsk.UndoTarget( target, caller );
		switch ( command )
		{
			case "god":
			case "ungod":
				God( world, id, name, command == "god", undoTarget );
				return;
			case "extinguish":
				if ( world.Fires.Extinguish( id ) ) Superuser.Reply( $"Put out {name}." );
				else Superuser.Refuse( "nochange", $"{name} isn't burning." );
				return;
			case "respawn":
				Respawn( world, target, id, name );
				return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		if ( body is null ) return;
		switch ( command )
		{
			case "slay": Slay( world, body, id, name ); return;
			case "slap": Slap( net, target, body, name ); return;
			case "ignite": Ignite( world, body, id, name, undoTarget ); return;
			case "hp": Health( body, name, undoTarget, false ); return;
			case "armour": Health( body, name, undoTarget, true ); return;
			case "strip": Strip( body, name ); return;
		}
	}

	static void Slay( SuperuserPlayerCommandsWorld world, Player body, string id, string name )
	{
		if ( body.IsSpawnProtected )
		{
			world.SlayLater( id );
			Superuser.Reply( $"{name} just spawned and is protected for a moment; they die as soon as that ends." );
			return;
		}

		if ( world.Slay( body, id ) )
		{
			Superuser.Reply( $"Killed {name}." );
			return;
		}

		var sandboxGod = body.PlayerData is not null && body.PlayerData.IsGodMode;
		Superuser.Refuse( "failed", sandboxGod
			? $"{name} survived: Sandbox's own god mode (the god console command) is on for them."
			: $"{name} survived: something on the server stopped the damage." );
	}

	static void Slap( SuperuserPlayerCommandsNet net, Connection target, Player body, string name )
	{
		var damage = Superuser.HasArg( "damage" ) ? Superuser.ArgInteger( "damage" ) : 0;
		var angle = Game.Random.Float( 0f, MathF.PI * 2f );
		var push = new Vector3( MathF.Cos( angle ), MathF.Sin( angle ), 0f ) * SlapSpeed + Vector3.Up * SlapSpeed;
		var before = body.Health + body.Armour;
		if ( damage > 0 ) body.OnDamage( new DamageInfo( damage, null, null ) );
		var taken = (long)MathF.Round( before - (body.IsValid() ? body.Health + body.Armour : 0f) );
		net.SendPush( target, push );
		if ( damage == 0 ) Superuser.Reply( $"Slapped {name}." );
		else if ( taken > 0 ) Superuser.Reply( $"Slapped {name} for {taken} damage." );
		else Superuser.Reply( $"Slapped {name}; nothing let the {damage} damage through (god mode, spawn protection or a module)." );
	}

	static void Ignite( SuperuserPlayerCommandsWorld world, Player body, string id, string name, string undoTarget )
	{
		var seconds = Superuser.HasArg( "seconds" ) ? Superuser.ArgInteger( "seconds" ) : 10;
		var problem = world.Fires.Ignite( body, id, seconds );
		if ( problem is not null )
		{
			Superuser.Refuse( "failed", problem );
			return;
		}

		var perSecond = SuperuserPlayerCommandsFires.DamagePerSecond();
		var hurt = world.IsGod( id ) ? " They are in god mode, so it won't hurt."
			: perSecond > 0 ? $" It does {perSecond:0.#} damage a second." : " Burning does no damage (the burn damage setting is 0).";
		Superuser.Reply( $"Set {name} on fire for {seconds} s." + hurt );
		Superuser.Undo( "extinguish" + undoTarget );
	}

	static void God( SuperuserPlayerCommandsWorld world, string id, string name, bool on, string undoTarget )
	{
		if ( !world.SetGod( id, on ) )
		{
			Superuser.Refuse( "nochange", on ? $"{name} already can't take damage." : $"{name} isn't in god mode." );
			return;
		}

		Superuser.Reply( on ? $"God mode on for {name}: no damage until /ungod (or until this module restarts)." : $"God mode off for {name}." );
		Superuser.Undo( (on ? "ungod" : "god") + undoTarget );
	}

	static void Health( Player body, string name, string undoTarget, bool armour )
	{
		var amount = Superuser.ArgInteger( "amount" );
		var old = (long)MathF.Round( armour ? body.Armour : body.Health );
		if ( old == amount )
		{
			Superuser.Refuse( "nochange", $"{name} already has {amount} {(armour ? "armour" : "health")}." );
			return;
		}

		if ( armour ) body.Armour = amount;
		else body.Health = amount;
		Superuser.Reply( $"Set {name}'s {(armour ? "armour" : "health")} to {amount} (was {old})." );
		Superuser.Undo( $"{(armour ? "armour" : "hp")} {Math.Max( old, armour ? 0L : 1L )}{undoTarget}" );
	}

	static void Strip( Player body, string name )
	{
		var inventory = body.GetComponent<PlayerInventory>();
		var weapons = inventory is null ? new List<BaseCombatWeapon>() : inventory.Weapons.ToList();
		if ( weapons.Count == 0 )
		{
			Superuser.Refuse( "nochange", $"{name} holds no weapons." );
			return;
		}

		foreach ( var weapon in weapons ) inventory.Remove( weapon );
		var left = inventory.Weapons.Count( weapon => weapon.IsValid() && !weapon.GameObject.IsDestroyed );
		if ( left > 0 ) Superuser.Refuse( "failed", $"Took {weapons.Count - left} of {weapons.Count} weapons from {name}; something kept the rest." );
		else Superuser.Reply( $"Took {weapons.Count} weapons from {name}." );
	}

	// A dead player spawns at once; a living one loses their body now and gets the new one next tick
	static void Respawn( SuperuserPlayerCommandsWorld world, Connection target, string id, string name )
	{
		var body = SuperuserPlayerCommandsBodies.Body( target );
		if ( body is not null )
		{
			world.RespawnSoon( body, id );
			Superuser.Reply( $"Respawning {name} at a spawn point." );
			return;
		}

		var manager = Game.ActiveScene.GetSystem<GameManager>();
		var player = manager is null ? null : manager.Respawn( target );
		if ( player is null ) Superuser.Refuse( "failed", $"Sandbox didn't respawn {name}." );
		else Superuser.Reply( $"Respawned {name}." );
	}
}

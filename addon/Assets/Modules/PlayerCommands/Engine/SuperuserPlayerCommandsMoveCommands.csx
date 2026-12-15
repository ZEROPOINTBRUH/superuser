/// <summary>
/// Commands that hold or move players: freeze, jail, bring, goto, send, teleport, return, unstuck, spectate. Every
/// teleport remembers where the player was, so /return (and Undo) puts them back.
/// </summary>
public static class SuperuserPlayerCommandsMoveCommands
{
	public static void Run( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, string command )
	{
		switch ( command )
		{
			case "goto": Goto( net, world, caller ); return;
			case "send": Send( net, world, caller ); return;
			case "unspectate": Unspectate( net, world, caller ); return;
			case "unfreeze": Unfreeze( world ); return;
			case "unjail": Unjail( net, world ); return;
		}

		var target = SuperuserPlayerCommandsAsk.Target( "target", caller );
		if ( target is null ) return;
		var id = SuperuserPlayerCommandsBodies.Id( target );
		var undoTarget = SuperuserPlayerCommandsAsk.UndoTarget( target, caller );
		switch ( command )
		{
			case "spectate": Spectate( net, world, caller, target, id ); return;
			case "return": Return( net, world, target, id ); return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		if ( body is null ) return;
		switch ( command )
		{
			case "freeze": Freeze( world, target, body, id ); return;
			case "jail": Jail( net, world, target, body, id ); return;
			case "bring": Bring( net, world, caller, target, body, id ); return;
			case "teleport": Look( net, world, caller, target, body, id, undoTarget ); return;
			case "unstuck": Unstuck( net, world, target, body, id, undoTarget ); return;
		}
	}

	static void Freeze( SuperuserPlayerCommandsWorld world, Connection target, Player body, string id )
	{
		var held = world.Hold( id );
		if ( held is null )
		{
			Superuser.Refuse( "failed", $"At most {SuperuserPlayerCommandsWorld.MaximumHeld} players can be held at once." );
			return;
		}

		if ( held.Frozen )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} is already frozen." );
			return;
		}

		var before = held.Copy();
		PlaceAt( held, body );
		held.Frozen = true;
		held.FreezeSpot = held.Jailed ? held.Cell : body.WorldPosition;
		if ( Unsaved( world, held, before ) ) return;
		Superuser.Reply( $"Froze {target.DisplayName}: no moving, shooting or tools until /unfreeze." );
		Superuser.Undo( "unfreeze " + id );
	}

	// Online or not (by Steam ID): a player who left while held can still be freed; only their saved hold changes
	static void Unfreeze( SuperuserPlayerCommandsWorld world )
	{
		var id = Superuser.ArgPlayer( "target" );
		var target = Superuser.ArgConnection( "target" );
		var name = target is null ? id : target.DisplayName;
		var held = world.Held( id );
		if ( held is null || !held.Frozen )
		{
			Superuser.Refuse( "nochange", $"{name} isn't frozen." );
			return;
		}

		var before = held.Copy();
		held.Frozen = false;
		if ( Unsaved( world, held, before ) ) return;
		Superuser.Reply( $"{name} can move again." );
		if ( target is not null ) Superuser.Undo( "freeze " + id );
	}

	static void Jail( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, Player body, string id )
	{
		var held = world.Hold( id );
		if ( held is null || held.Jailed )
		{
			Superuser.Refuse( held is null ? "failed" : "nochange", held is null ? $"At most {SuperuserPlayerCommandsWorld.MaximumHeld} players can be held at once." : $"{target.DisplayName} is already jailed." );
			return;
		}

		var before = held.Copy();
		held.Before = body.WorldPosition;
		held.Cell = body.WorldPosition;
		held.Placed = true;
		held.Jailed = true;
		if ( held.Frozen ) held.FreezeSpot = held.Cell;
		if ( Unsaved( world, held, before ) ) return;
		held.Cage = SuperuserPlayerCommandsCage.Build( net.Scene, held.Cell, target.DisplayName );
		net.SendMove( target, held.Cell, 0f, false );
		Superuser.Reply( $"Jailed {target.DisplayName}: they can't leave the cell, shoot, spawn or use tools until /unjail." );
		Superuser.Undo( "unjail " + id );
	}

	static void Unjail( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world )
	{
		var id = Superuser.ArgPlayer( "target" );
		var target = Superuser.ArgConnection( "target" );
		var name = target is null ? id : target.DisplayName;
		var held = world.Held( id );
		if ( held is null || !held.Jailed )
		{
			Superuser.Refuse( "nochange", $"{name} isn't jailed." );
			return;
		}

		var saved = held.Copy();
		held.Jailed = false;
		if ( held.Frozen ) held.FreezeSpot = held.Before;
		var before = held.Before;
		if ( Unsaved( world, held, saved ) ) return;
		if ( held.Cage.IsValid() ) held.Cage.Destroy();
		held.Cage = null;
		if ( saved.Placed && SuperuserPlayerCommandsBodies.Body( target ) is not null ) net.SendMove( target, before, 0f, false );
		Superuser.Reply( target is null ? $"Freed {name} (offline): they won't be jailed when they come back." : $"Freed {name} and put them back where they were." );
		if ( target is not null ) Superuser.Undo( "jail " + id );
	}

	static void Bring( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, Connection target, Player body, string id )
	{
		var admin = SuperuserPlayerCommandsAsk.CallerBody( caller );
		if ( admin is null || Jailed( world, target, id ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( SuperuserPlayerCommandsBodies.InFront( admin ), body.GameObject );
		if ( !Move( net, world, target, body, id, spot, SuperuserPlayerCommandsBodies.YawTowards( spot, admin.WorldPosition ) ) ) return;
		Superuser.Reply( $"Brought {target.DisplayName} to you." );
		Superuser.Undo( "return " + id );
	}

	static void Goto( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller )
	{
		var admin = SuperuserPlayerCommandsAsk.CallerBody( caller );
		if ( admin is null ) return;
		var target = Superuser.ArgConnection( "target" );
		var adminId = SuperuserPlayerCommandsBodies.Id( caller );
		if ( target is null || SuperuserPlayerCommandsBodies.Id( target ) == adminId )
		{
			Superuser.Refuse( target is null ? "notfound" : "invalid", target is null ? "That player isn't online any more." : "You are already there." );
			return;
		}

		var there = SuperuserPlayerCommandsAsk.Body( target );
		if ( there is null || Jailed( world, caller, adminId ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( SuperuserPlayerCommandsBodies.InFront( there ), admin.GameObject );
		if ( !Move( net, world, caller, admin, adminId, spot, SuperuserPlayerCommandsBodies.YawTowards( spot, there.WorldPosition ) ) ) return;
		Superuser.Reply( $"Went to {target.DisplayName}." );
		Superuser.Undo( "return" );
	}

	static void Send( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller )
	{
		var target = Superuser.ArgConnection( "target" );
		var to = Superuser.ArgConnection( "to" );
		if ( target is null || to is null )
		{
			Superuser.Refuse( "notfound", "That player isn't online any more." );
			return;
		}

		var id = SuperuserPlayerCommandsBodies.Id( target );
		if ( id == SuperuserPlayerCommandsBodies.Id( to ) )
		{
			Superuser.Refuse( "invalid", $"{target.DisplayName} is already with themself." );
			return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		var there = body is null ? null : SuperuserPlayerCommandsAsk.Body( to );
		if ( there is null || Jailed( world, target, id ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( SuperuserPlayerCommandsBodies.InFront( there ), body.GameObject );
		if ( !Move( net, world, target, body, id, spot, SuperuserPlayerCommandsBodies.YawTowards( spot, there.WorldPosition ) ) ) return;
		Superuser.Reply( $"Sent {target.DisplayName} to {to.DisplayName}." );
		Superuser.Undo( "return " + id );
	}

	static void Look( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, Connection target, Player body, string id, string undoTarget )
	{
		var admin = SuperuserPlayerCommandsAsk.CallerBody( caller );
		if ( admin is null || Jailed( world, target, id ) ) return;
		var look = SuperuserPlayerCommandsBodies.LookPoint( admin );
		if ( look.Distance( admin.EyeTransform.Position ) < 1f )
		{
			Superuser.Refuse( "invalid", "You aren't looking at anything within reach; look at the ground or a wall where they should go." );
			return;
		}

		var spot = SuperuserPlayerCommandsBodies.ClearSpot( look, body.GameObject );
		if ( !Move( net, world, target, body, id, spot, 0f ) ) return;
		Superuser.Reply( $"Moved {target.DisplayName} to where you are looking." );
		Superuser.Undo( "return" + undoTarget );
	}

	static void Return( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, string id )
	{
		if ( !world.HasReturn( id ) )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} hasn't been teleported, so there is nowhere to return them to." );
			return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		if ( body is null || Jailed( world, target, id ) ) return;
		var spot = world.TakeReturn( id );
		if ( !Teleport( net, world, target, id, spot, 0f, false ) )
		{
			world.RememberReturn( id, spot );
			return;
		}

		Superuser.Reply( $"Returned {target.DisplayName} to where they were." );
	}

	static void Unstuck( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, Player body, string id, string undoTarget )
	{
		if ( SuperuserPlayerCommandsBodies.IsClear( body ) )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} isn't stuck: there is room where they stand." );
			return;
		}

		if ( Jailed( world, target, id ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( body.WorldPosition, body.GameObject );
		if ( spot.Distance( body.WorldPosition ) < 1f )
		{
			Superuser.Refuse( "failed", $"There is no free spot near {target.DisplayName}." );
			return;
		}

		var distance = (long)spot.Distance( body.WorldPosition );
		if ( !Move( net, world, target, body, id, spot, 0f ) ) return;
		Superuser.Reply( $"Moved {target.DisplayName} {distance} units to a free spot." );
		Superuser.Undo( "return" + undoTarget );
	}

	static void Spectate( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, Connection target, string id )
	{
		if ( caller is null )
		{
			Superuser.Refuse( "unsupported", "The server console has no camera; spectate as a player." );
			return;
		}

		var adminId = SuperuserPlayerCommandsBodies.Id( caller );
		world.SetWatching( adminId, id );
		net.SendWatch( caller, id );
		Superuser.Reply( $"Spectating {target.DisplayName}: move the mouse to look around, /unspectate to stop." );
		Superuser.Undo( "unspectate" );
	}

	static void Unspectate( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller )
	{
		var adminId = SuperuserPlayerCommandsBodies.Id( caller );
		if ( caller is null || world.Watching( adminId ) == "" )
		{
			Superuser.Refuse( "nochange", "You aren't spectating anyone." );
			return;
		}

		world.SetWatching( adminId, "" );
		net.SendWatch( caller, "" );
		Superuser.Reply( "Stopped spectating." );
	}

	// A teleport: move them, then remember where they were; false (refused) when it couldn't be saved
	static bool Move( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, Player body, string id, Vector3 spot, float yaw )
	{
		var from = body.WorldPosition;
		if ( !Teleport( net, world, target, id, spot, yaw, true ) ) return false;
		world.RememberReturn( id, from );
		return true;
	}

	// A frozen player is held at the new spot from now on; false (refused) when that couldn't be saved
	static bool Teleport( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, string id, Vector3 spot, float yaw, bool turn )
	{
		var held = world.Held( id );
		if ( held is not null && held.Frozen )
		{
			var before = held.Copy();
			held.FreezeSpot = spot;
			if ( Unsaved( world, held, before ) ) return false;
		}

		net.SendMove( target, spot, yaw, turn );
		return true;
	}

	// A hold carried over from another map gets its positions from the body before a command changes it
	static void PlaceAt( SuperuserPlayerCommandsHeld held, Player body )
	{
		if ( held.Placed ) return;
		held.FreezeSpot = body.WorldPosition;
		held.Cell = body.WorldPosition;
		held.Before = body.WorldPosition;
		held.Placed = true;
	}

	// Saves a changed hold; when that fails the hold goes back to before and the command is refused
	static bool Unsaved( SuperuserPlayerCommandsWorld world, SuperuserPlayerCommandsHeld held, SuperuserPlayerCommandsHeld before )
	{
		var unsaved = world.Commit( held, before );
		if ( unsaved is null ) return false;
		Superuser.Refuse( "failed", unsaved.StartsWith( "Not saved" ) ? unsaved : "Not saved: " + unsaved );
		return true;
	}

	static bool Jailed( SuperuserPlayerCommandsWorld world, Connection target, string id )
	{
		if ( !world.IsJailed( id ) ) return false;
		Superuser.Refuse( "conflict", $"{target.DisplayName} is jailed; /unjail them first." );
		return true;
	}
}

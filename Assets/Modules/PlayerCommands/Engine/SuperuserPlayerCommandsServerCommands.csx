/// <summary>
/// Commands on the server: cleanup, taking back spawns, map change and restart, lock and whitelist, announcements and
/// the schedule. Changes to who may join and to the schedule are saved before they are answered.
/// </summary>
public static class SuperuserPlayerCommandsServerCommands
{
	public static void Run( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, string command )
	{
		var server = world.Server;
		switch ( command )
		{
			case "cleanup": Cleanup( net ); return;
			case "undospawns": UndoSpawns( world ); return;
			case "map":
			case "restart":
				Superuser.Refuse( "failed", SuperuserPlayerCommandsServer.NoMapLoads );
				return;
			case "lock": Lock( server, true ); return;
			case "unlock": Lock( server, false ); return;
			case "whitelist": Whitelist( server, caller ); return;
			case "announce": Announce( net ); return;
		}

		SuperuserPlayerCommandsScheduleCommands.Run( server, caller, command );
	}

	static void Cleanup( SuperuserPlayerCommandsNet net )
	{
		if ( !Superuser.HasArg( "target" ) )
		{
			var cleanup = net.Scene.GetSystem<CleanupSystem>();
			if ( cleanup is null || !cleanup.HasBaseline )
			{
				Superuser.Refuse( "unsupported", "Sandbox's cleanup isn't ready on this map yet." );
				return;
			}

			cleanup.Cleanup();
			Superuser.Reply( "Cleaned up the map: everything players spawned is gone and broken map props are back." );
			return;
		}

		var target = Superuser.ArgConnection( "target" );
		if ( target is null )
		{
			Superuser.Refuse( "notfound", "That player isn't online any more." );
			return;
		}

		var owned = new List<GameObject>();
		foreach ( var ownable in net.Scene.GetAllComponents<Ownable>() )
			if ( ownable.Owner is not null && ownable.Owner.Id == target.Id ) owned.Add( ownable.GameObject );
		var cleaning = new CleanupEvent { Client = target, Objects = owned };
		net.Scene.RunEvent<ICleanupEvents>( listener => listener.OnCleaningUp( cleaning ) );
		if ( cleaning.Cancelled )
		{
			Superuser.Refuse( "cancelled", $"Something on the server stopped the cleanup of {target.DisplayName}'s things." );
			return;
		}

		var removed = 0;
		foreach ( var item in owned )
		{
			if ( !item.IsValid() ) continue;
			item.Destroy();
			removed++;
		}

		if ( removed == 0 ) Superuser.Refuse( "nochange", $"{target.DisplayName} has nothing spawned." );
		else Superuser.Reply( $"Removed {removed} of {target.DisplayName}'s things." );
	}

	static void UndoSpawns( SuperuserPlayerCommandsWorld world )
	{
		var id = Superuser.ArgPlayer( "target" );
		var count = Superuser.HasArg( "count" ) ? (int)Superuser.ArgInteger( "count" ) : 1;
		var online = Superuser.ArgConnection( "target" );
		var who = online is null ? id : online.DisplayName;
		var removed = world.Spawns.Undo( id, count );
		if ( removed == 0 ) Superuser.Refuse( "nochange", $"Nothing {who} spawned is left to take back." );
		else Superuser.Reply( $"Took back {who}'s latest {(count == 1 ? "spawn" : count + " spawns")}: {removed} objects removed." );
	}

	static void Lock( SuperuserPlayerCommandsServer server, bool locking )
	{
		var gate = server.Gate;
		var reason = locking && Superuser.HasArg( "reason" ) ? Superuser.ArgText( "reason" ).Trim() : "";
		if ( reason.Length > SuperuserPlayerCommandsGate.MaximumReasonLength )
		{
			Superuser.Refuse( "invalid", $"The reason is at most {SuperuserPlayerCommandsGate.MaximumReasonLength} characters." );
			return;
		}

		var mode = locking ? SuperuserPlayerCommandsGate.Locked : SuperuserPlayerCommandsGate.Open;
		if ( gate.Mode == mode && gate.Reason == reason )
		{
			Superuser.Refuse( "nochange", locking ? "The server is already locked." : "Anyone can join already." );
			return;
		}

		if ( !Switch( server, mode, reason ) ) return;
		Superuser.Reply( locking ? "Locked the server: nobody new can join; players here stay." : "Unlocked the server: anyone can join." );
	}

	static void Whitelist( SuperuserPlayerCommandsServer server, Connection caller )
	{
		var action = Superuser.ArgText( "action" );
		var gate = server.Gate;
		if ( action == "list" )
		{
			var listed = gate.Listed();
			Superuser.Reply( listed.Count == 0 ? "The whitelist is empty." : $"Whitelist ({listed.Count}, {(gate.Mode == SuperuserPlayerCommandsGate.Whitelist ? "on" : "off")}): " + string.Join( ", ", listed.Select( id => Label( id, caller ) ) ) );
			return;
		}

		if ( action == "on" || action == "off" )
		{
			var mode = action == "on" ? SuperuserPlayerCommandsGate.Whitelist : SuperuserPlayerCommandsGate.Open;
			if ( gate.Mode == mode || (action == "off" && gate.Mode != SuperuserPlayerCommandsGate.Whitelist) )
			{
				Superuser.Refuse( "nochange", action == "on" ? "The whitelist is already on." : "The whitelist isn't on." );
				return;
			}

			if ( Switch( server, mode, "" ) ) Superuser.Reply( action == "on" ? $"Whitelist on: only the {gate.ListedCount} listed players (and staff with the bypass) can join." : "Whitelist off: anyone can join." );
			return;
		}

		List( server, action == "add", caller );
	}

	static void List( SuperuserPlayerCommandsServer server, bool add, Connection caller )
	{
		if ( !Superuser.HasArg( "player" ) )
		{
			Superuser.Refuse( "invalid", $"Name the player to {(add ? "add" : "remove")}: /whitelist {(add ? "add" : "remove")} <player>." );
			return;
		}

		var id = Superuser.ArgPlayer( "player" );
		var gate = server.Gate;
		bool changed;
		try
		{
			changed = add ? gate.List( id ) : gate.Unlist( id );
		}
		catch ( Exception e )
		{
			Superuser.Refuse( "conflict", e.Message );
			return;
		}

		if ( !changed )
		{
			Superuser.Refuse( "nochange", add ? $"{Label( id, caller )} is already on the whitelist." : $"{Label( id, caller )} isn't on the whitelist." );
			return;
		}

		var unsaved = server.SaveGate();
		if ( unsaved is not null )
		{
			if ( add ) gate.Unlist( id );
			else gate.List( id );
			Superuser.Refuse( "storage", "Not saved: " + unsaved );
			return;
		}

		Superuser.Reply( add ? $"Added {Label( id, caller )} to the whitelist." : $"Removed {Label( id, caller )} from the whitelist." );
		Superuser.Undo( (add ? "whitelist remove " : "whitelist add ") + id );
	}

	// Changes who may join and saves it; refuses (and changes nothing) when it can't be saved. Undo goes back to the mode before.
	static bool Switch( SuperuserPlayerCommandsServer server, string mode, string reason )
	{
		var gate = server.Gate;
		var oldMode = gate.Mode;
		var oldReason = gate.Reason;
		gate.SetMode( mode, reason );
		var unsaved = server.SaveGate();
		if ( unsaved is not null )
		{
			gate.SetMode( oldMode, oldReason );
			Superuser.Refuse( "storage", "Not saved: " + unsaved );
			return false;
		}

		if ( oldMode == SuperuserPlayerCommandsGate.Open ) Superuser.Undo( "unlock" );
		else if ( oldMode == SuperuserPlayerCommandsGate.Whitelist ) Superuser.Undo( "whitelist on" );
		else Superuser.Undo( oldReason == "" || oldReason.Contains( "\"" ) || oldReason.Contains( "'" ) ? "lock" : "lock " + oldReason );
		return true;
	}

	static void Announce( SuperuserPlayerCommandsNet net )
	{
		var text = Superuser.ArgText( "text" ).Trim();
		if ( text == "" || text.Length > SuperuserPlayerCommandsWorld.MaximumAnnouncement )
		{
			Superuser.Refuse( "invalid", $"An announcement is 1 to {SuperuserPlayerCommandsWorld.MaximumAnnouncement} characters." );
			return;
		}

		net.Announce( text );
		Superuser.Reply( "Announced to everyone." );
	}

	// An online player's name with their Steam ID, else the Steam ID (also for a player hidden from the viewer)
	static string Label( string steamId, Connection viewer )
	{
		var online = Superuser.IsHidden( steamId, viewer ) ? null : SuperuserPlayerCommandsBodies.Find( steamId );
		return online is null ? steamId : $"{online.DisplayName} ({steamId})";
	}
}

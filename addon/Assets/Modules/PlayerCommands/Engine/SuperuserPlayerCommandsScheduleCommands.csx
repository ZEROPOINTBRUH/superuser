/// <summary>/schedule, /schedules and /unschedule: restarts, map changes and announcements at a time, saved before they are answered.</summary>
public static class SuperuserPlayerCommandsScheduleCommands
{
	public static void Run( SuperuserPlayerCommandsServer server, Connection caller, string command )
	{
		switch ( command )
		{
			case "schedule": Add( server, caller ); return;
			case "schedules": List( server ); return;
			case "unschedule": Remove( server ); return;
		}
	}

	static void Add( SuperuserPlayerCommandsServer server, Connection caller )
	{
		var kind = Superuser.ArgText( "what" );
		var when = Superuser.ArgText( "when" );
		var detail = Superuser.HasArg( "detail" ) ? Superuser.ArgText( "detail" ).Trim() : "";
		var now = SuperuserUtc.Seconds( DateTime.UtcNow );
		var seconds = SuperuserPlayerCommandsWhen.SecondsFrom( when, now );
		string problem = null;
		if ( seconds < 0 ) problem = $"'{when}' isn't a time: give a length such as 10m or 2h, or a time of day in UTC such as 21:40 (at most a week ahead).";
		else if ( kind == SuperuserPlayerCommandsTask.Announce && (detail == "" || detail.Length > SuperuserPlayerCommandsWorld.MaximumAnnouncement) )
			problem = $"Give the announcement after the time, 1 to {SuperuserPlayerCommandsWorld.MaximumAnnouncement} characters.";
		else if ( kind == SuperuserPlayerCommandsTask.Map && !SuperuserMapsLists.IsIdent( detail.ToLowerInvariant() ) )
			problem = "A scheduled map change needs a package ident, such as facepunch.construct.";
		if ( kind == SuperuserPlayerCommandsTask.Map ) detail = detail.ToLowerInvariant();
		else if ( kind == SuperuserPlayerCommandsTask.Restart && detail != "" )
			problem = "A scheduled restart doesn't take a map.";
		if ( problem is not null )
		{
			Superuser.Refuse( "invalid", problem );
			return;
		}

		if ( caller is not null && !Superuser.Has( caller, SuperuserPlayerCommandsServer.ActionPermission( kind ) ) )
		{
			Superuser.Refuse( "denied", kind == SuperuserPlayerCommandsTask.Announce ? "You can't schedule announcements: you can't /announce." : "You can't schedule restarts or map changes: you can't /map." );
			return;
		}

		var actor = caller is null ? "console" : SuperuserPlayerCommandsBodies.Id( caller );
		var task = server.Schedule.Add( kind, now + seconds, detail, actor, caller is null ? "Console" : caller.DisplayName, now );
		if ( task is null )
		{
			Superuser.Refuse( "conflict", $"At most {SuperuserPlayerCommandsSchedule.MaximumTasks} actions can be scheduled; cancel one with /unschedule." );
			return;
		}

		var unsaved = server.SaveSchedule();
		if ( unsaved is not null )
		{
			server.Schedule.Remove( task.Id );
			Superuser.Refuse( "storage", "Not saved: " + unsaved );
			return;
		}

		Superuser.Reply( $"Scheduled the {task.Describe()} for {SuperuserUtc.Text( task.At )} (in {SuperuserPlayerCommandsWhen.Text( seconds )}), number {task.Id}." );
		Superuser.Undo( "unschedule " + task.Id );
	}

	static void List( SuperuserPlayerCommandsServer server )
	{
		var tasks = server.Schedule.All();
		if ( tasks.Count == 0 )
		{
			Superuser.Reply( "Nothing is scheduled." );
			return;
		}

		var now = SuperuserUtc.Seconds( DateTime.UtcNow );
		foreach ( var task in tasks )
			Superuser.Reply( $"{task.Id}: {task.Describe()} at {SuperuserUtc.Text( task.At )} (in {SuperuserPlayerCommandsWhen.Text( task.At - now )}), by {task.ActorName}" );
	}

	static void Remove( SuperuserPlayerCommandsServer server )
	{
		var id = (int)Superuser.ArgInteger( "id" );
		var task = server.Schedule.Find( id );
		if ( task is null )
		{
			Superuser.Refuse( "notfound", $"Nothing scheduled has number {id}. Type /schedules for the list." );
			return;
		}

		server.Schedule.Remove( id );
		var unsaved = server.SaveSchedule();
		if ( unsaved is not null )
		{
			server.Schedule.Put( task );
			Superuser.Refuse( "storage", "Not saved: " + unsaved );
			return;
		}

		Superuser.Reply( $"Cancelled the {task.Describe()} set for {SuperuserUtc.Text( task.At )}." );
	}
}

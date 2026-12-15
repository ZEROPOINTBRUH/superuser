/// <summary>Scheduled actions: when they run, the warnings before them, and what survives a restart of the server.</summary>
public static class SuperuserPlayerCommandsScheduleTests
{
	// 2026-12-06 21:30:00 UTC
	const long Now = 1796592600;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "a length from now", SuperuserPlayerCommandsWhen.SecondsFrom( "10m", Now ) == 600 );
		Check( failures, "a time later today", SuperuserPlayerCommandsWhen.SecondsFrom( "21:40", Now ) == 600 );
		Check( failures, "a time already past is tomorrow", SuperuserPlayerCommandsWhen.SecondsFrom( "21:30", Now ) == 86400 );
		Check( failures, "nonsense, permanent and too far are refused",
			SuperuserPlayerCommandsWhen.SecondsFrom( "24:00", Now ) == -1 && SuperuserPlayerCommandsWhen.SecondsFrom( "9:5", Now ) == -1
			&& SuperuserPlayerCommandsWhen.SecondsFrom( "perm", Now ) == -1 && SuperuserPlayerCommandsWhen.SecondsFrom( "8d", Now ) == -1 );

		var schedule = new SuperuserPlayerCommandsSchedule();
		var restart = schedule.Add( SuperuserPlayerCommandsTask.Restart, Now + 400, "", "console", "Console", Now );
		schedule.Add( SuperuserPlayerCommandsTask.Announce, Now + 100, "Event soon", "console", "Console", Now );
		var close = schedule.Add( SuperuserPlayerCommandsTask.Map, Now + 30, "facepunch.construct", "console", "Console", Now );
		Check( failures, "soonest first", string.Join( ",", schedule.All().Select( task => task.Kind ) ) == "map,announce,restart" );
		Check( failures, "warnings already past are skipped", close.Warned == 2 && restart.Warned == 0 );

		var first = schedule.TakeWarnings( Now + 100 );
		var again = schedule.TakeWarnings( Now + 101 );
		Check( failures, "each warning once", first.Count == 1 && first[0] == "The server restarts in 5 min." && again.Count == 0 );
		var late = schedule.TakeWarnings( Now + 395 );
		Check( failures, "a late check gives the nearest warning only", late.Count == 1 && late[0] == "The server restarts in 5 s." && restart.Warned == 3 );

		var due = schedule.TakeDue( Now + 100 );
		Check( failures, "due actions leave the schedule", due.Count == 2 && due[0].Kind == "map" && schedule.Count == 1 );

		var saved = schedule.Write().ToJsonString();
		var dropped = new List<SuperuserPlayerCommandsTask>();
		var back = SuperuserPlayerCommandsSchedule.Read( SuperuserJson.Parse( saved ), Now + 200, dropped );
		Check( failures, "round trip", back.Count == 1 && back.All()[0].Warned == 3 && dropped.Count == 0 );
		var after = SuperuserPlayerCommandsSchedule.Read( SuperuserJson.Parse( saved ), Now + 400 + SuperuserPlayerCommandsSchedule.StaleSeconds + 1, dropped );
		Check( failures, "a long-overdue restart isn't run after the server comes back", after.Count == 0 && dropped.Count == 1 );
		var next = after.Add( SuperuserPlayerCommandsTask.Restart, Now + 900, "", "console", "Console", Now );
		Check( failures, "ids aren't reused after a reload", next.Id == 4 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Schedule: " + what );
	}
}

/// <summary>
/// The server side of the player commands on the host: who may join (lock and whitelist) and the schedule of restarts,
/// map changes and announcements, both kept in the module's files (playercommands.gate, playercommands.schedule) and
/// read at start. Each second the schedule's warnings and due actions run; a due action leaves the saved schedule
/// before it runs, so a restart can't come back and run again.
/// </summary>
public sealed class SuperuserPlayerCommandsServer
{
	public const string GateFile = "playercommands.gate";
	public const string ScheduleFile = "playercommands.schedule";
	public const string BypassPermission = "playercommands.lock.bypass";
	public const string GateMarkTag = "superuser_gate_listening";

	/// <summary>
	/// Why /map, /restart and their scheduled forms refuse: Sandbox removed its map change (Player.ChangeMap), and
	/// scripts can't set the map a reload loads.
	/// </summary>
	public const string NoMapLoads = "Map changes and restarts aren't possible on this Sandbox version.";

	public SuperuserPlayerCommandsGate Gate { get; private set; } = new SuperuserPlayerCommandsGate();
	public SuperuserPlayerCommandsSchedule Schedule { get; private set; } = new SuperuserPlayerCommandsSchedule();
	public SuperuserPlayerCommandsReload Reload { get; private set; } = new SuperuserPlayerCommandsReload();

	/// <summary>Reads the saved gate and schedule; a file that can't be read keeps the defaults and is reported.</summary>
	public void Load( long now )
	{
		Reload.Load( now );
		try
		{
			var gate = Superuser.ModuleRead( GateFile );
			if ( gate is not null ) Gate = SuperuserPlayerCommandsGate.Read( SuperuserJson.Parse( gate ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser player commands: the join lock couldn't be read, the server is open: " + e.Message );
		}

		try
		{
			var saved = Superuser.ModuleRead( ScheduleFile );
			if ( saved is null ) return;
			var dropped = new List<SuperuserPlayerCommandsTask>();
			Schedule = SuperuserPlayerCommandsSchedule.Read( SuperuserJson.Parse( saved ), now, dropped );
			foreach ( var task in dropped )
				Log.Info( $"Superuser player commands: the {task.Describe()} set for {SuperuserUtc.Text( task.At )} was missed while the server was down; it won't run." );
			var cancelled = DropMapLoads();
			if ( dropped.Count > 0 || cancelled > 0 ) SaveSchedule();
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser player commands: the schedule couldn't be read, nothing is scheduled: " + e.Message );
		}
	}

	// Restarts and map changes scheduled before this version can't run (nor be warned about): they leave the schedule
	int DropMapLoads()
	{
		var cancelled = 0;
		foreach ( var task in Schedule.All() )
		{
			if ( task.Kind == SuperuserPlayerCommandsTask.Announce || !Schedule.Remove( task.Id ) ) continue;
			cancelled++;
			Log.Warning( $"Superuser player commands: cancelled the {task.Describe()} set for {SuperuserUtc.Text( task.At )}. {NoMapLoads}" );
		}

		return cancelled;
	}

	/// <summary>Saves who may join; null when saved, else why not.</summary>
	public string SaveGate() => Superuser.ModuleWrite( GateFile, Gate.Write().ToJsonString() );

	/// <summary>Saves the schedule; null when saved, else why not.</summary>
	public string SaveSchedule() => Superuser.ModuleWrite( ScheduleFile, Schedule.Write().ToJsonString() );

	/// <summary>
	/// Why a joining player is turned away (locked or not whitelisted, without the bypass permission), or null. Owners
	/// always get in, so they can come back and unlock.
	/// </summary>
	public string JoinRefusal( Connection client )
	{
		if ( client is null || Gate.Mode == SuperuserPlayerCommandsGate.Open ) return null;
		var id = SuperuserPlayerCommandsBodies.Id( client );
		if ( Reload.IsReturning( id, SuperuserUtc.Seconds( DateTime.UtcNow ) ) ) return null;
		return Gate.Refusal( id, Superuser.Has( client, BypassPermission ) );
	}

	/// <summary>
	/// The first start in a scene (a server start, a restart, a map change): players who connected before the gate was
	/// listening and whom it refuses are sent away. Later starts in the same scene (a module toggle, a script reload) leave
	/// the players who are on alone, as the lock promises. The scene remembers with a small marker object, host-only and
	/// handed to a new host with the scene when the host of a player-hosted game leaves, so a host change isn't a first start.
	/// </summary>
	public void GateFirstPlayers( Scene scene )
	{
		if ( scene is null || scene.FindAllWithTag( GateMarkTag ).Any() ) return;
		var mark = scene.CreateObject( true );
		mark.Name = "Superuser player commands: gate listening";
		mark.NetworkMode = NetworkMode.Never;
		mark.Flags = mark.Flags | GameObjectFlags.NotSaved;
		mark.Tags.Add( GateMarkTag );
		Superuser.Own( mark );
		if ( Gate.Mode == SuperuserPlayerCommandsGate.Open ) return;
		foreach ( var connection in Connection.All.ToList() )
		{
			var refusal = connection.IsHost ? null : JoinRefusal( connection );
			if ( refusal is null ) continue;
			Log.Info( $"Superuser player commands: {connection.DisplayName} got in before the join gate was listening; sending them away: {refusal}" );
			connection.Kick( refusal );
		}
	}

	// A scheduled action runs only while its author (the console always) still holds /schedule and the action's own permission
	static bool MayStillRun( SuperuserPlayerCommandsTask task )
	{
		if ( task.Actor == "console" ) return true;
		return Superuser.HasPlayer( task.Actor, SuperuserPlayerCommandsCatalog.Prefix + "schedule" ) && Superuser.HasPlayer( task.Actor, ActionPermission( task.Kind ) );
	}

	/// <summary>The permission a scheduled action of this kind needs besides playercommands.schedule.</summary>
	public static string ActionPermission( string kind )
		=> SuperuserPlayerCommandsCatalog.Prefix + (kind == SuperuserPlayerCommandsTask.Announce ? "announce" : "map");

	/// <summary>Once a second: a map load that was asked for, warnings before scheduled restarts and map changes, then whatever is due.</summary>
	public void Tick( SuperuserPlayerCommandsNet net )
	{
		if ( Reload.Pending != "" && SuperuserUtc.Seconds( DateTime.UtcNow ) >= Reload.PendingAt )
		{
			Leave( Reload.Pending );
			return;
		}

		if ( Schedule.Count == 0 ) return;
		var now = SuperuserUtc.Seconds( DateTime.UtcNow );
		foreach ( var warning in Schedule.TakeWarnings( now ) ) net.Announce( warning );
		var due = Schedule.TakeDue( now );
		if ( due.Count == 0 ) return;
		var unsaved = SaveSchedule();
		if ( unsaved is not null ) Log.Warning( "Superuser player commands: the schedule couldn't be saved after an action came due; restarts and map changes due now are skipped so they can't run again after the reload: " + unsaved );
		foreach ( var task in due )
		{
			if ( !MayStillRun( task ) )
			{
				Log.Warning( $"Superuser player commands: skipped the {task.Describe()} {task.ActorName} scheduled: they no longer have the permission for it." );
				continue;
			}

			if ( unsaved is not null && task.Kind != SuperuserPlayerCommandsTask.Announce ) continue;
			Log.Info( $"Superuser player commands: running the {task.Describe()} {task.ActorName} scheduled." );
			if ( task.Kind == SuperuserPlayerCommandsTask.Announce ) net.Announce( task.Argument );
			else if ( task.Kind == SuperuserPlayerCommandsTask.Map ) Leave( task.Argument );
			else Leave( CurrentMap() );
		}
	}

	/// <summary>
	/// The map being played (what a restart loads again), or "" when it can't be told: the scene's map instance that
	/// loads the launch map (as Sandbox's saves read it), else any map instance.
	/// </summary>
	public static string CurrentMap()
	{
		if ( Game.ActiveScene is null ) return "";
		MapInstance any = null;
		foreach ( var instance in Game.ActiveScene.GetAllComponents<MapInstance>() )
		{
			if ( instance.UseMapFromLaunch && !string.IsNullOrEmpty( instance.MapName ) ) return instance.MapName;
			if ( any is null ) any = instance;
		}

		return any is null ? "" : any.MapName ?? "";
	}

	// A map load came due (one asked for before this version, or a scheduled restart or map change): it can't happen, so
	// it is dropped and not tried again
	void Leave( string map )
	{
		var unsaved = Reload.Drop();
		var note = unsaved is null ? "" : " (the dropped load couldn't be saved: " + unsaved + ")";
		Log.Warning( $"Superuser player commands: {map} wasn't loaded. {NoMapLoads}{note}" );
	}
}

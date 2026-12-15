/// <summary>
/// The scheduled restarts, map changes and announcements, soonest first, with the warnings players get before a
/// restart or map change (5 min, 1 min, 10 s). Saved as {"next":4,"tasks":[{"id","kind","at","argument","actor",
/// "actorName","warned"}]}; on load, actions more than <see cref="StaleSeconds"/> overdue are dropped, so a server that
/// was down at the time doesn't restart (or change map) the moment it is back.
/// </summary>
public sealed class SuperuserPlayerCommandsSchedule
{
	public const int MaximumTasks = 32;
	public const long StaleSeconds = 300;

	List<SuperuserPlayerCommandsTask> _tasks = new List<SuperuserPlayerCommandsTask>();
	List<long> _warnings = new List<long> { 300, 60, 10 };
	int _next = 1;

	public int Count => _tasks.Count;

	/// <summary>Seconds before a restart or map change when players are warned, largest first (a copy).</summary>
	public List<long> WarningSeconds => _warnings.ToList();

	/// <summary>Every scheduled action, soonest first (a copy).</summary>
	public List<SuperuserPlayerCommandsTask> All() => _tasks.ToList();

	/// <summary>Schedules an action; null when the schedule is full. Warnings already past at <c>now</c> are skipped.</summary>
	public SuperuserPlayerCommandsTask Add( string kind, long at, string argument, string actor, string actorName, long now )
	{
		if ( _tasks.Count >= MaximumTasks ) return null;
		var task = new SuperuserPlayerCommandsTask( _next, kind, at, argument, actor, actorName );
		while ( task.Warned < _warnings.Count && at - now <= _warnings[task.Warned] ) task.Warned++;
		_next++;
		Insert( task );
		return task;
	}

	public SuperuserPlayerCommandsTask Find( int id )
	{
		foreach ( var task in _tasks )
			if ( task.Id == id ) return task;
		return null;
	}

	/// <summary>Puts a removed action back (undoing a removal whose save failed); false when the schedule is full or has it.</summary>
	public bool Put( SuperuserPlayerCommandsTask task )
	{
		if ( task is null || _tasks.Count >= MaximumTasks || Find( task.Id ) is not null ) return false;
		Insert( task );
		return true;
	}

	public bool Remove( int id )
	{
		var task = Find( id );
		if ( task is null ) return false;
		_tasks.Remove( task );
		return true;
	}

	/// <summary>The actions due at <c>now</c>, taken out of the schedule, soonest first.</summary>
	public List<SuperuserPlayerCommandsTask> TakeDue( long now )
	{
		var due = new List<SuperuserPlayerCommandsTask>();
		while ( _tasks.Count > 0 && _tasks[0].At <= now )
		{
			due.Add( _tasks[0] );
			_tasks.RemoveAt( 0 );
		}

		return due;
	}

	/// <summary>The warnings due at <c>now</c> ("The server restarts in 5 min."), each given once; none for actions already due.</summary>
	public List<string> TakeWarnings( long now )
	{
		var lines = new List<string>();
		foreach ( var task in _tasks )
		{
			if ( !task.Warns || task.At <= now || task.Warned >= _warnings.Count || task.At - now > _warnings[task.Warned] ) continue;
			while ( task.Warned < _warnings.Count && task.At - now <= _warnings[task.Warned] ) task.Warned++;
			lines.Add( Warning( task, task.At - now ) );
		}

		return lines;
	}

	/// <summary>What players are told before it: "The server restarts in 1 min." / "The map changes to x in 10 s."</summary>
	public static string Warning( SuperuserPlayerCommandsTask task, long secondsLeft )
	{
		var left = SuperuserPlayerCommandsWhen.Text( secondsLeft );
		return task.Kind == SuperuserPlayerCommandsTask.Restart ? $"The server restarts in {left}." : $"The map changes to {task.Argument} in {left}.";
	}

	public JsonObject Write()
	{
		var tasks = new JsonArray();
		foreach ( var task in _tasks )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( task.Id );
			json["kind"] = JsonValue.Create( task.Kind );
			json["at"] = JsonValue.Create( task.At );
			json["argument"] = JsonValue.Create( task.Argument );
			json["actor"] = JsonValue.Create( task.Actor );
			json["actorName"] = JsonValue.Create( task.ActorName );
			json["warned"] = JsonValue.Create( task.Warned );
			tasks.Add( json );
		}

		var data = new JsonObject();
		data["next"] = JsonValue.Create( _next );
		data["tasks"] = tasks;
		return data;
	}

	/// <summary>Reads a saved schedule (throws on anything malformed); stale actions are left out and added to <c>dropped</c>.</summary>
	public static SuperuserPlayerCommandsSchedule Read( JsonObject data, long now, List<SuperuserPlayerCommandsTask> dropped )
	{
		SuperuserJson.Fields( data, "next,tasks", "schedule" );
		var schedule = new SuperuserPlayerCommandsSchedule();
		var next = SuperuserJson.Long( data, "next", "schedule" );
		if ( next < 1 || next > int.MaxValue ) throw new Exception( "schedule: 'next' is out of range." );
		schedule._next = (int)next;
		var tasks = SuperuserJson.Array( data, "tasks", MaximumTasks, "schedule" );
		for ( var i = 0; i < tasks.Count; i++ )
		{
			var task = ReadTask( SuperuserJson.Item( tasks, i, $"task {i + 1}" ), $"task {i + 1}" );
			if ( task.Id >= schedule._next || schedule.Find( task.Id ) is not null ) throw new Exception( $"task {i + 1}: its id is reused or ahead of 'next'." );
			if ( now - task.At > StaleSeconds ) dropped.Add( task );
			else schedule.Insert( task );
		}

		return schedule;
	}

	static SuperuserPlayerCommandsTask ReadTask( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, "id,kind,at,argument,actor,actorName,warned", where );
		var id = SuperuserJson.Long( json, "id", where );
		var warned = SuperuserJson.Long( json, "warned", where );
		if ( id < 1 || id > int.MaxValue || warned < 0 || warned > 3 ) throw new Exception( where + ": id or warned is out of range." );
		var task = new SuperuserPlayerCommandsTask( (int)id, SuperuserJson.Text( json, "kind", 16, where ), SuperuserJson.Long( json, "at", where ),
			SuperuserJson.Text( json, "argument", SuperuserPlayerCommandsTask.MaximumArgumentLength, where ),
			SuperuserJson.Text( json, "actor", 32, where ), SuperuserJson.Text( json, "actorName", 128, where ) );
		task.Warned = (int)warned;
		return task;
	}

	// Keeps the list soonest first; equal times keep the order they were added in
	void Insert( SuperuserPlayerCommandsTask task )
	{
		var index = _tasks.Count;
		while ( index > 0 && _tasks[index - 1].At > task.At ) index--;
		_tasks.Insert( index, task );
	}
}

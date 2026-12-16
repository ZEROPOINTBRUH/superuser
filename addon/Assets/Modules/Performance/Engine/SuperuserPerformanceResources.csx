/// <summary>Demand-driven scene census. Component groups indicate footprint, not engine profiler timings.</summary>
public sealed class SuperuserPerformanceResources
{
	const int Limit = 32768;
	const int Batch = 192;
	List<Component> _pending;
	int _at;
	double _next;
	string _answer;
	Dictionary<string, string> _prefixes = new Dictionary<string, string>();
	Dictionary<string, string> _names = new Dictionary<string, string>();
	Dictionary<string, int> _counts = new Dictionary<string, int>();
	Dictionary<string, HashSet<Guid>> _objects = new Dictionary<string, HashSet<Guid>>();
	Dictionary<Guid, int> _awake = new Dictionary<Guid, int>();
	HashSet<Guid> _props = new HashSet<Guid>();
	HashSet<Guid> _ragdolls = new HashSet<Guid>();
	HashSet<Guid> _vehicles = new HashSet<Guid>();
	HashSet<string> _scripts = new HashSet<string>();
	int _folder;
	List<string> _files;
	int _file;
	HashSet<Guid> _players = new HashSet<Guid>();
	int _active;
	bool _rescan;

	// A multi-frame census can have visited objects before they were removed. Let it finish, but don't
	// impose another four-second cooldown before a viewer can get a fresh sample.
	public void ObjectsRemoved()
	{
		if ( _pending is not null ) _rescan = true;
		else _next = Math.Min( _next, RealTime.NowDouble );
	}

	public string Read( Scene scene )
	{
		if ( _pending is null && RealTime.NowDouble >= _next )
		{
			// An idle monitor must not export an arbitrarily old census while its first scan runs.
			if ( RealTime.NowDouble > _next + 4.0 ) _answer = null;
			_prefixes.Clear();
			foreach ( var pair in Superuser.SettingValue( "performance.prefixes" ).Split( ',' ) )
			{
				var cut = pair.IndexOf( '=' );
				if ( cut > 0 && cut < pair.Length - 1 ) _prefixes[pair.Substring( 0, cut ).Trim()] = pair.Substring( cut + 1 ).Trim();
			}
			_names.Clear();
			_counts.Clear();
			_objects.Clear();
			_props.Clear();
			_ragdolls.Clear();
			_vehicles.Clear();
			_players.Clear();
			_active = 0;
			_at = 0;
			_pending = scene.GetAllComponents<Component>().Take( Limit + 1 ).ToList();
		}
		return _answer ?? SuperuserPerformanceModule.Page( new JsonArray() );
	}

	public void Step( Scene scene )
	{
		if ( _pending is null ) return;
		if ( _folder < 4 || _files is not null )
		{
			IndexScripts();
			return;
		}
		var end = Math.Min( _at + Batch, Math.Min( _pending.Count, Limit ) );
		while ( _at < end )
		{
			var part = _pending[_at++];
			if ( !part.IsValid() || !part.Active ) continue;
			var go = part.GameObject;
			if ( !go.IsValid() || go.IsDestroyed || (go.Parent is not null && go.Root.IsDestroyed) ) continue;
			_active++;
			var name = part.ToString();
			if ( part is Prop ) _props.Add( go.Id );
			if ( part is ModelPhysics || go.Tags.Has( "ragdoll" ) ) _ragdolls.Add( go.Root.Id );
			if ( part is WheelJoint || name == "Wheel" || go.Tags.Has( "vehicle" ) ) _vehicles.Add( go.Root.Id );
			if ( part is PlayerController ) _players.Add( go.Root.Id );
			if ( !_names.ContainsKey( name ) ) _names[name] = Group( name );
			var group = _names[name];
			if ( group == "" ) continue;
			if ( !_counts.ContainsKey( group ) )
			{
				_counts[group] = 0;
				_objects[group] = new HashSet<Guid>();
			}
			_counts[group]++;
			_objects[group].Add( go.Id );
		}
		if ( end < _pending.Count && end < Limit ) return;
		Finish( scene );
		_pending = null;
		_next = RealTime.NowDouble + (_rescan ? 0.0 : 4.0);
		_rescan = false;
	}

	// The same filenames may be mounted in mixed or lower case. Only count types with actual
	// script sources, not built-in game classes that also use the global namespace.
	void IndexScripts()
	{
		if ( _files is null )
		{
			var path = _folder == 0 ? "code" : _folder == 1 ? "modules" : _folder == 2 ? "scripts" : "";
			_files = FileSystem.Mounted.FindFile( path, "*.csx", path != "" ).Take( 8192 ).ToList();
			_folder++;
			_file = 0;
			return;
		}
		var end = Math.Min( _files.Count, _file + Batch );
		while ( _file < end )
		{
			var path = _files[_file++];
			var start = path.LastIndexOf( '/' ) + 1;
			_scripts.Add( path.Substring( start, path.Length - start - 4 ).ToLowerInvariant() );
		}
		if ( _file == _files.Count ) _files = null;
	}

	// The script API supplies type names, not an owning package or CPU time. Exact overrides take priority.
	string Group( string name )
	{
		if ( string.IsNullOrEmpty( name ) || name.Length > 120 || name.StartsWith( "Sandbox." ) ) return "";
		var match = "";
		foreach ( var prefix in _prefixes.Keys )
			if ( prefix.Length > match.Length && name.StartsWith( prefix ) ) match = prefix;
		if ( match != "" ) return _prefixes[match];
		if ( name.StartsWith( "CAnticheat" ) || name.StartsWith( "Superuser" ) ) return "Superuser";
		var type = name.Substring( name.LastIndexOf( '.' ) + 1 ).ToLowerInvariant();
		if ( !_scripts.Contains( type ) || Game.TypeLibrary.GetType( name ) is null ) return "";
		var dot = name.IndexOf( '.' );
		if ( dot > 0 ) return name.Substring( 0, dot );
		for ( int i = 1; i < name.Length; i++ )
			if ( name[i] >= 'A' && name[i] <= 'Z' && name[i-1] >= 'a' && name[i-1] <= 'z' ) return name.Substring( 0, i );
		return name;
	}

	void Finish( Scene scene )
	{
		_awake.Clear();
		foreach ( var body in scene.PhysicsWorld.Bodies )
		{
			if ( !body.Enabled || !body.MotionEnabled || body.Sleeping ) continue;
			var go = body.GameObject;
			if ( !go.IsValid() || go.IsDestroyed || (go.Parent is not null && go.Root.IsDestroyed) ) continue;
			var id = go.Id;
			_awake[id] = _awake.ContainsKey( id ) ? _awake[id] + 1 : 1;
		}
		var groups = _counts.Keys.ToList();
		groups.Sort( ( a, b ) => _counts[a] == _counts[b] ? string.CompareOrdinal( a, b ) : _counts[b] - _counts[a] );
		var items = new JsonArray();
		for ( int i = 0; i < groups.Count && i < 20; i++ )
		{
			var name = groups[i];
			var awake = 0;
			foreach ( var id in _objects[name] ) if ( _awake.ContainsKey( id ) ) awake += _awake[id];
			var row = new JsonObject();
			row["group"] = JsonValue.Create( name );
			row["components"] = JsonValue.Create( _counts[name] );
			row["objects"] = JsonValue.Create( _objects[name].Count );
			row["awake"] = JsonValue.Create( awake );
			items.Add( row );
		}
		var result = new JsonObject();
		result["groups"] = items;
		result["components"] = JsonValue.Create( _active );
		result["partial"] = JsonValue.Create( _pending.Count > Limit );
		result["props"] = JsonValue.Create( _props.Count );
		result["ragdolls"] = JsonValue.Create( _ragdolls.Count );
		result["vehicles"] = JsonValue.Create( _vehicles.Count );
		result["players"] = JsonValue.Create( _players.Count );
		_answer = SuperuserPerformanceModule.One( result );
	}
}

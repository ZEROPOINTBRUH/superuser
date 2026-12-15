/// <summary>
/// Modules' own files (Superuser.ModuleRead/ModuleWrite): "&lt;module id&gt;.&lt;name&gt;" is kept as A/B copies
/// superuser/modules/&lt;id&gt;/&lt;name&gt;.a.json and .b.json in the "moduledata" envelope (schema, generation,
/// {"value":…the module's JSON object…}). A write goes to the journal first (see <see cref="SuperuserModuleChanges.Data"/>),
/// then over the older copy, read back before it counts. One that reaches the journal but not its copies waits
/// (<see cref="Defer"/>) and is tried again with the other saves (<see cref="Retry"/>), reads seeing it meanwhile.
/// Bounded: <see cref="MaximumLength"/> characters a file, <see cref="MaximumFiles"/> files a module, at most
/// <see cref="MaximumOpen"/> files open and <see cref="MaximumWaiting"/> waiting.
/// </summary>
public sealed class SuperuserModuleData
{
	public const string Kind = "moduledata";
	public const int Schema = 1;
	public const int MaximumLength = 524288;
	public const int MaximumFiles = 256;
	public const int MaximumOpen = 64;
	public const int MaximumWaiting = 16;
	const string Reserved = "settings";

	Dictionary<string, SuperuserDocumentFile> _open = new Dictionary<string, SuperuserDocumentFile>();
	List<string> _waitingModules = new List<string>();
	List<string> _waitingNames = new List<string>();
	List<string> _waitingJson = new List<string>();
	List<long> _waitingGenerations = new List<long>();

	List<string> _warnings = new List<string>();
	SuperuserStore _store;
	long _now;

	/// <summary>The store and time for <see cref="WriteProblem"/> (set by the data at every load and save step).</summary>
	public void Attach( SuperuserStore store, long now )
	{
		_store = store;
		_now = now;
	}

	/// <summary>
	/// Why a write of this file can never land: a copy from a newer Superuser, which must not be overwritten (a damaged
	/// file is replaced: its copies are kept in superuser/damaged/). Null when it can be written.
	/// </summary>
	public string WriteProblem( string module, string name )
	{
		if ( _store is null || NameProblem( module, name ) is not null ) return null;
		var file = File( _store, module, name, _now );
		return file.IsNewer ? $"Superuser won't write {module}.{name} ({file.Error})" : null;
	}

	/// <summary>Whether a journaled write still waits to reach its copies.</summary>
	public bool IsDirty => _waitingNames.Count > 0;

	/// <summary>Whether a file fell back to its other copy (or found none) since <see cref="TakeWarnings"/>.</summary>
	public bool HasWarnings
	{
		get
		{
			if ( _warnings.Count > 0 ) return true;
			foreach ( var file in _open.Values )
				if ( file.HasWarnings ) return true;
			return false;
		}
	}

	/// <summary>What fell back since the last call, for a staff notice. (Module files have no daily backups: a damaged copy falls back to the other one.)</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		foreach ( var file in _open.Values ) warnings.AddRange( file.TakeWarnings() );
		return warnings;
	}

	/// <summary>Why "&lt;module&gt;.&lt;name&gt;" can't name a module file, or null.</summary>
	public static string NameProblem( string module, string name )
	{
		if ( !SuperuserKey.IsValid( module ) || !SuperuserKey.IsValid( name ) )
			return $"'{module}.{name}' must be a lowercase key: <module id>.<file name>.";
		return name == Reserved ? $"'{module}.{Reserved}' is where the module's settings are kept; pick another name." : null;
	}

	/// <summary>Splits "canticheat.flags" into the module id and the file name; null when it has no dot.</summary>
	public static List<string> Split( string fullName )
	{
		var dot = (fullName ?? "").IndexOf( '.' );
		if ( dot <= 0 || dot == fullName.Length - 1 ) return null;
		return new List<string> { fullName.Substring( 0, dot ), fullName.Substring( dot + 1 ) };
	}

	/// <summary>The data path base of a module file: superuser/modules/canticheat/flags.</summary>
	public static string BasePath( string module, string name ) => $"{SuperuserSettingsFiles.Folder}/{module}/{name}";

	/// <summary>The module's JSON, or null when nothing was written. Throws in plain words when no good copy is left.</summary>
	public string Read( SuperuserStore store, string module, string name, long now )
	{
		var waiting = Waiting( module, name );
		if ( waiting >= 0 ) return _waitingJson[waiting];
		var file = File( store, module, name, now );
		if ( file.Text is null )
		{
			if ( file.Error is not null ) throw new Exception( $"{module}.{name} can't be read: {file.Error}" );
			return null;
		}

		var read = SuperuserDocumentFormat.Read( file.Text, Kind, Schema );
		if ( read.Document is null ) throw new Exception( $"{module}.{name} can't be read: {read.Error}" );
		return SuperuserJson.Object( read.Document.Data, "value", $"{module}.{name}" ).ToJsonString();
	}

	/// <summary>
	/// Why <c>json</c> can't be written to this file now (malformed, too large, too many files, an unwritable copy),
	/// or null.
	/// </summary>
	public string Check( SuperuserStore store, string module, string name, string json, long now )
	{
		var problem = NameProblem( module, name );
		if ( problem is not null ) return problem;
		if ( json is not null )
		{
			if ( json.Length > MaximumLength ) return $"{module}.{name} would be {json.Length} characters; a module file holds at most {MaximumLength}.";
			try
			{
				SuperuserJson.Parse( json );
			}
			catch ( Exception e )
			{
				return $"{module}.{name} must be a JSON object: {e.Message}";
			}
		}

		var file = File( store, module, name, now );
		if ( file.IsNewer ) return $"Superuser won't write {module}.{name} ({file.Error})";
		if ( json is not null && file.Text is null && Names( store, module ).Count >= MaximumFiles )
			return $"{module} already keeps {MaximumFiles} files; delete some first.";
		if ( Waiting( module, name ) < 0 && _waitingNames.Count >= MaximumWaiting )
			return $"{MaximumWaiting} module files are still waiting to be saved; try again in a moment.";
		return null;
	}

	/// <summary>A write the journal holds that couldn't reach its copies: kept (replacing an older one of the file) and tried again by <see cref="Retry"/>.</summary>
	public void Defer( string module, string name, string json, long generation )
	{
		var index = Waiting( module, name );
		if ( index >= 0 ) Forget( index );
		_waitingModules.Add( module );
		_waitingNames.Add( name );
		_waitingJson.Add( json );
		_waitingGenerations.Add( generation );
	}

	/// <summary>Tries the waiting writes again. Null when none is left, else the first problem (those keep waiting).</summary>
	public string Retry( SuperuserStore store, long now )
	{
		string failed = null;
		for ( var i = _waitingNames.Count - 1; i >= 0; i-- )
		{
			var problem = Apply( store, _waitingModules[i], _waitingNames[i], _waitingJson[i], _waitingGenerations[i], now );
			if ( problem is null ) Forget( i );
			else if ( WriteProblem( _waitingModules[i], _waitingNames[i] ) is not null )
			{
				_warnings.Add( $"A waiting write of {_waitingModules[i]}.{_waitingNames[i]} was dropped: {problem}" );
				Forget( i );
			}
			else failed ??= $"Couldn't save {_waitingModules[i]}.{_waitingNames[i]}: {problem}";
		}

		return failed;
	}

	/// <summary>The file was written: a write of it still waiting is older, so it goes.</summary>
	public void Settled( string module, string name )
	{
		var index = Waiting( module, name );
		if ( index >= 0 ) Forget( index );
	}

	int Waiting( string module, string name )
	{
		for ( var i = 0; i < _waitingNames.Count; i++ )
			if ( _waitingNames[i] == name && _waitingModules[i] == module ) return i;
		return -1;
	}

	void Forget( int index )
	{
		_waitingModules.RemoveAt( index );
		_waitingNames.RemoveAt( index );
		_waitingJson.RemoveAt( index );
		_waitingGenerations.RemoveAt( index );
	}

	/// <summary>The generation the next write of this file gets.</summary>
	public long NextGeneration( SuperuserStore store, string module, string name, long now ) => File( store, module, name, now ).NextGeneration;

	/// <summary>
	/// Writes <c>json</c> (or deletes the file, when null) over the older copy. Every write is applied, in the order
	/// written: at startup the journal replays its writes in order, so the newest lands last. <c>generation</c> is the
	/// one the write was journaled with (kept for the record). Null when done, else why.
	/// </summary>
	public string Apply( SuperuserStore store, string module, string name, string json, long generation, long now )
	{
		var file = File( store, module, name, now );
		if ( file.IsNewer ) return $"Superuser won't write {module}.{name} ({file.Error})";
		if ( json is null || !file.CanWrite )
		{
			// A file with no good copy starts again (its damaged copies were kept when it was opened)
			var deleted = Delete( store, module, name, file );
			if ( deleted is not null || json is null ) return deleted;
			file = File( store, module, name, now );
		}

		try
		{
			var data = new JsonObject();
			data["value"] = SuperuserJson.Parse( json );
			return file.Save( store, data );
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>The module's file names, sorted (without the module id), at most <see cref="SuperuserBackups.MaximumListed"/>.</summary>
	public List<string> Names( SuperuserStore store, string module )
	{
		var names = new List<string>();
		var files = store.Files( $"{SuperuserSettingsFiles.Folder}/{module}" );
		for ( var i = 0; i < files.Count && names.Count < SuperuserBackups.MaximumListed; i++ )
		{
			var file = files[i];
			if ( !file.EndsWith( ".a.json" ) && !file.EndsWith( ".b.json" ) ) continue;
			var name = file.Substring( 0, file.Length - 7 );
			if ( name != Reserved && SuperuserKey.IsValid( name ) && !names.Contains( name ) ) names.Add( name );
		}

		names.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return names;
	}

	string Delete( SuperuserStore store, string module, string name, SuperuserDocumentFile file )
	{
		_warnings.AddRange( file.TakeWarnings() );
		_open.Remove( BasePath( module, name ) );
		var a = store.Delete( file.PathOf( SuperuserDocumentCopies.CopyA ) );
		var b = store.Delete( file.PathOf( SuperuserDocumentCopies.CopyB ) );
		return a && b ? null : $"{module}.{name} couldn't be deleted.";
	}

	SuperuserDocumentFile File( SuperuserStore store, string module, string name, long now )
	{
		var path = BasePath( module, name );
		if ( _open.ContainsKey( path ) ) return _open[path];
		if ( _open.Count >= MaximumOpen )
		{
			foreach ( var open in _open.Values ) _warnings.AddRange( open.TakeWarnings() );
			_open.Clear();
		}
		var file = new SuperuserDocumentFile( Kind, Schema, path );
		file.Open( store, now );
		_open[path] = file;
		return file;
	}
}

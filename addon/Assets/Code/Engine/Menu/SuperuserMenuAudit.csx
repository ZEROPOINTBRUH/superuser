/// <summary>
/// The audit log as the menu's Logs section reads it, on the host: the latest entries kept in memory (loaded from the
/// day files across frames at start, then kept current as entries are written), answered a filtered page at a time
/// (all entries for admin.audit.read, else only the asker's own). How many days are kept is the owners'
/// audit.retention_days setting (the host deletes older day files; kept entries older than it go here too). Owners
/// export a range of days to superuser/exports/, a part a frame.
/// </summary>
public sealed class SuperuserMenuAudit
{
	const int KeptEntries = 5000;
	const int MaximumParts = 2000;
	const float SweepSeconds = 600f;
	const string Folder = "superuser/audit";
	const string ExportFolder = "superuser/exports";

	List<SuperuserAuditEntry> _entries = new List<SuperuserAuditEntry>();
	HashSet<string> _keys = new HashSet<string>();
	HashSet<string> _outcomes = new HashSet<string>();
	List<string> _parts;
	int _next;
	SuperuserDocumentFile _file;
	SuperuserAuditReader _reader;
	SuperuserDocumentFile _settingsFile = SuperuserDocumentFile.OfKind( "logs", 1 );
	bool _settingsLoaded;
	List<string> _exportParts;
	int _exported;
	string _exportFolder = "";
	Connection _exportFor;
	float _sweptAt = -1000f;
	long _bytes;
	bool _daily;
	string _dayText;
	int _end;
	bool _damaged;
	public bool Exporting => _exportParts is not null;

	public void Converted( SuperuserHostState state )
	{
		_daily = true;
		List( state.Store );
		_next = _parts.Count;
	}

	public string LastExport { get; private set; } = "";

	/// <summary>Whether the kept entries are still loading from disk.</summary>
	public bool IsLoading => _parts is null || _next < _parts.Count || _reader is not null || _dayText is not null;

	public void Update( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu )
	{
		if ( !state.IsReady ) return;
		if ( !_settingsLoaded ) LoadSettings( state );
		if ( IsLoading )
		{
			if ( LoadStep( state, host ) ) menu.Bump( "audit" );
			return;
		}

		if ( _exportParts is not null ) ExportStep( state, host, menu );
		else if ( RealTime.Now - _sweptAt >= SweepSeconds )
		{
			_sweptAt = RealTime.Now;
			Sweep( state, menu );
		}
	}

	/// <summary>An entry was written: kept at the front (an outcome hides its intent).</summary>
	public void Audited( SuperuserAuditEntry entry )
	{
		if ( entry is null || !Keep( entry ) ) return;
		_entries.Insert( 0, entry );
		Trim();
	}

	bool Keep( SuperuserAuditEntry entry )
	{
		var outcome = entry.Stage == SuperuserAuditStage.Outcome;
		if ( !_keys.Add( entry.Id + (outcome ? "|o" : "|i") ) ) return false;
		if ( outcome ) _outcomes.Add( entry.Id );
		return true;
	}

	void Trim()
	{
		while ( _entries.Count > KeptEntries )
		{
			var last = _entries[_entries.Count - 1];
			_entries.RemoveAt( _entries.Count - 1 );
			var outcome = last.Stage == SuperuserAuditStage.Outcome;
			_keys.Remove( last.Id + (outcome ? "|o" : "|i") );
			if ( outcome ) _outcomes.Remove( last.Id );
		}
	}

	// ---- Loading, newest part first, one reader step a frame

	bool LoadStep( SuperuserHostState state, SuperuserHost host )
	{
		if ( _parts is null )
		{
			_daily = state.Storage.Buffered is not null;
			List( state.Store );
			_next = 0;
			return false;
		}

		if ( _daily ) return ReadDay( state, host );
		if ( _reader is null )
		{
			if ( _entries.Count >= KeptEntries ) _next = _parts.Count;
			if ( _next >= _parts.Count ) return true;
			var path = _parts[_next++];
			_file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, path );
			_file.Open( state.Store, SuperuserHostState.Now() );
			foreach ( var warning in _file.TakeWarnings() ) state.NotifyStaff( host, warning );
			if ( _file.Error is not null ) state.NotifyStaff( host, $"An audit log file couldn't be read: {_file.Error}" );
			if ( _file.Document is not null ) _reader = new SuperuserAuditReader( _file.Document.Data, Day( path ) );
			return false;
		}

		if ( !_reader.Step() ) return false;
		if ( _reader.Error is not null ) state.NotifyStaff( host, $"An audit log file couldn't be read: {_reader.Error}" );
		else if ( _reader.Skipped > 0 ) state.NotifyStaff( host, $"{_reader.Skipped} damaged entries of the {Day( _file.PathOf( SuperuserDocumentCopies.CopyA ) )} audit log were left out: {string.Join( " ", _reader.Problems )}" );
		var entries = _reader.Error is null ? _reader.Entries : new List<SuperuserAuditEntry>();
		_reader = null;
		// Older than everything kept: appended, the file's newest first
		for ( var i = entries.Count - 1; i >= 0 && _entries.Count < KeptEntries; i-- )
			if ( Keep( entries[i] ) ) _entries.Add( entries[i] );
		return !IsLoading;
	}

	// Parse newest first, one bounded batch per frame. A malformed line never hides the rest of the day.
	bool ReadDay( SuperuserHostState state, SuperuserHost host )
	{
		if ( _dayText is null )
		{
			if ( _next >= _parts.Count ) return true;
			_dayText = state.Store.Read( _parts[_next++] ) ?? "";
			_end = _dayText.Length;
			_damaged = false;
		}
		var path = _parts[_next - 1];
		var day = Day( path );
		for ( var i = 0; i < 64 && _end > 0 && _entries.Count < KeptEntries; i++ )
		{
			var start = _dayText.LastIndexOf( '\n', _end - 1 ) + 1;
			var length = _end - start;
			_end = start - 1;
			if ( length == 0 ) continue;
			try
			{
				var entry = SuperuserAuditFormat.ReadEntry( SuperuserJson.Parse( _dayText.Substring( start, length ) ), path );
				if ( SuperuserUtc.Day( entry.Time ) != day ) throw new Exception( "Entry on the wrong day." );
				if ( Keep( entry ) ) _entries.Add( entry );
			}
			catch ( Exception e )
			{
				if ( _damaged ) continue;
				_damaged = true;
				var failed = state.Store.Write( path + ".corrupt", _dayText );
				state.NotifyStaff( host, $"Damaged log entries in {path} were skipped: {e.Message} {failed}" );
			}
		}
		if ( _entries.Count >= KeptEntries ) _next = _parts.Count;
		if ( _end <= 0 || _entries.Count >= KeptEntries ) _dayText = null;
		return !IsLoading;
	}

	void List( SuperuserStore store )
	{
		_parts = Parts( store );
		_bytes = 0;
		foreach ( var part in _parts ) _bytes += _daily ? store.Size( part ) : store.Size( part + ".a.json" ) + store.Size( part + ".b.json" );
	}

	// Every day part's base path (superuser/audit/2026-12-05.1), newest first
	List<string> Parts( SuperuserStore store )
	{
		if ( _daily ) return SuperuserDailyLog.Parts( store );
		var bases = new List<string>();
		var seen = new HashSet<string>();
		var files = store.Files( Folder );
		for ( var i = 0; i < files.Count && i < SuperuserDayParts.MaximumListed; i++ )
		{
			var name = files[i];
			if ( !name.EndsWith( ".a.json" ) && !name.EndsWith( ".b.json" ) ) continue;
			var path = Folder + "/" + name.Substring( 0, name.Length - ".a.json".Length );
			if ( seen.Add( path ) ) bases.Add( path );
		}

		bases.Sort( ( a, b ) => Compare( b, a ) );
		if ( bases.Count > MaximumParts ) bases.RemoveRange( MaximumParts, bases.Count - MaximumParts );
		return bases;
	}

	// By day, then by part number (2026-12-05 < 2026-12-05.2 < 2026-12-05.10)
	public static int Compare( string a, string b )
	{
		var day = string.CompareOrdinal( Day( a ), Day( b ) );
		return day != 0 ? day : Part( a ).CompareTo( Part( b ) );
	}

	static string Day( string path )
	{
		var name = path.Substring( path.LastIndexOf( '/' ) + 1 );
		return name.Length >= 10 ? name.Substring( 0, 10 ) : name;
	}

	static int Part( string path )
	{
		var name = path.Substring( path.LastIndexOf( '/' ) + 1 );
		if ( name.Length <= 11 ) return 0;
		var part = 0;
		for ( var i = 11; i < name.Length && i < 14; i++ ) part = part * 10 + (name[i] - '0');
		return part;
	}

	// ---- Pages

	/// <summary>One page of the audit log for <paramref name="actor"/>, newest first: {"ok","count","pages","items"}.</summary>
	public JsonObject Answer( SuperuserHostState state, string actor, SuperuserMenuRequest request )
	{
		if ( request.List != "audit" ) return Activity( request );
		var all = state.Has( actor, SuperuserPermissions.AuditRead );
		var matches = new List<SuperuserAuditEntry>();
		foreach ( var entry in _entries )
		{
			if ( entry.Stage == SuperuserAuditStage.Intent && _outcomes.Contains( entry.Id ) ) continue;
			if ( !all && entry.Actor != actor ) continue;
			if ( Matches( state, entry, request ) ) matches.Add( entry );
		}

		var items = new JsonArray();
		var first = SuperuserMenuJson.First( matches.Count, request.Page );
		for ( var i = first; i < matches.Count && i < first + SuperuserMenuHost.PageSize; i++ ) items.Add( Entry( state, matches[i] ) );
		var answer = SuperuserMenuJson.Page( items, matches.Count );
		answer["loading"] = JsonValue.Create( IsLoading );
		return answer;
	}

	static JsonObject Activity( SuperuserMenuRequest request )
	{
		var lines = SuperuserActivityLog.Lines( request.List );
		var items = new JsonArray();
		var first = SuperuserMenuJson.First( lines.Count, request.Page );
		for ( var i = lines.Count - 1 - first; i >= 0 && items.Count < SuperuserMenuHost.PageSize; i-- )
		{
			var json = new JsonObject();
			json["text"] = JsonValue.Create( lines[i] );
			items.Add( json );
		}
		return SuperuserMenuJson.Page( items, lines.Count );
	}

	static bool Matches( SuperuserHostState state, SuperuserAuditEntry entry, SuperuserMenuRequest request )
	{
		if ( request.Command != "" && entry.Command != request.Command ) return false;
		if ( request.Outcome != "" && Group( entry.Stage == SuperuserAuditStage.Intent ? "" : entry.Outcome ) != request.Outcome ) return false;
		if ( request.Actor != "" && !SuperuserMenuJson.Matches( request.Actor, entry.ActorName, entry.Actor ) ) return false;
		if ( request.Target == "" ) return true;
		foreach ( var target in entry.Targets )
			if ( SuperuserMenuJson.Matches( request.Target, SuperuserMenuJson.Name( state, target ), target ) ) return true;
		return false;
	}

	// The Logs section's outcome filters
	static string Group( string outcome )
	{
		switch ( outcome )
		{
			case "success": return "success";
			case "nochange": return "nochange";
			case "failed":
			case "storage": return "failed";
			case "": return "unknown";
		}

		return "refused";
	}

	static JsonObject Entry( SuperuserHostState state, SuperuserAuditEntry entry )
	{
		var targets = entry.Targets;
		var target = targets.Count > 0 ? targets[0] : "";
		var json = new JsonObject();
		json["id"] = JsonValue.Create( entry.Id );
		json["at"] = JsonValue.Create( SuperuserMenuJson.Ticks( entry.Time ) );
		json["actorSteamId"] = JsonValue.Create( entry.Actor == SuperuserRankResolver.Console ? "" : entry.Actor );
		json["actorName"] = JsonValue.Create( entry.ActorName );
		json["targetSteamId"] = JsonValue.Create( target );
		json["targetName"] = JsonValue.Create( target == "" ? "" : SuperuserMenuJson.Name( state, target ) );
		json["command"] = JsonValue.Create( entry.Command );
		json["text"] = JsonValue.Create( entry.Arguments );
		json["outcome"] = JsonValue.Create( entry.Stage == SuperuserAuditStage.Intent ? "" : entry.Outcome );
		json["message"] = JsonValue.Create( entry.Message );
		return json;
	}

	/// <summary>What owners see of the audit log's storage.</summary>
	public JsonObject Store( SuperuserHostState state )
	{
		var json = new JsonObject();
		json["retention"] = JsonValue.Create( RetentionDays( state ) );
		json["minimum"] = JsonValue.Create( SuperuserAuditFormat.MinimumKeptDays );
		json["maximum"] = JsonValue.Create( SuperuserAuditFormat.MaximumKeptDays );
		json["oldest"] = JsonValue.Create( _parts is null || _parts.Count == 0 ? 0 : SuperuserMenuJson.Ticks( DaySeconds( Day( _parts[_parts.Count - 1] ) ) ) );
		json["bytes"] = JsonValue.Create( _bytes );
		json["lastExport"] = JsonValue.Create( LastExport );
		return json;
	}

	// The start of a day file's UTC day; 0 for a name that isn't a date
	static long DaySeconds( string day )
	{
		var parts = day.Split( '-' );
		if ( parts.Length != 3 || parts[0].Length != 4 || parts[1].Length != 2 || parts[2].Length != 2 ) return 0;
		var numbers = new List<int>();
		foreach ( var part in parts )
		{
			var number = 0;
			foreach ( var character in part )
			{
				if ( character < '0' || character > '9' ) return 0;
				number = number * 10 + (character - '0');
			}

			numbers.Add( number );
		}

		if ( numbers[1] < 1 || numbers[1] > 12 || numbers[2] < 1 || numbers[2] > DateTime.DaysInMonth( numbers[0], numbers[1] ) ) return 0;
		return SuperuserUtc.Seconds( new DateTime( numbers[0], numbers[1], numbers[2], 0, 0, 0, DateTimeKind.Utc ) );
	}

	// ---- Retention and export (owners; the commands check that)

	// Days kept: the owners' audit.retention_days setting (the host's own cleanup deletes the older day files)
	static int RetentionDays( SuperuserHostState state )
	{
		var days = state.Settings.Registry.Number( SuperuserCoreSettings.AuditRetention );
		if ( double.IsNaN( days ) ) return SuperuserAuditFormat.KeptDays;
		return (int)Math.Clamp( days, SuperuserAuditFormat.MinimumKeptDays, SuperuserAuditFormat.MaximumKeptDays );
	}

	void LoadSettings( SuperuserHostState state )
	{
		_settingsLoaded = true;
		_settingsFile.Open( state.Store, SuperuserHostState.Now() );
		var document = _settingsFile.Document;
		if ( document is null ) return;
		try
		{
			SuperuserJson.Fields( document.Data, "lastExport", "logs" );
			LastExport = SuperuserJson.Text( document.Data, "lastExport", 256, "logs" );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: the audit export record couldn't be read: " + e.Message );
		}
	}

	string SaveSettings( SuperuserHostState state, string lastExport )
	{
		var data = new JsonObject();
		data["lastExport"] = JsonValue.Create( lastExport );
		return _settingsFile.Save( state.Store, data );
	}

	// Entries kept in memory older than the retention go (the host's cleanup deletes the files), and the files are
	// listed again (after loading), so Logs and its storage facts follow what is on disk
	void Sweep( SuperuserHostState state, SuperuserMenuHost menu )
	{
		var forgot = Forget( SuperuserHostState.Now() - (long)RetentionDays( state ) * 86400 );
		var parts = _parts.Count;
		var bytes = _bytes;
		List( state.Store );
		_next = _parts.Count;
		if ( forgot || parts != _parts.Count || bytes != _bytes ) menu.Changed();
	}

	// Kept entries older than the retention go too, so Logs never shows what the files no longer hold
	bool Forget( long cutoff )
	{
		var any = false;
		for ( var i = _entries.Count - 1; i >= 0; i-- )
		{
			var entry = _entries[i];
			if ( entry.Time >= cutoff ) continue;
			_entries.RemoveAt( i );
			var outcome = entry.Stage == SuperuserAuditStage.Outcome;
			_keys.Remove( entry.Id + (outcome ? "|o" : "|i") );
			if ( outcome ) _outcomes.Remove( entry.Id );
			any = true;
		}

		return any;
	}

	/// <summary>Starts writing the audit of <paramref name="range"/> (24h, 7d, 30d, all) to a new folder under superuser/exports/, a part a frame.</summary>
	public SuperuserCommandResult Export( SuperuserHostState state, Connection caller, string range )
	{
		if ( _exportParts is not null ) return SuperuserCommandResult.Refused( "conflict", "An export is already being written; try again when it's done." );
		var days = range == "24h" ? 1 : range == "7d" ? 7 : range == "30d" ? 30 : range == "all" ? SuperuserAuditFormat.MaximumKeptDays : 0;
		if ( days == 0 ) return SuperuserCommandResult.Refused( "invalid", "Export 24h, 7d, 30d or all." );
		if ( _daily )
		{
			var failed = state.Storage.Buffered.Logs.Flush();
			if ( failed is not null ) return SuperuserCommandResult.Refused( "storage", failed );
		}
		var now = SuperuserHostState.Now();
		var from = SuperuserUtc.Day( now - (long)(days - 1) * 86400 );
		var parts = new List<string>();
		foreach ( var part in Parts( state.Store ) )
			if ( string.CompareOrdinal( Day( part ), from ) >= 0 ) parts.Add( part );
		if ( parts.Count == 0 ) return SuperuserCommandResult.Refused( "nochange", "There is no audit in that range." );
		_exportParts = parts;
		_exported = 0;
		_exportFolder = $"{ExportFolder}/audit-{SuperuserUtc.Day( now )}-{now % 86400}";
		_exportFor = caller;
		return SuperuserCommandResult.Success( $"Exporting {parts.Count} audit file(s) to {_exportFolder}; you'll get a line here when it's written." );
	}

	// One part a frame: its good copy's text, as it is on disk
	void ExportStep( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu )
	{
		if ( _exported < _exportParts.Count )
		{
			var path = _exportParts[_exported++];
			if ( path.EndsWith( ".ndjson" ) )
			{
				var text = state.Store.Read( path );
				var error = string.IsNullOrEmpty( text ) ? "it couldn't be read" : state.Store.Write( _exportFolder + "/" + path.Substring( path.LastIndexOf( '/' ) + 1 ), text );
				if ( error is not null ) Finish( state, host, menu, $"The export stopped at {path}: {error}" );
				return;
			}
			var file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, path );
			file.Open( state.Store, SuperuserHostState.Now() );
			var failed = file.Text is null ? "it couldn't be read" : state.Store.Write( _exportFolder + "/" + path.Substring( path.LastIndexOf( '/' ) + 1 ) + ".json", file.Text );
			if ( failed is null ) return;
			Finish( state, host, menu, $"The export stopped at {path}: {failed}" );
			return;
		}

		var unsaved = SaveSettings( state, _exportFolder );
		if ( unsaved is null ) LastExport = _exportFolder;
		Finish( state, host, menu, $"Exported {_exportParts.Count} audit file(s) to {_exportFolder}." );
	}

	void Finish( SuperuserHostState state, SuperuserHost host, SuperuserMenuHost menu, string text )
	{
		Log.Info( "Superuser: " + text );
		state.Notify( host, _exportFor, text );
		_exportParts = null;
		_exportFor = null;
		menu.Changed();
	}
}

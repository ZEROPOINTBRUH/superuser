/// <summary>
/// The write-ahead journal: before a command changes anything, one small file under superuser/journal/ holds its
/// audit intent and the change (<see cref="Commit"/>), written and read back; only then is the change applied and
/// answered. A command whose effects are a module's own writes its intent alone first (<see cref="WriteIntent"/>); the
/// outcome follows as another file (<see cref="End"/>). At startup every file newer than the drained mark is replayed in
/// order into the data just loaded (<see cref="Replay"/>): a change already there changes nothing. A file whose change
/// can't be applied to data Superuser can save (or that a newer Superuser wrote) is kept on disk, untouched, and tried
/// again at every start. Files are deleted once every change is saved in the documents (<see cref="Drain"/>, called
/// while nothing is unsaved), after the mark (superuser/journal-mark.a.json, .b.json) records the highest one drained,
/// so a file that couldn't be deleted is never replayed over later changes. The mark also records the highest file
/// whose audit entries are saved (<see cref="Audited"/>), so a replay doesn't log them twice. Bounded: past
/// <see cref="MaximumFiles"/> waiting files new changes are refused until saves catch up.
/// </summary>
public sealed class SuperuserJournal
{
	public const string Kind = "journal";
	public const int Schema = 1;
	public const string Folder = "superuser/journal";
	public const string MarkKind = "journal-mark";
	public const int MarkSchema = 1;
	public const int MaximumFiles = 256;
	public const int MaximumChanges = 8;

	/// <summary>Folder entries looked at when opening; past this the journal refuses changes and tells staff.</summary>
	public const int MaximumListed = 4096;

	/// <summary>Files replayed at one start; past this none is replayed (all are kept) and staff are told.</summary>
	public const int MaximumReplay = 1024;

	const int DeletesPerCall = 32;
	const int ReplaysPerCall = 16;
	const int MaximumMarkRejects = 4;

	/// <summary>Seconds between attempts to save the mark after one failed.</summary>
	public const long MarkRetrySeconds = 5;

	/// <summary>Where files whose change was refused are set aside for staff.</summary>
	public const string SetAsideFolder = "superuser/damaged/journal";

	SuperuserDocumentFile _mark = SuperuserDocumentFile.OfKind( MarkKind, MarkSchema );
	long _drained;
	long _audited;
	long _written;
	bool _markBroken;
	bool _markFailed;
	long _markRetryAt;
	HashSet<long> _keptMarked = new HashSet<long>();
	bool _overflow;
	bool _frozen;
	long _sequence = 1;
	List<string> _waiting = new List<string>();
	List<string> _leftovers = new List<string>();
	List<long> _kept = new List<long>();
	List<string> _replay = new List<string>();
	int _replayed;
	List<string> _warnings = new List<string>();
	SuperuserAuditEntry _intent;
	bool _intentWritten;
	int _writes;
	bool _full;
	bool _writeProblem;

	/// <summary>Files written or replayed whose changes aren't known to be saved yet, and old files still to delete.</summary>
	public int Waiting => _waiting.Count + _leftovers.Count;

	/// <summary>Files whose changes aren't saved yet (drained leftovers not counted): what the cap on new changes counts.</summary>
	public int Live => _waiting.Count;

	/// <summary>Files kept on disk because their data can't be saved now (or a newer Superuser wrote them): tried at every start.</summary>
	public int Kept => _kept.Count;

	public bool CanConvert => !_overflow && !_frozen && !_markBroken && Kept == 0;

	/// <summary>Changes replayed from the journal at startup (those already saved included: replaying them changed nothing).</summary>
	public int Recovered { get; private set; }

	public bool HasWarnings => _warnings.Count > 0 || _mark.HasWarnings;

	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		warnings.AddRange( _mark.TakeWarnings() );
		return warnings;
	}

	/// <summary>Reads the mark and finds the files a previous run left; call <see cref="Replay"/> until it returns true.</summary>
	public void Open( SuperuserStore store, long now )
	{
		OpenMark( store, now );
		_replay = new List<string>();
		_replayed = 0;
		_waiting = new List<string>();
		_leftovers = new List<string>();
		_kept = new List<long>();
		_frozen = false;
		_sequence = Math.Max( _sequence, _drained + 1 );
		var names = store.Files( Folder );
		_overflow = names.Count > MaximumListed;
		if ( _overflow )
		{
			_warnings.Add( $"{Folder}/ holds more than {MaximumListed} files: Superuser replays none, keeps them all and refuses changes until someone clears it." );
			return;
		}

		for ( var i = 0; i < names.Count && i < MaximumListed; i++ )
		{
			var sequence = Sequence( names[i] );
			if ( sequence == 0 ) continue;
			_sequence = Math.Max( _sequence, sequence + 1 );
			if ( sequence <= _drained && !_keptMarked.Contains( sequence ) ) _leftovers.Add( names[i] );
			else _replay.Add( names[i] );
		}

		_replay.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		if ( _replay.Count <= MaximumReplay ) return;
		_frozen = true;
		_warnings.Add( $"{_replay.Count} journal files wait in {Folder}/, more than the {MaximumReplay} replayed at a start: none was replayed, all are kept and none is deleted until someone clears the folder." );
		_replay = new List<string>();
	}

	/// <summary>Replays a few files into <c>data</c> (loaded, not yet in use); true once all are.</summary>
	public bool Replay( SuperuserStore store, SuperuserData data, long now )
	{
		var end = Math.Min( _replay.Count, _replayed + ReplaysPerCall );
		for ( ; _replayed < end; _replayed++ ) ReplayFile( store, data, _replay[_replayed], now );
		return _replayed >= _replay.Count;
	}

	/// <summary>A command that may change something starts: its intent goes into its first journal file.</summary>
	public void Begin( SuperuserAuditEntry intent )
	{
		_intent = intent;
		_intentWritten = false;
		_writes = 0;
	}

	/// <summary>
	/// Writes the change (with the command's intent, the first time) and reads it back. Null when it is in the journal
	/// and may be applied; else why not, and nothing may change.
	/// </summary>
	public string Commit( SuperuserStore store, SuperuserJournalChange change ) => Write( store, change, null );

	/// <summary>Writes the command's intent alone, before a handler whose effects Superuser can't journal runs.</summary>
	public string WriteIntent( SuperuserStore store ) => _intentWritten ? null : Write( store, null, null );

	/// <summary>The command ended: when it wrote to the journal, its outcome follows. A failure is only a warning.</summary>
	public void End( SuperuserStore store, SuperuserAuditEntry outcome )
	{
		var wrote = _writes > 0;
		_intent = null;
		_writes = 0;
		if ( !wrote || outcome is null ) return;
		var failed = Write( store, null, outcome );
		if ( failed is not null ) _warnings.Add( "A command's outcome wasn't journaled (its audit entry still is, once saved): " + failed );
	}

	/// <summary>
	/// The audit log has nothing unsaved: every file written so far has its audit entries on disk, so the mark records
	/// that and a replay won't log them again. Call while the audit log is clean, now and then.
	/// </summary>
	public void Audited( SuperuserStore store, long now )
	{
		if ( _markBroken || _written <= _audited || now < _markRetryAt ) return;
		if ( SaveMark( store, _drained, _written, now ) ) _audited = _written;
	}

	/// <summary>
	/// Every change so far is saved in the documents: records the highest file drained in the mark, then deletes a batch
	/// of the files waiting (one that can't be deleted stays until the next start; the mark keeps it from replaying).
	/// The mark lists the kept files too, so they replay whatever it covers. A failed mark is tried again
	/// <see cref="MarkRetrySeconds"/> later.
	/// </summary>
	public void Drain( SuperuserStore store, long now )
	{
		if ( _markBroken || _overflow || _frozen ) return;
		var count = Math.Min( DeletesPerCall, _waiting.Count );
		if ( count > 0 )
		{
			var mark = Sequence( _waiting[count - 1] );
			if ( mark > _drained )
			{
				if ( now < _markRetryAt || !SaveMark( store, mark, Math.Max( _audited, mark ), now ) ) return;
				_drained = mark;
				_audited = Math.Max( _audited, mark );
			}

			for ( var i = 0; i < count; i++ ) _leftovers.Add( _waiting[i] );
			_waiting.RemoveRange( 0, count );
		}

		DeleteLeftovers( store );
	}

	// Files already covered by the mark: deleted a batch a call. One that can't be deleted stays on disk until the next
	// start tries again; the mark keeps it from ever replaying
	void DeleteLeftovers( SuperuserStore store )
	{
		var count = Math.Min( DeletesPerCall, _leftovers.Count );
		string first = null;
		var failed = 0;
		for ( var i = 0; i < count; i++ )
		{
			if ( store.Delete( Folder + "/" + _leftovers[i] ) ) continue;
			first ??= _leftovers[i];
			failed++;
		}

		_leftovers.RemoveRange( 0, count );
		if ( failed > 0 ) _warnings.Add( $"{failed} journal file(s) in {Folder}/ couldn't be deleted (first {first}); the next start tries again. They are never replayed." );
	}

	string Write( SuperuserStore store, SuperuserJournalChange change, SuperuserAuditEntry outcome )
	{
		var refused = Refusal();
		if ( refused is not null ) return refused;
		string text;
		try
		{
			text = Text( change, outcome );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		var name = _sequence.ToString( "D12" ) + ".json";
		var path = Folder + "/" + name;
		_sequence++;
		var failed = store.Write( path, text );
		if ( failed is null && store.Read( path ) != text ) failed = "it didn't read back as written.";
		if ( failed is not null )
		{
			// Never leave a refused change to be replayed: blank it (a blank file replays as nothing), then remove it
			store.Write( path, "" );
			if ( !store.Delete( path ) && !string.IsNullOrEmpty( store.Read( path ) ) ) _warnings.Add( $"{path} couldn't be removed after a failed write." );
			return $"Couldn't write {path}: {failed}";
		}

		_waiting.Add( name );
		_written = Sequence( name );
		_writes++;
		if ( _intent is not null ) _intentWritten = true;
		return null;
	}

	// Why no file may be written now, or null
	string Refusal()
	{
		if ( _overflow ) return $"{Folder}/ holds too many files for Superuser to journal changes safely.";
		if ( _markBroken ) return "The journal mark can't be saved: " + _mark.Error;
		if ( _waiting.Count < MaximumFiles )
		{
			_full = false;
			return null;
		}

		if ( !_full ) _warnings.Add( $"The journal holds {MaximumFiles} changes not yet saved: new changes are refused until saving catches up." );
		_full = true;
		return $"{_waiting.Count} changes are still waiting to be saved; try again once saving catches up.";
	}

	string Text( SuperuserJournalChange change, SuperuserAuditEntry outcome )
	{
		var data = new JsonObject();
		if ( _intent is not null && !_intentWritten ) data["intent"] = SuperuserAuditFormat.WriteEntry( _intent );
		var changes = new JsonArray();
		if ( change is not null ) changes.Add( change.Write() );
		data["changes"] = changes;
		if ( outcome is not null ) data["outcome"] = SuperuserAuditFormat.WriteEntry( outcome );
		return SuperuserDocumentFormat.Write( new SuperuserDocument( Kind, Schema, _sequence, data ) );
	}

	// Changes first, each into data that can be saved; audit entries after, as warnings when they fail. The file waits
	// for the drain only when every change was applied (or it was cut short mid-write, so nothing was answered)
	void ReplayFile( SuperuserStore store, SuperuserData data, string name, long now )
	{
		var path = Folder + "/" + name;
		var read = SuperuserDocumentFormat.Read( store.Read( path ), Kind, Schema );
		if ( read.Document is null )
		{
			if ( read.IsMissing ) return;
			if ( read.IsNewer )
			{
				Keep( name, read.Error );
				return;
			}

			_warnings.Add( $"Skipped {path}, cut short while being written (its command was never answered): {read.Error}" );
			_waiting.Add( name );
			return;
		}

		var json = read.Document.Data;
		var problem = ReplayChanges( store, data, json, path, now );
		if ( Sequence( name ) > _audited )
		{
			ReplayAudit( store, data, json, "intent", path );
			ReplayAudit( store, data, json, "outcome", path );
		}

		if ( problem is null ) _waiting.Add( name );
		else if ( _writeProblem ) Keep( name, problem );
		else SetAside( store, name, path, problem );
	}

	// A change refused in data that can be saved would apply later over newer changes: the file goes to staff instead
	void SetAside( SuperuserStore store, string name, string path, string problem )
	{
		var copy = SetAsideFolder + "/" + name;
		var text = store.Read( path );
		var failed = text is null ? "it disappeared" : store.Write( copy, text );
		if ( failed is null && store.Read( copy ) != text ) failed = "it didn't read back as written";
		if ( failed is not null )
		{
			Keep( name, $"{problem} (setting it aside in {SetAsideFolder}/ failed: {failed})" );
			return;
		}

		_warnings.Add( $"{path} couldn't be replayed ({problem}) and was set aside as {copy} for staff to look at; it won't apply by itself." );
		_waiting.Add( name );
	}

	// Null when every change is in the data now; else why one isn't (the rest are applied: replaying again is harmless).
	// _writeProblem says whether that is because data can't be saved or the file can't be read (keep and retry), rather
	// than a change refused in data that can be saved (set aside)
	string ReplayChanges( SuperuserStore store, SuperuserData data, JsonObject json, string path, long now )
	{
		string kept = null;
		_writeProblem = false;
		try
		{
			var changes = SuperuserJson.Array( json, "changes", MaximumChanges, path );
			for ( var i = 0; i < changes.Count; i++ )
			{
				var change = SuperuserJournalChange.Read( SuperuserJson.Item( changes, i, path ), path );
				var unsaved = change.WriteProblem( data );
				var problem = unsaved ?? change.Replay( store, data, now );
				if ( problem is null ) Recovered++;
				else kept ??= problem;
				if ( unsaved is not null ) _writeProblem = true;
			}
		}
		catch ( Exception e )
		{
			kept ??= e.Message;
			_writeProblem = true;
		}

		return kept;
	}

	void ReplayAudit( SuperuserStore store, SuperuserData data, JsonObject json, string field, string where )
	{
		if ( json[field] is null ) return;
		try
		{
			var entry = SuperuserAuditFormat.ReadEntry( SuperuserJson.Object( json, field, where ), where );
			if ( data.Audit.Contains( entry.Id, entry.Stage ) ) return;
			var failed = data.Audit.Append( store, entry );
			if ( failed is not null ) _warnings.Add( $"The {field} audit entry in {where} couldn't be logged (its change was replayed): {failed}" );
		}
		catch ( Exception e )
		{
			_warnings.Add( $"The {field} audit entry in {where} couldn't be read (its change was replayed): {e.Message}" );
		}
	}

	void Keep( string name, string why )
	{
		_kept.Add( Sequence( name ) );
		_warnings.Add( $"{Folder}/{name} wasn't replayed and is kept: {why} It is tried again at every start until it applies." );
	}

	void OpenMark( SuperuserStore store, long now )
	{
		_drained = 0;
		_audited = 0;
		_keptMarked = new HashSet<long>();
		_mark.Open( store, now );
		for ( var i = 0; i < MaximumMarkRejects && _mark.Document is not null; i++ )
		{
			try
			{
				var data = _mark.Document.Data;
				SuperuserJson.Fields( data, "drained,audited,kept", "journal mark" );
				_drained = Math.Max( 0, SuperuserJson.Long( data, "drained", "journal mark" ) );
				_audited = Math.Max( _drained, SuperuserJson.Long( data, "audited", "journal mark" ) );
				var kept = SuperuserJson.Array( data, "kept", MaximumReplay, "journal mark" );
				for ( var k = 0; k < kept.Count; k++ ) _keptMarked.Add( kept[k].GetValue<long>() );
				break;
			}
			catch ( Exception e )
			{
				_drained = 0;
				_audited = 0;
				_keptMarked = new HashSet<long>();
				_mark.Reject( store, e.Message, now );
			}
		}

		_markBroken = !_mark.CanWrite;
		if ( _markBroken ) _warnings.Add( $"The journal mark can't be used ({_mark.Error}): Superuser refuses changes and keeps every journal file." );
	}

	// The mark with the files kept now; true when saved. A failure is told once and tried again later
	bool SaveMark( SuperuserStore store, long drained, long audited, long now )
	{
		var data = new JsonObject();
		data["drained"] = JsonValue.Create( drained );
		data["audited"] = JsonValue.Create( audited );
		var kept = new JsonArray();
		for ( var i = 0; i < _kept.Count && i < MaximumReplay; i++ ) kept.Add( JsonValue.Create( _kept[i] ) );
		data["kept"] = kept;
		var failed = _mark.Save( store, data );
		if ( failed is null )
		{
			_markFailed = false;
			return true;
		}

		if ( !_markFailed ) _warnings.Add( $"The journal mark couldn't be saved ({failed}); its files stay until it can be." );
		_markFailed = true;
		_markRetryAt = now + MarkRetrySeconds;
		return false;
	}

	static long Sequence( string name )
	{
		if ( name is null || !name.EndsWith( ".json" ) ) return 0;
		var digits = name.Substring( 0, name.Length - 5 );
		if ( !SuperuserSteamId.IsDigits( digits ) || digits.Length > 15 ) return 0;
		long value = 0;
		foreach ( var digit in digits ) value = value * 10 + (digit - '0');
		return value;
	}
}

/// <summary>
/// The audit log being written: today's newest part, loaded across frames (<see cref="Step"/>), then appended to and
/// saved as a whole part, rolling over to the next part when one is full and to a new file at midnight UTC. A part
/// that can't be read is left as it is and logging goes on in the next part. Each entry is serialized once and kept,
/// so a save only joins the texts; <see cref="SaveStep"/> spreads it over frames (serialize a batch, write, read
/// back), <see cref="Flush"/> does it all at once (rollover, midnight, shutdown).
/// </summary>
public sealed class SuperuserAuditLog
{
	/// <summary>Entries serialized per <see cref="SaveStep"/> (each about 10 µs of script work at the longest texts).</summary>
	public const int EntriesPerStep = 250;

	/// <summary>A part rolls over before it would pass this many characters: it is written and read back whole at each save.</summary>
	public const int MaximumPartChars = SuperuserShardList.MaximumChars;

	string _day = "";
	int _part;
	SuperuserDocumentFile _file;
	SuperuserAuditReader _reader;
	List<SuperuserAuditEntry> _entries = new List<SuperuserAuditEntry>();
	// About the part's size: what it held when loaded, plus each entry added since
	int _chars;
	int _leftChars;
	// The entries serialized so far, in order: the first _texts.Count of _entries
	List<string> _texts = new List<string>();
	List<string> _warnings = new List<string>();
	bool _dirty;
	bool _verifying;
	// The part of the day last switched away from (saved), taken back when an entry of that day comes again, so a
	// replayed entry from yesterday doesn't leave today's part behind
	string _leftDay = "";
	int _leftPart;
	SuperuserDocumentFile _leftFile;
	List<SuperuserAuditEntry> _leftEntries;
	List<string> _leftTexts;

	/// <summary>Set only on the sharded host, after the last legacy part has been saved.</summary>
	public System.Func<SuperuserAuditEntry, string> Daily { get; set; }

	public bool IsLoading => _reader is not null;

	/// <summary>Entries not yet saved, or a save waiting to be read back.</summary>
	public bool IsDirty => _dirty || _verifying;

	/// <summary>The part being written (0-99); staff actions keep the last ones to themselves.</summary>
	public int Part => _part;

	/// <summary>Whether the current part (or the one last left) holds this entry (id and stage), so a replayed one isn't added twice.</summary>
	public bool Contains( string id, SuperuserAuditStage stage )
	{
		foreach ( var entry in _entries )
			if ( entry.Id == id && entry.Stage == stage ) return true;
		if ( _leftEntries is null || _leftFile is null ) return false;
		foreach ( var entry in _leftEntries )
			if ( entry.Id == id && entry.Stage == stage ) return true;
		return false;
	}

	public bool HasWarnings => _warnings.Count > 0 || (_file is not null && _file.HasWarnings);

	/// <summary>What went wrong reading or rolling over since the last call, for a staff notice.</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		if ( _file is not null ) warnings.AddRange( _file.TakeWarnings() );
		return warnings;
	}

	/// <summary>Opens the newest part of the UTC day <c>now</c> falls on; call <see cref="Step"/> each frame until it returns true.</summary>
	public void Open( SuperuserStore store, long now )
	{
		if ( Daily is not null ) return;
		_day = SuperuserUtc.Day( now );
		_part = Math.Max( 0, SuperuserDayParts.LastPart( store, SuperuserDayParts.Folder( SuperuserStoragePaths.AuditDay( now, 0 ) ), _day ) );
		_entries = new List<SuperuserAuditEntry>();
		_chars = 0;
		_texts = new List<string>();
		_dirty = false;
		_verifying = false;
		_leftDay = "";
		_leftFile = null;
		OpenPart( store, now );
	}

	/// <summary>Reads some of the part; true once it is loaded (or given up for the next part).</summary>
	public bool Step( SuperuserStore store, long now )
	{
		if ( _reader is null ) return true;
		if ( !_reader.Step() ) return false;
		if ( _reader.Error is not null )
		{
			if ( _file.Reject( store, _reader.Error, now ) )
			{
				_reader = new SuperuserAuditReader( _file.Document.Data, _day );
				return false;
			}

			_reader = null;
			NextPart( store, now, $"{_file.PathOf( SuperuserDocumentCopies.CopyA )} can't be read ({_file.Error}); the log goes on in the next part." );
			return true;
		}

		_entries = _reader.Entries;
		_chars = _file.Text is null ? 0 : _file.Text.Length;
		_texts = new List<string>();
		if ( _reader.Skipped > 0 )
			_warnings.Add( $"{_reader.Skipped} damaged entries of the {_day} audit log were left out: {string.Join( " ", _reader.Problems )}" );
		_reader = null;
		return true;
	}

	/// <summary>Adds an entry, rolling over as needed. Null when it was added, else why it couldn't be.</summary>
	public string Append( SuperuserStore store, SuperuserAuditEntry entry )
	{
		if ( IsLoading ) return "The audit log is still loading.";
		var daily = Daily;
		if ( daily is not null ) return daily( entry );
		var day = SuperuserUtc.Day( entry.Time );
		if ( day != _day )
		{
			var problem = SwitchDay( store, entry.Time, day );
			if ( problem is not null ) return problem;
		}

		var length = SuperuserAuditFormat.EntryText( _day, entry, 0 ).Length + 1;
		if ( _entries.Count >= SuperuserAuditFormat.MaximumEntriesPerFile || (_entries.Count > 0 && _chars + length > MaximumPartChars) )
		{
			var problem = NextPart( store, entry.Time, null );
			if ( problem is not null ) return problem;
		}

		_entries.Add( entry );
		_chars += length;
		_dirty = true;
		return null;
	}

	// A new day (or a clock that jumped, or a replayed entry of another day): saves this day's part, then goes back to
	// the part last left for that day, or starts after whatever that day already has
	string SwitchDay( SuperuserStore store, long time, string day )
	{
		var unsaved = Flush( store );
		if ( unsaved is not null ) return unsaved;
		var day0 = _day;
		var part0 = _part;
		var file0 = _file;
		var entries0 = _entries;
		var chars0 = _chars;
		var texts0 = _texts;
		if ( day == _leftDay && _leftFile is not null )
		{
			_day = _leftDay;
			_part = _leftPart;
			_file = _leftFile;
			_entries = _leftEntries;
			_texts = _leftTexts;
			_chars = _leftChars;
		}
		else
		{
			_day = day;
			_part = SuperuserDayParts.LastPart( store, SuperuserDayParts.Folder( SuperuserStoragePaths.AuditDay( time, 0 ) ), day );
			var problem = NextPart( store, time, null );
			if ( problem is not null )
			{
				_day = day0;
				_part = part0;
				return problem;
			}
		}

		_leftDay = day0;
		_leftPart = part0;
		_leftFile = file0;
		_leftEntries = entries0;
		_leftTexts = texts0;
		_leftChars = chars0;
		return null;
	}

	/// <summary>Saves the current part at once when it changed. Null when saved (or nothing to save), else why not.</summary>
	public string Flush( SuperuserStore store )
	{
		if ( !IsDirty || _file is null ) return null;
		_verifying = false;
		try
		{
			Serialize( SuperuserAuditFormat.MaximumEntriesPerFile );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		return Write( store ) ?? Verify( store );
	}

	/// <summary>
	/// Moves the current part's save along by one step: reads back what the last step wrote, or serializes a batch of
	/// new entries, then writes the part once all are. Null when the step went well, else why (the next step writes again).
	/// </summary>
	public string SaveStep( SuperuserStore store )
	{
		if ( !IsDirty || _file is null ) return null;
		if ( _verifying ) return Verify( store );
		try
		{
			if ( Serialize( EntriesPerStep ) ) return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		return Write( store );
	}

	// Serializes up to `limit` more entries; true while some are left
	bool Serialize( int limit )
	{
		var end = Math.Min( _entries.Count, _texts.Count + limit );
		for ( var i = _texts.Count; i < end; i++ ) _texts.Add( SuperuserAuditFormat.EntryText( _day, _entries[i], i ) );
		return _texts.Count < _entries.Count;
	}

	// Writes the part with every entry serialized so far (all of them); entries added later make it dirty again
	string Write( SuperuserStore store )
	{
		string text;
		var generation = _file.NextGeneration;
		try
		{
			text = new SuperuserStagedText( _file.Envelope( SuperuserAuditFormat.Outline( _day ) ) ).Join( _texts );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		var failed = _file.Write( store, text, generation );
		if ( failed is not null ) return failed;
		_dirty = false;
		_verifying = true;
		return null;
	}

	string Verify( SuperuserStore store )
	{
		_verifying = false;
		var failed = _file.Verify( store );
		if ( failed is not null ) _dirty = true;
		return failed;
	}

	void OpenPart( SuperuserStore store, long now )
	{
		_file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, SuperuserDayParts.Base( SuperuserStoragePaths.AuditDay( now, _part ) ) );
		_file.Open( store, now );
		_reader = null;
		if ( _file.Document is not null ) _reader = new SuperuserAuditReader( _file.Document.Data, _day );
		else if ( !_file.CanWrite ) NextPart( store, now, $"{_file.Error} The log goes on in the next part." );
	}

	// Saves the current part, then starts the next part that has no file yet with no entries (one the folder listing
	// missed is skipped, never started empty over what it holds); the time is any second of the day
	string NextPart( SuperuserStore store, long time, string warning )
	{
		if ( warning is not null ) _warnings.Add( warning );
		var failed = Flush( store );
		if ( failed is not null ) return failed;
		var from = _part + 1;
		for ( var part = from; part < SuperuserAuditFormat.MaximumPartsPerDay; part++ )
		{
			var basePath = SuperuserDayParts.Base( SuperuserStoragePaths.AuditDay( time, part ) );
			if ( store.Read( basePath + ".a.json" ) is not null || store.Read( basePath + ".b.json" ) is not null ) continue;
			if ( part > from ) _warnings.Add( $"Parts {from}-{part - 1} of the {_day} audit log already existed; the log goes on in part {part}." );
			_part = part;
			_file = new SuperuserDocumentFile( SuperuserAuditFormat.Kind, SuperuserAuditFormat.Schema, basePath );
			_file.Open( store, time );
			_entries = new List<SuperuserAuditEntry>();
			_chars = 0;
			_texts = new List<string>();
			_dirty = false;
			_verifying = false;
			return null;
		}

		return $"The audit log for {_day} is full ({SuperuserAuditFormat.MaximumPartsPerDay} parts).";
	}
}

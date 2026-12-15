/// <summary>
/// One document kept as A/B copies (&lt;base&gt;.a.json and .b.json). <see cref="Open"/> picks the newest good copy;
/// when its data then fails its kind's reader, <see cref="Reject"/> falls back to the other copy, then to the daily
/// backups, newest first. <see cref="Save"/> (or, for a large file over several frames, <see cref="Write"/> then
/// <see cref="Verify"/>) writes the copy that wasn't loaded and reads it back, so a save cut short never touches the
/// last good copy. A damaged copy is kept in superuser/damaged/ before a save can overwrite it, and
/// every fallback leaves a warning for staff (<see cref="TakeWarnings"/>).
/// </summary>
public sealed class SuperuserDocumentFile
{
	public const int MaximumBackupsTried = 30;

	string _kind;
	int _schema;
	string _base;
	SuperuserDocumentRead _a;
	SuperuserDocumentRead _b;
	string _textA;
	string _textB;
	bool _keptA;
	bool _keptB;
	SuperuserDocumentChoice _choice;
	string _damage;
	List<string> _backups;
	int _nextBackup;
	string _written;
	List<string> _warnings = new List<string>();

	/// <summary><c>basePath</c> is under superuser/, without the copy and extension: superuser/ranks.</summary>
	public SuperuserDocumentFile( string kind, int schema, string basePath )
	{
		if ( !SuperuserKey.IsValid( kind ) || schema < 1 ) throw new Exception( "A document file needs a kind and a schema from 1." );
		if ( basePath is null || !basePath.StartsWith( SuperuserStoragePaths.Root + "/" ) || basePath.EndsWith( ".json" ) )
			throw new Exception( $"'{basePath}' must be a path under {SuperuserStoragePaths.Root}/ without an extension." );
		_kind = kind;
		_schema = schema;
		_base = basePath;
		LoadedFrom = "";
	}

	/// <summary>A kind's usual file: superuser/&lt;kind&gt;.a.json and .b.json.</summary>
	public static SuperuserDocumentFile OfKind( string kind, int schema ) => new SuperuserDocumentFile( kind, schema, SuperuserStoragePaths.Root + "/" + kind );

	public string Kind => _kind;

	/// <summary>The schema this Superuser writes (and the newest it reads).</summary>
	public int Schema => _schema;

	/// <summary>The data path of one copy ("a" or "b").</summary>
	public string PathOf( string copy ) => $"{_base}.{copy}.json";

	/// <summary>The name used for backups and kept damaged copies: the path under superuser/ with / as -.</summary>
	public string Name => _base.Substring( SuperuserStoragePaths.Root.Length + 1 ).Replace( '/', '-' );

	/// <summary>The document to load; null for a fresh file, or when nothing good is left (see <see cref="Error"/>).</summary>
	public SuperuserDocument Document => _choice is null ? null : _choice.Document;

	/// <summary>Why nothing can be loaded or saved, in plain words; null when all is well.</summary>
	public string Error => _choice is null ? "It hasn't been opened yet." : _choice.Error is null ? null : Fix( _choice.Error );

	/// <summary>False when saving would overwrite something that must be kept (a newer schema, or only damaged copies).</summary>
	public bool CanWrite => _choice is not null && _choice.CanWrite;

	/// <summary>Whether a copy was written by a newer Superuser (never to be overwritten, unlike a damaged one).</summary>
	public bool IsNewer => (_a is not null && _a.IsNewer) || (_b is not null && _b.IsNewer);

	/// <summary>The generation the next save writes; 0 when nothing can be saved.</summary>
	public long NextGeneration => _choice is null || !_choice.CanWrite ? 0 : _choice.NextGeneration;

	/// <summary>"a", "b", the day of the backup loaded, or "" when nothing was loaded.</summary>
	public string LoadedFrom { get; private set; }

	/// <summary>The text of the document as loaded or last saved (for the daily backup); null when there is none.</summary>
	public string Text { get; private set; }

	public bool HasWarnings => _warnings.Count > 0;

	/// <summary>What fell back since the last call, for a staff notice.</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		return warnings;
	}

	/// <summary>Reads both copies and picks one (or a backup when both are damaged).</summary>
	public void Open( SuperuserStore store, long now )
	{
		_textA = store.Read( PathOf( SuperuserDocumentCopies.CopyA ) );
		_textB = store.Read( PathOf( SuperuserDocumentCopies.CopyB ) );
		_a = SuperuserDocumentFormat.Read( _textA, _kind, _schema );
		_b = SuperuserDocumentFormat.Read( _textB, _kind, _schema );
		_keptA = false;
		_keptB = false;
		_written = null;
		_backups = null;
		_nextBackup = 0;
		Choose( store, now );
	}

	/// <summary>
	/// The loaded document's data failed its kind's reader with <c>error</c>: counts it as damaged and picks the next
	/// candidate. True when there is another <see cref="Document"/> to read.
	/// </summary>
	public bool Reject( SuperuserStore store, string error, long now )
	{
		if ( Document is null ) return false;
		if ( LoadedFrom == SuperuserDocumentCopies.CopyA ) _a = _a.Damaged( error );
		else if ( LoadedFrom == SuperuserDocumentCopies.CopyB ) _b = _b.Damaged( error );
		else
		{
			_warnings.Add( $"The backup of {LoadedFrom} ({Name}) is damaged too: {error}" );
			return NextBackup( store );
		}

		Choose( store, now );
		return Document is not null;
	}

	/// <summary>
	/// The caller gave up on what is loaded without reading it through (its own bound ran out): nothing is loaded and
	/// nothing written, with <c>error</c> as the reason.
	/// </summary>
	public void Refuse( string error )
	{
		_choice = new SuperuserDocumentChoice( null, error, null, false, "", 0 );
		LoadedFrom = "";
		Text = null;
	}

	/// <summary>
	/// Saves <c>data</c> as the next generation over the copy that wasn't loaded and reads it back. Null on success;
	/// else why, and the next save tries the same copy again.
	/// </summary>
	public string Save( SuperuserStore store, JsonObject data )
	{
		if ( !CanWrite ) return Error ?? $"{Name} can't be saved.";
		string text;
		try
		{
			text = Envelope( data );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		return Write( store, text, NextGeneration ) ?? Verify( store );
	}

	/// <summary>
	/// <c>data</c> in this file's envelope at <see cref="NextGeneration"/>, for a save split over frames: build the text
	/// (see <see cref="SuperuserStagedText"/>), <see cref="Write"/> it, <see cref="Verify"/> it on a later frame.
	/// Throws when it can't be saved or is too large.
	/// </summary>
	public string Envelope( JsonObject data )
	{
		if ( !CanWrite ) throw new Exception( Error ?? $"{Name} can't be saved." );
		return SuperuserDocumentFormat.Write( new SuperuserDocument( _kind, _schema, NextGeneration, data ) );
	}

	/// <summary>
	/// Writes <c>text</c>, made by <see cref="Envelope"/> at <c>generation</c>, over the copy that wasn't loaded; it
	/// counts only once <see cref="Verify"/> reads it back. Null when written, else why.
	/// </summary>
	public string Write( SuperuserStore store, string text, long generation )
	{
		_written = null;
		if ( !CanWrite ) return Error ?? $"{Name} can't be saved.";
		if ( generation != NextGeneration ) return $"{Name} was saved by something else while this save was being prepared.";
		var path = PathOf( _choice.WriteCopy );
		var failed = store.Write( path, text );
		if ( failed is null ) _written = text;
		return failed;
	}

	/// <summary>Reads back what <see cref="Write"/> wrote; once it matches, that copy is the newest. Null then, else why (write again).</summary>
	public string Verify( SuperuserStore store )
	{
		var text = _written;
		_written = null;
		if ( text is null || !CanWrite ) return $"Nothing waits to be read back in {Name}.";
		var path = PathOf( _choice.WriteCopy );
		if ( store.Read( path ) != text ) return $"{path} didn't read back as written.";
		_choice = _choice.AfterWrite();
		Text = text;
		return null;
	}

	void Choose( SuperuserStore store, long now )
	{
		_choice = SuperuserDocumentCopies.Choose( _kind, _a, _b );
		if ( _choice.Warning is not null ) _warnings.Add( Fix( _choice.Warning ) );
		LoadedFrom = _choice.Document is null ? "" : _choice.WriteCopy == SuperuserDocumentCopies.CopyA ? SuperuserDocumentCopies.CopyB : SuperuserDocumentCopies.CopyA;
		Text = LoadedFrom == SuperuserDocumentCopies.CopyA ? _textA : LoadedFrom == SuperuserDocumentCopies.CopyB ? _textB : null;
		KeepDamaged( store, now );
		if ( _choice.Document is not null || _choice.Error is null || _a.IsNewer || _b.IsNewer ) return;
		_damage = Fix( _choice.Error );
		NextBackup( store );
	}

	// Both copies are damaged: the newest backup that reads, written next over copy A
	bool NextBackup( SuperuserStore store )
	{
		_backups ??= SuperuserBackups.Days( store );
		while ( _nextBackup < _backups.Count && _nextBackup < MaximumBackupsTried )
		{
			var day = _backups[_nextBackup];
			_nextBackup++;
			var text = store.Read( SuperuserBackups.Path( day, Name ) );
			var read = SuperuserDocumentFormat.Read( text, _kind, _schema );
			if ( read.Document is null ) continue;

			var generation = Math.Max( read.Document.Generation, Math.Max( Generation( _a ), Generation( _b ) ) ) + 1;
			_choice = new SuperuserDocumentChoice( read.Document, null, null, true, SuperuserDocumentCopies.CopyA, generation );
			LoadedFrom = day;
			Text = text;
			_warnings.Add( $"{_damage} Loaded the backup of {day} instead: changes made since then are missing. The damaged copies are kept in {SuperuserBackups.DamagedFolder}/." );
			return true;
		}

		_choice = new SuperuserDocumentChoice( null, (_damage ?? $"{Name} is damaged.") + " No backup reads either.", null, false, "", 0 );
		LoadedFrom = "";
		Text = null;
		return false;
	}

	void KeepDamaged( SuperuserStore store, long now )
	{
		if ( !_keptA && IsDamaged( _a ) )
		{
			_keptA = true;
			var failed = SuperuserBackups.KeepDamaged( store, Name, SuperuserDocumentCopies.CopyA, _textA, now );
			if ( failed is not null ) _warnings.Add( $"Couldn't keep the damaged {PathOf( SuperuserDocumentCopies.CopyA )}: {failed}" );
		}

		if ( !_keptB && IsDamaged( _b ) )
		{
			_keptB = true;
			var failed = SuperuserBackups.KeepDamaged( store, Name, SuperuserDocumentCopies.CopyB, _textB, now );
			if ( failed is not null ) _warnings.Add( $"Couldn't keep the damaged {PathOf( SuperuserDocumentCopies.CopyB )}: {failed}" );
		}
	}

	static bool IsDamaged( SuperuserDocumentRead read ) => read.Document is null && !read.IsMissing && !read.IsNewer;

	static long Generation( SuperuserDocumentRead read ) => read.Document is null ? 0 : read.Document.Generation;

	// Choose names copies by kind (superuser/audit.a.json); this file's copies may live elsewhere
	string Fix( string text )
	{
		var a = SuperuserDocumentCopies.Path( _kind, SuperuserDocumentCopies.CopyA );
		var b = SuperuserDocumentCopies.Path( _kind, SuperuserDocumentCopies.CopyB );
		return text.Replace( a, PathOf( SuperuserDocumentCopies.CopyA ) ).Replace( b, PathOf( SuperuserDocumentCopies.CopyB ) );
	}
}

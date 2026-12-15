/// <summary>
/// One save of the moderation ledger spread over several calls (one a frame): the records and tallies are walked a
/// batch a call (only new and changed ones are serialized), the records pruned since the last save go to their archive
/// file(s), each at most a shard's size and read back on the call that writes it, then each changed shard and the
/// manifest (see <see cref="SuperuserShardedFile"/>). It saves the ledger as it was when the save began, records
/// changed in place since included; anything changed meanwhile is saved by the next save.
/// </summary>
public sealed class SuperuserModerationSave
{
	/// <summary>Items looked at per call, and new or changed ones serialized per call (about 3 ms of script work at long reasons, measured).</summary>
	public const int VisitsPerStep = 2500;
	public const int TextsPerStep = 200;

	const int Walking = 0;
	const int Archiving = 1;
	const int Shards = 2;
	const int Finished = 3;

	SuperuserShardedFile _file;
	List<SuperuserModerationRecord> _pruned;
	List<SuperuserModerationRecord> _records;
	List<SuperuserModerationTally> _tallies;
	string _saltCheck;
	List<string> _texts = new List<string>();
	long _archiveTime;
	long _generation;
	int _visited;
	int _archived;
	int _part;
	int _stage;

	/// <summary>
	/// Starts a save of <c>ledger</c> into <c>file</c>, its pending pruned records into archive files for <c>archiveTime</c>'s
	/// day (named for the manifest generation about to be saved). Throws when the file can't be saved.
	/// </summary>
	public SuperuserModerationSave( SuperuserModerationLedger ledger, SuperuserShardedFile file, long archiveTime )
	{
		if ( !file.CanWrite ) throw new Exception( file.Error ?? "The moderation data can't be saved." );
		_file = file;
		_pruned = ledger.PendingPruned();
		_records = ledger.All();
		_tallies = ledger.Tallies();
		_saltCheck = ledger.SaltCheck;
		_archiveTime = archiveTime;
		_generation = file.Manifest.NextGeneration;
		file.BeginWalk();
	}

	/// <summary>True once the manifest is written and read back.</summary>
	public bool IsDone => _stage == Finished;

	/// <summary>How many pending pruned records this save archived (forget that many once it is done).</summary>
	public int Archived => _pruned.Count;

	/// <summary>Does the next part. Null when it went well (see <see cref="IsDone"/>), else why it failed: start a new save.</summary>
	public string Step( SuperuserStore store )
	{
		try
		{
			switch ( _stage )
			{
				case Walking: return Walk();
				case Archiving: return Archive( store );
				case Shards: return Save( store );
			}
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		return null;
	}

	// Records then tallies, a batch a call; the layout once all are seen
	string Walk()
	{
		var texts = 0;
		var total = _records.Count + _tallies.Count;
		var end = Math.Min( total, _visited + VisitsPerStep );
		for ( ; _visited < end && texts < TextsPerStep; _visited++ )
		{
			if ( _visited < _records.Count )
			{
				var record = _records[_visited];
				if ( !_file.List( 0 ).Visit( record.Id, record, record.Changes ) ) continue;
				_file.List( 0 ).Keep( SuperuserModerationFormat.RecordText( record ) );
			}
			else
			{
				var tally = _tallies[_visited - _records.Count];
				if ( !_file.List( 1 ).Visit( tally.Id, tally, 0 ) ) continue;
				_file.List( 1 ).Keep( SuperuserModerationFormat.TallyText( tally ) );
			}

			texts++;
		}

		if ( _visited < total ) return null;
		var problem = _file.EndWalk();
		if ( problem is not null ) return "Couldn't save the moderation: " + problem;
		_stage = _pruned.Count > 0 ? Archiving : Shards;
		return null;
	}

	// The pruned records serialized a batch a call, then written as parts of at most a shard's size, one a call
	string Archive( SuperuserStore store )
	{
		if ( _texts.Count < _pruned.Count )
		{
			var end = Math.Min( _pruned.Count, _texts.Count + TextsPerStep );
			for ( var i = _texts.Count; i < end; i++ ) _texts.Add( SuperuserModerationFormat.RecordText( _pruned[i] ) );
			return null;
		}

		var part = new List<string>();
		var chars = 0;
		while ( _archived < _texts.Count && (part.Count == 0 || chars + _texts[_archived].Length + 1 <= SuperuserShardList.MaximumChars) )
		{
			chars += _texts[_archived].Length + 1;
			part.Add( _texts[_archived] );
			_archived++;
		}

		var path = SuperuserStoragePaths.ModerationArchive( _archiveTime, _generation, _part );
		var text = new SuperuserStagedText( SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserModerationFormat.Kind,
			SuperuserModerationFormat.Schema, _generation, SuperuserModerationFormat.ArchiveOutline() ) ) ).Join( part );
		var failed = store.Write( path, text );
		if ( failed is null && store.Read( path ) != text ) failed = $"{path} didn't read back as written.";
		if ( failed is not null ) return "Couldn't archive pruned moderation records, so the moderation file wasn't saved: " + failed;
		_part++;
		if ( _archived < _texts.Count ) return null;
		_texts = null;
		_stage = Shards;
		return null;
	}

	string Save( SuperuserStore store )
	{
		var head = new JsonObject();
		if ( _saltCheck != "" ) head["saltCheck"] = JsonValue.Create( _saltCheck );
		var failed = _file.SaveStep( store, head );
		if ( failed is not null ) return "Couldn't save the moderation: " + failed;
		if ( _file.IsSaved ) _stage = Finished;
		return null;
	}
}

/// <summary>
/// A document too large for one file: a small manifest kept as A/B copies like every document
/// (superuser/moderation.a.json, .b.json: the kind's own fields plus, per list, its shards with the copy and generation
/// that count) and each list split into shard files (superuser/moderation/records-3.a.json, .b.json; see
/// <see cref="SuperuserShardList"/>). A save writes the changed shards over their other copies (a new shard over both) and
/// reads each back (one a call), then the manifest that names them: a save cut short anywhere leaves the last manifest and
/// every shard it names whole. Loading reads the manifest, then each shard a call (<see cref="NextItem"/>); a shard that
/// doesn't read falls back to its other copy, then to a daily backup of it at the generation the manifest names, and a
/// manifest loaded from a daily backup reads its shards from the same day.
/// A manifest older than <c>firstSharded</c> is the whole document in one file (read by the kind, saved sharded).
/// </summary>
public sealed class SuperuserShardedFile
{
	/// <summary>Manifests tried in a row: past every candidate there is (both copies, then every backup tried), so a load always ends on one that reads or on none.</summary>
	public const int MaximumRejects = SuperuserDocumentFile.MaximumBackupsTried + 3;

	SuperuserDocumentFile _manifest;
	int _firstSharded;
	string _folder;
	List<SuperuserShardList> _lists = new List<SuperuserShardList>();
	List<int> _expected = new List<int>();
	List<string> _warnings = new List<string>();
	int _list;
	int _shard;
	int _offset;
	int _opened;
	JsonArray _items;
	SuperuserStore _loadStore;
	long _loadNow;
	List<string> _backupDays;
	string _backupDay;

	/// <summary><c>lists</c>: the comma-separated list names, in the order they load.</summary>
	public SuperuserShardedFile( string kind, int schema, int firstSharded, string lists )
	{
		_manifest = SuperuserDocumentFile.OfKind( kind, schema );
		_firstSharded = firstSharded;
		_folder = SuperuserStoragePaths.Root + "/" + kind;
		foreach ( var name in lists.Split( ',' ) ) _lists.Add( new SuperuserShardList( name ) );
	}

	public string Kind => _manifest.Kind;
	public SuperuserDocumentFile Manifest => _manifest;
	public bool CanWrite => _manifest.CanWrite;
	public string Error => _manifest.Error;

	/// <summary>The manifest loaded is the whole document in one file, from before sharding: read it as such and save it soon.</summary>
	public bool IsSingleFile => _manifest.Document is not null && _manifest.Document.Schema < _firstSharded;

	/// <summary>Something loaded needs writing again (a fallback copy, a duplicate left out, a single file): save soon.</summary>
	public bool NeedsSave { get; private set; }

	public SuperuserShardList List( int index ) => _lists[index];

	/// <summary>Items the manifest says its shards hold, in all.</summary>
	public int Total { get; private set; }

	/// <summary>The list and shard of the item <see cref="NextItem"/> gave last.</summary>
	public int CurrentList => _list;
	public SuperuserShard CurrentShard => _lists[_list].Shard( _shard );

	/// <summary>Set when the last <see cref="NextItem"/> opened a shard file: end the frame there.</summary>
	public bool OpenedShard { get; private set; }

	public bool HasWarnings => _warnings.Count > 0 || _manifest.HasWarnings;

	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		warnings.AddRange( _manifest.TakeWarnings() );
		return warnings;
	}

	/// <summary>The path of one copy of a shard: superuser/moderation/records-3.a.json.</summary>
	public string ShardPath( SuperuserShardList list, long id, string copy ) => $"{_folder}/{list.Name}-{id}.{copy}.json";

	/// <summary>A shard's name for backups: moderation-records-3.</summary>
	public string ShardName( SuperuserShardList list, long id ) => $"{Kind}-{list.Name}-{id}";

	// ---- Loading

	/// <summary>Reads the manifest (A/B, then backups) and its lists; then read the items with <see cref="NextItem"/>.</summary>
	public void Open( SuperuserStore store, long now )
	{
		_manifest.Open( store, now );
		ReadManifest( store, now );
	}

	/// <summary>What was loaded failed its kind's reader with <c>error</c>: the manifest's next candidate. True when there is one.</summary>
	public bool Reject( SuperuserStore store, string error, long now )
	{
		var more = _manifest.Reject( store, error, now );
		ReadManifest( store, now );
		return more && _manifest.Document is not null;
	}

	/// <summary>The kind's own fields of the manifest (or the whole single file); null when nothing was loaded.</summary>
	public JsonObject Data => _manifest.Document is null ? null : _manifest.Document.Data;

	// The lists' shards as the manifest names them; a manifest that doesn't read goes to the next candidate. One still
	// loaded when the bound runs out was never checked: nothing is loaded and nothing written, so it can't pass as empty
	void ReadManifest( SuperuserStore store, long now )
	{
		for ( var i = 0; i < MaximumRejects; i++ )
		{
			Reset();
			NeedsSave = IsSingleFile;
			if ( _manifest.Document is null || IsSingleFile ) return;
			string problem;
			try
			{
				foreach ( var list in _lists ) ReadRefs( list, SuperuserJson.Object( _manifest.Document.Data, list.Name, Kind ) );
				_loadStore = store;
				_loadNow = now;
				return;
			}
			catch ( Exception e )
			{
				problem = e.Message;
			}

			if ( !_manifest.Reject( store, problem, now ) ) break;
		}

		Reset();
		if ( _manifest.Document is not null ) _manifest.Refuse( $"{MaximumRejects} {Kind} manifests in a row didn't read; Superuser won't load or write it until it is repaired." );
	}

	void Reset()
	{
		for ( var i = 0; i < _lists.Count; i++ ) _lists[i] = new SuperuserShardList( _lists[i].Name );
		_expected = new List<int>();
		Total = 0;
		_list = 0;
		_shard = 0;
		_offset = 0;
		_opened = 0;
		_items = null;
	}

	void ReadRefs( SuperuserShardList list, JsonObject json )
	{
		var where = $"{Kind} {list.Name}";
		SuperuserJson.Fields( json, "next,shards,retired", where );
		var shards = SuperuserJson.Array( json, "shards", SuperuserShardList.MaximumShards, where );
		for ( var i = 0; i < shards.Count; i++ )
		{
			var at = $"{where} shard {i + 1}";
			var item = SuperuserJson.Item( shards, i, at );
			SuperuserJson.Fields( item, "id,copy,generation,items", at );
			var copy = SuperuserJson.Text( item, "copy", 1, at );
			if ( copy != SuperuserDocumentCopies.CopyA && copy != SuperuserDocumentCopies.CopyB ) throw new Exception( $"{at}: copy must be a or b." );
			var items = SuperuserJson.Long( item, "items", at );
			if ( items < 1 || items > SuperuserShardList.MaximumItems ) throw new Exception( $"{at}: items must be 1-{SuperuserShardList.MaximumItems}." );
			list.AddCounted( SuperuserJson.Long( item, "id", at ), copy, SuperuserJson.Long( item, "generation", at ) );
			_expected.Add( (int)items );
			Total += (int)items;
		}

		list.UseNext( SuperuserJson.Long( json, "next", where ) );
		foreach ( var id in SuperuserJson.Longs( json, "retired", SuperuserShardList.MaximumShards, where ) ) list.AddRetired( id );
	}

	/// <summary>
	/// The next item while loading, in list then shard order: opens the next shard file when the last one is used up
	/// (<see cref="OpenedShard"/> then says so). Null once every item is read. Throws when a shard can't be read.
	/// </summary>
	public JsonObject NextItem()
	{
		OpenedShard = false;
		for ( var guard = 0; guard <= _expected.Count && (_items is null || _offset >= _items.Count); guard++ )
		{
			if ( _items is not null )
			{
				_items = null;
				_shard++;
			}

			for ( var skip = 0; skip < _lists.Count && _list < _lists.Count && _shard >= _lists[_list].Count; skip++ )
			{
				_list++;
				_shard = 0;
			}

			if ( _list >= _lists.Count ) return null;
			_items = OpenShard( _lists[_list], _lists[_list].Shard( _shard ), _expected[_opened] );
			_opened++;
			_offset = 0;
			OpenedShard = true;
		}

		if ( _items is null ) return null;
		var where = $"{Kind} {_lists[_list].Name}-{CurrentShard.Id} item {_offset + 1}";
		return SuperuserJson.Item( _items, _offset++, where );
	}

	/// <summary>An item from <see cref="NextItem"/> whose key was already read is left out; its shard is written again without it.</summary>
	public void LeftOut( string key )
	{
		CurrentShard.MarkDirty();
		NeedsSave = true;
		_warnings.Add( $"{Kind}: '{key}' was found twice; the copy in {_lists[_list].Name}-{CurrentShard.Id} was left out." );
	}

	// The copy the manifest names, else the other copy (with a notice), else a backup of it at the generation the manifest
	// names, else nothing: throws. Copies that don't read are kept first. From a backup day, that day's copy
	JsonArray OpenShard( SuperuserShardList list, SuperuserShard shard, int expected )
	{
		var day = _manifest.LoadedFrom;
		if ( day != SuperuserDocumentCopies.CopyA && day != SuperuserDocumentCopies.CopyB )
		{
			NeedsSave = true;
			var backup = ReadShard( _loadStore.Read( SuperuserBackups.Path( day, ShardName( list, shard.Id ) ) ), shard.Generation, expected, true );
			if ( backup.Error is not null ) throw new Exception( $"The backup of {day} has no good {ShardName( list, shard.Id )}: {backup.Error}" );
			return Recovered( shard, backup );
		}

		var namedPath = ShardPath( list, shard.Id, shard.Copy );
		var named = ReadShard( _loadStore.Read( namedPath ), shard.Generation, expected, true );
		if ( named.Error is null ) return Counted( shard, named );

		var otherCopy = shard.WriteCopy;
		var other = ReadShard( _loadStore.Read( ShardPath( list, shard.Id, otherCopy ) ), shard.Generation, expected, false );
		var kept = KeepDamaged( list, shard, shard.Copy, named.Text );
		shard.MarkDirty();
		NeedsSave = true;
		if ( other.Error is null )
		{
			_warnings.Add( $"{namedPath} can't be read ({named.Error}); loaded its other copy (generation {other.Generation}) instead: "
				+ $"the last changes in it may be missing, and the journal replays what it still holds.{kept}" );
			shard.CountedAs( otherCopy, other.Generation, other.Text );
			return other.Items;
		}

		kept += KeepDamaged( list, shard, otherCopy, other.Text );
		var problem = $"{namedPath} can't be read ({named.Error}), nor its other copy ({other.Error})";
		var saved = BackupShard( list, shard, expected );
		if ( saved is null ) throw new Exception( $"{problem}, nor a backup of it at generation {shard.Generation}.{kept}" );
		_warnings.Add( $"{problem}; loaded it from the backup of {_backupDay}, which holds it unchanged.{kept}" );
		return Recovered( shard, saved );
	}

	static JsonArray Recovered( SuperuserShard shard, SuperuserShardRead read )
	{
		shard.Recovered( read.Text );
		return read.Items;
	}

	// The newest daily backup holding the shard at the manifest's generation (an unchanged shard is the same file in every
	// backup taken since it was written; its day in _backupDay); null when none does
	SuperuserShardRead BackupShard( SuperuserShardList list, SuperuserShard shard, int expected )
	{
		_backupDays ??= SuperuserBackups.Days( _loadStore );
		for ( var i = 0; i < _backupDays.Count && i < SuperuserDocumentFile.MaximumBackupsTried; i++ )
		{
			var read = ReadShard( _loadStore.Read( SuperuserBackups.Path( _backupDays[i], ShardName( list, shard.Id ) ) ), shard.Generation, expected, true );
			if ( read.Error is not null ) continue;
			_backupDay = _backupDays[i];
			return read;
		}

		return null;
	}

	// Keeps a copy that didn't read in superuser/damaged/ before a save can write over it: "" when kept (or nothing to keep), else a sentence why not
	string KeepDamaged( SuperuserShardList list, SuperuserShard shard, string copy, string text )
	{
		var failed = SuperuserBackups.KeepDamaged( _loadStore, ShardName( list, shard.Id ), copy, text, _loadNow );
		return failed is null ? "" : $" The damaged {ShardPath( list, shard.Id, copy )} couldn't be kept: {failed}";
	}

	static JsonArray Counted( SuperuserShard shard, SuperuserShardRead read )
	{
		shard.Counted( read.Text );
		return read.Items;
	}

	// A shard file's items; with exact, only at the manifest's generation
	SuperuserShardRead ReadShard( string text, long generation, int expected, bool exact )
	{
		var read = SuperuserDocumentFormat.Read( text, Kind + "-shard", _manifest.Schema );
		if ( read.Document is null ) return SuperuserShardRead.Failed( text, read.IsMissing ? "it is missing" : read.Error );
		if ( exact && read.Document.Generation != generation )
			return SuperuserShardRead.Failed( text, $"it is generation {read.Document.Generation}, the manifest names {generation}" );
		try
		{
			SuperuserJson.Fields( read.Document.Data, "items", "shard" );
			var items = SuperuserJson.Array( read.Document.Data, "items", SuperuserShardList.MaximumItems, "shard" );
			if ( items.Count != expected ) return SuperuserShardRead.Failed( text, $"it holds {items.Count} items, the manifest names {expected}" );
			return new SuperuserShardRead( text, items, read.Document.Generation, null );
		}
		catch ( Exception e )
		{
			return SuperuserShardRead.Failed( text, e.Message );
		}
	}

	/// <summary>Loading is over: forget the store it read from.</summary>
	public void Loaded()
	{
		_loadStore = null;
		_items = null;
		_backupDays = null;
	}

	// ---- Saving

	public void BeginWalk()
	{
		IsSaved = false;
		foreach ( var list in _lists ) list.BeginWalk();
	}

	/// <summary>Every list was walked: lays them out. Null when done, else why it can't be saved.</summary>
	public string EndWalk()
	{
		foreach ( var list in _lists )
		{
			var problem = list.EndWalk();
			if ( problem is not null ) return problem;
		}

		return null;
	}

	/// <summary>Set once a <see cref="SaveStep"/> saved the manifest.</summary>
	public bool IsSaved { get; private set; }

	/// <summary>
	/// The next part of the save after <see cref="EndWalk"/>: one changed shard written and read back, or, once all are,
	/// the manifest (<c>head</c>, the kind's own fields, plus every list) written and read back, then the files of
	/// dropped shards deleted. Null when the step went well (see <see cref="IsSaved"/>), else why (start a new save).
	/// </summary>
	public string SaveStep( SuperuserStore store, JsonObject head )
	{
		IsSaved = false;
		if ( !CanWrite ) return Error ?? $"{Kind} can't be saved.";
		foreach ( var list in _lists )
		{
			var shard = list.NextUnwritten();
			if ( shard is not null ) return WriteShard( store, list, shard );
		}

		foreach ( var list in _lists ) head[list.Name] = list.Refs();
		var failed = _manifest.Save( store, head );
		if ( failed is not null ) return failed;
		foreach ( var list in _lists ) Commit( store, list );
		NeedsSave = false;
		IsSaved = true;
		return null;
	}

	// The shard over its other copy, read back; a new or recovered shard over both, so every shard a manifest names has a twin to fall back to
	string WriteShard( SuperuserStore store, SuperuserShardList list, SuperuserShard shard )
	{
		string text;
		try
		{
			var envelope = SuperuserDocumentFormat.Write( new SuperuserDocument( Kind + "-shard", _manifest.Schema, shard.WriteGeneration, Outline() ) );
			text = new SuperuserStagedText( envelope ).Join( shard.Texts() );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		var failed = WriteChecked( store, ShardPath( list, shard.Id, shard.WriteCopy ), text );
		var twin = shard.Copy == "" ? SuperuserDocumentCopies.CopyB : shard.Copy;
		if ( failed is null && shard.NeedsTwin ) failed = WriteChecked( store, ShardPath( list, shard.Id, twin ), text );
		if ( failed is not null ) return failed;
		shard.Stage( text );
		return null;
	}

	static string WriteChecked( SuperuserStore store, string path, string text )
	{
		var failed = store.Write( path, text );
		if ( failed is not null ) return $"Couldn't write {path}: {failed}";
		return store.Read( path ) == text ? null : $"{path} didn't read back as written.";
	}

	static JsonObject Outline()
	{
		var data = new JsonObject();
		data["items"] = JsonValue.Create( SuperuserStagedText.Marker );
		return data;
	}

	// The retired shards' files go now that the manifest before this one, the last that named them, is overwritten
	void Commit( SuperuserStore store, SuperuserShardList list )
	{
		foreach ( var id in list.Committed() )
		{
			var a = store.Delete( ShardPath( list, id, SuperuserDocumentCopies.CopyA ) );
			var b = store.Delete( ShardPath( list, id, SuperuserDocumentCopies.CopyB ) );
			if ( (a && b) || list.KeepRetired( id ) ) continue;
			_warnings.Add( $"{ShardName( list, id )}'s files couldn't be removed; nothing reads them any more." );
		}
	}

	// ---- Backups

	/// <summary>
	/// Whether the daily backup can pair the manifest with its shards now: not while something loaded waits to be saved
	/// (a shard that fell back to its other copy holds another generation than the manifest names).
	/// </summary>
	public bool CanBackUp => !NeedsSave;

	/// <summary>
	/// Every shard the last saved manifest names, with its text at the generation named, for the daily backup (written
	/// before the manifest's): the counted shards, and those a save under way dropped.
	/// </summary>
	public void BackupShards( List<string> names, List<string> texts )
	{
		foreach ( var list in _lists )
		{
			for ( var i = 0; i < list.Count; i++ ) AddBackup( list, list.Shard( i ), names, texts );
			foreach ( var shard in list.Dropped ) AddBackup( list, shard, names, texts );
		}
	}

	void AddBackup( SuperuserShardList list, SuperuserShard shard, List<string> names, List<string> texts )
	{
		if ( shard.Text is null ) return;
		names.Add( ShardName( list, shard.Id ) );
		texts.Add( shard.Text );
	}
}

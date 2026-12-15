/// <summary>
/// Everything Superuser keeps on the host's disk, loaded across frames (<see cref="Step"/>, one stage or one reader
/// step per call, inside the instruction budget) and saved a kind at a time (<see cref="SaveNext"/>; the large ones
/// over several calls). A kind that can't be loaded runs on its defaults and is never saved over (its error becomes a
/// staff warning). The moderation and the ranks are sharded (<see cref="SuperuserShardedFile"/>): a save writes only
/// the shard files that changed, one a call. Records pruned from the moderation ledger go to new archive files before
/// the moderation that dropped them is saved, and are forgotten only once both are written. The daily backup is
/// written a file a call too (<see cref="BackupStep"/>).
/// </summary>
public sealed class SuperuserData
{
	const int Done = 15;
	const int MaximumRejects = 40;
	// Save turns: the six single kinds (moderation, owners, ranks, punishment, modules, reports), the modules' settings and files, the audit log, the evasion identities
	const int Kinds = 9;
	const int DocumentKinds = 6;
	const int SettingsKind = 6;
	const int AuditKind = 7;
	const int IdentitiesKind = 8;

	// Shard files of the evasion identities at their cap: 2000 accounts of worst-case text, a few per shard file
	const int IdentitiesSaveCalls = 64;

	/// <summary>Calls that finish every save at shutdown, whatever is left: every shard of both sharded kinds at their caps, plus their walks and archives.</summary>
	public const int MaximumSaveCalls = 4 * SuperuserShardList.MaximumShards + 200 + IdentitiesSaveCalls;

	SuperuserDocumentFile _ownersFile = SuperuserDocumentFile.OfKind( SuperuserOwnersFormat.Kind, SuperuserOwnersFormat.Schema );
	SuperuserShardedFile _ranksFile = new SuperuserShardedFile( SuperuserRanksFormat.Kind, SuperuserRanksFormat.Schema, SuperuserRanksFormat.FirstSharded,
		SuperuserRanksFormat.Lists );
	SuperuserShardedFile _moderationFile = new SuperuserShardedFile( SuperuserModerationFormat.Kind, SuperuserModerationFormat.Schema,
		SuperuserModerationFormat.FirstSharded, SuperuserModerationFormat.Lists );
	SuperuserDocumentFile _punishmentFile = SuperuserDocumentFile.OfKind( SuperuserPunishmentFormat.Kind, SuperuserPunishmentFormat.Schema );
	SuperuserDocumentFile _modulesFile = SuperuserDocumentFile.OfKind( SuperuserModulesFormat.Kind, SuperuserModulesFormat.Schema );
	SuperuserDocumentFile _reportsFile = SuperuserDocumentFile.OfKind( SuperuserReportsFormat.Kind, SuperuserReportsFormat.Schema );
	SuperuserReportsReader _reportsReader;
	SuperuserRanksReader _ranksReader;
	SuperuserModerationReader _moderationReader;
	SuperuserShardedFile _identitiesFile = new SuperuserShardedFile( SuperuserEvasionIdentitiesFormat.Kind, SuperuserEvasionIdentitiesFormat.Schema,
		SuperuserEvasionIdentitiesFormat.FirstSharded, SuperuserEvasionIdentitiesFormat.Lists );
	SuperuserEvasionIdentitiesReader _identitiesReader;
	SuperuserEvasionIdentitiesSave _identitiesSave;
	long _identitiesStarted;
	bool _identitiesDirty;
	List<string> _warnings = new List<string>();
	bool _identitiesFullSaid;
	int _stage;
	int _cursor;
	long _archiveTime;
	SuperuserModerationSave _moderationSave;
	SuperuserRanksSave _ranksSave;
	long _moderationStarted;
	long _ranksStarted;
	string _backupDay = "";
	int _backupNext;
	List<string> _backupNames = new List<string>();
	List<string> _backupTexts = new List<string>();
	// The sharded file each queued backup belongs to (its files overwrite a day's earlier attempt); null for a plain document
	List<SuperuserShardedFile> _backupOf = new List<SuperuserShardedFile>();
	List<SuperuserShardedFile> _backupFailed = new List<SuperuserShardedFile>();
	long _savesStarted;
	bool _ownersDirty;
	bool _ranksDirty;
	bool _moderationDirty;
	bool _punishmentDirty;
	bool _modulesDirty;
	bool _reportsDirty;
	bool _importPending;

	public SuperuserOwners Owners { get; private set; } = new SuperuserOwners();
	public SuperuserRanks Ranks { get; private set; } = SuperuserDefaultRanks.Create();
	public SuperuserModerationLedger Ledger { get; private set; } = new SuperuserModerationLedger();

	/// <summary>What was seen of each account for ban-evasion matching, with this server's salt (sharded, journaled).</summary>
	public SuperuserEvasionIdentities Identities { get; private set; } = new SuperuserEvasionIdentities( SuperuserNetworkHash.NewRandom() );
	public SuperuserPunishmentSettings Punishment { get; private set; } = SuperuserDefaultPunishment.Create();
	public SuperuserModuleSwitches Modules { get; private set; } = new SuperuserModuleSwitches();
	public SuperuserReportBook Reports { get; private set; } = new SuperuserReportBook();
	public SuperuserAuditLog Audit { get; private set; } = new SuperuserAuditLog();

	/// <summary>Every module's saved settings (superuser/modules/&lt;id&gt;/settings).</summary>
	public SuperuserSettingsFiles Settings { get; private set; } = new SuperuserSettingsFiles();

	/// <summary>Modules' own files (superuser/modules/&lt;id&gt;/&lt;name&gt;), written as they are asked to.</summary>
	public SuperuserModuleData ModuleData { get; private set; } = new SuperuserModuleData();

	public bool IsLoaded => _stage >= Done;

	public bool IsDirty => _ownersDirty || _ranksDirty || _ranksSave is not null || _moderationDirty || _moderationSave is not null || _punishmentDirty
		|| _modulesDirty || _reportsDirty || _identitiesDirty || _identitiesSave is not null || Settings.IsDirty || ModuleData.IsDirty || Audit.IsDirty;

	public void MarkOwners() => _ownersDirty = true;
	public void MarkRanks() => _ranksDirty = true;
	public void MarkModeration() => _moderationDirty = true;
	public void MarkPunishment() => _punishmentDirty = true;
	public void MarkModules() => _modulesDirty = true;
	public void MarkReports() => _reportsDirty = true;
	public void MarkIdentities() => _identitiesDirty = true;

	/// <summary>
	/// Whether a join found every identity place held by a banned account or a staff decision (true) or found room
	/// (false); staff hear it once each time it fills.
	/// </summary>
	public void IdentitiesFull( bool full )
	{
		if ( full && !_identitiesFullSaid )
			_warnings.Add( $"All {SuperuserEvasionIdentities.MaximumAccounts} ban-evasion identities belong to banned accounts or hold staff decisions: new joins aren't recorded for matching until some are unbanned or reset." );
		_identitiesFullSaid = full;
	}

	/// <summary>The punishment rules become <c>settings</c>: the ledger counts by their windows, and they are saved.</summary>
	public void UsePunishment( SuperuserPunishmentSettings settings )
	{
		if ( settings is null ) throw new Exception( "The punishment settings are required." );
		Punishment = settings;
		Ledger.UseWindows( settings );
		_punishmentDirty = true;
	}
	public void MarkSettings( string module ) => Settings.Mark( module );

	/// <summary>Whether <see cref="TakeWarnings"/> has anything (checked every frame without allocating).</summary>
	public bool HasWarnings => _warnings.Count > 0 || _ownersFile.HasWarnings || _ranksFile.HasWarnings || _moderationFile.HasWarnings
		|| _punishmentFile.HasWarnings || _modulesFile.HasWarnings || _reportsFile.HasWarnings || _identitiesFile.HasWarnings || Settings.HasWarnings || ModuleData.HasWarnings || Audit.HasWarnings;

	/// <summary>Everything that fell back or can't be saved since the last call, for a staff notice.</summary>
	public List<string> TakeWarnings()
	{
		var warnings = _warnings;
		_warnings = new List<string>();
		foreach ( var file in Files() ) warnings.AddRange( file.TakeWarnings() );
		warnings.AddRange( _ranksFile.TakeWarnings() );
		warnings.AddRange( _moderationFile.TakeWarnings() );
		warnings.AddRange( _identitiesFile.TakeWarnings() );
		warnings.AddRange( ModuleData.TakeWarnings() );
		warnings.AddRange( Audit.TakeWarnings() );
		return warnings;
	}

	/// <summary>Loads a little more; true once everything is loaded.</summary>
	public bool Step( SuperuserStore store, long now )
	{
		ModuleData.Attach( store, now );
		switch ( _stage )
		{
			case 0: LoadOwners( store, now ); break;
			case 1: _ranksFile.Open( store, now ); _ranksReader = RanksReader(); break;
			case 2: if ( !StepRanks( store, now ) ) return false; break;
			case 3: _moderationFile.Open( store, now ); _moderationReader = ModerationReader(); break;
			case 4: if ( !StepModeration( store, now ) ) return false; break;
			case 5: _identitiesFile.Open( store, now ); _identitiesReader = IdentitiesReader(); break;
			case 6: if ( !StepIdentities( store, now ) ) return false; break;
			case 7: LoadPunishment( store, now ); Ledger.UseWindows( Punishment ); CheckSalt( now ); break;
			case 8: LoadModules( store, now ); break;
			case 9: _reportsFile.Open( store, now ); _reportsReader = ReportsReader(); break;
			case 10: if ( !StepReports( store, now ) ) return false; break;
			case 11: Settings.Begin( store ); break;
			case 12: if ( !Settings.Step( store, now ) ) return false; break;
			case 13: Audit.Open( store, now ); break;
			case 14: if ( !Audit.Step( store, now ) ) return false; Unsaveable(); break;
			default: return true;
		}

		_stage++;
		return IsLoaded;
	}

	/// <summary>
	/// Saves the next changed kind, taking turns so one that keeps failing never holds back the others (the audit log
	/// included). The moderation ledger and the audit log save over several calls (one a frame), so no frame holds a
	/// whole large file. A kind that can't be written at all (no good copy, or a newer Superuser's) isn't tried: its
	/// change is dropped with a warning. Null when it went well or nothing needed saving, else why it failed: the kind
	/// stays changed and is tried again on a later turn. <see cref="LastKind"/> names a kind whose save just ended.
	/// </summary>
	public string SaveNext( SuperuserStore store, long now )
	{
		LastKind = "";
		if ( !IsLoaded ) return null;
		ModuleData.Attach( store, now );
		for ( var turn = 0; turn < Kinds; turn++ )
		{
			var kind = (_cursor + turn) % Kinds;
			if ( !IsChanged( kind ) ) continue;
			_cursor = (kind + 1) % Kinds;
			return SaveKind( store, kind, now );
		}

		return null;
	}

	/// <summary>The kinds with unsaved changes, the audit log aside: moderation, owners, ranks, punishment, modules, reports, settings, evasion identities.</summary>
	public List<string> ChangedKinds()
	{
		var kinds = new List<string>();
		for ( var kind = 0; kind < DocumentKinds; kind++ )
			if ( IsMarked( kind ) ) kinds.Add( KindName( kind ) );
		if ( Settings.IsDirty ) kinds.Add( SuperuserSettingsFormat.Kind );
		if ( _identitiesDirty ) kinds.Add( SuperuserEvasionIdentitiesFormat.Kind );
		return kinds;
	}

	/// <summary>
	/// The kind whose save ended (written and read back, or failed) in the last <see cref="SaveNext"/>: moderation,
	/// owners, ranks, punishment, modules, reports, settings or audit; "" when that call only moved a save along, or nothing needed saving.
	/// </summary>
	public string LastKind { get; private set; } = "";

	/// <summary>How many saves have begun: a change made now is in every save numbered above it.</summary>
	public long SavesStarted => _savesStarted;

	/// <summary>The number of the save <see cref="LastKind"/> names: it holds every change made before <see cref="SavesStarted"/> reached it.</summary>
	public long LastSaveStarted { get; private set; }

	// Changed, or a save of it under way
	bool IsChanged( int kind )
	{
		if ( kind == 0 ) return _moderationDirty || _moderationSave is not null;
		if ( kind == 2 ) return _ranksDirty || _ranksSave is not null;
		if ( kind == IdentitiesKind ) return _identitiesDirty || _identitiesSave is not null;
		return IsMarked( kind );
	}

	bool IsMarked( int kind )
	{
		switch ( kind )
		{
			case 0: return _moderationDirty;
			case 1: return _ownersDirty;
			case 2: return _ranksDirty;
			case 3: return _punishmentDirty;
			case 4: return _modulesDirty;
			case 5: return _reportsDirty;
			case 6: return Settings.IsDirty || ModuleData.IsDirty;
		}

		return Audit.IsDirty;
	}

	string SaveKind( SuperuserStore store, int kind, long now )
	{
		if ( kind == AuditKind )
		{
			LastKind = "audit";
			var failed = Audit.SaveStep( store );
			return failed is null ? null : "Couldn't save the audit log: " + failed;
		}

		if ( kind == SettingsKind )
		{
			Ended( SuperuserSettingsFormat.Kind, ++_savesStarted );
			var unsaved = Settings.Save( store, now, _warnings );
			var waiting = ModuleData.Retry( store, now );
			return unsaved ?? waiting;
		}

		if ( !CanWrite( kind ) )
		{
			Ended( KindName( kind ), ++_savesStarted );
			Clear( KindName( kind ) );
			if ( kind == 0 ) _moderationSave = null;
			if ( kind == 2 ) _ranksSave = null;
			if ( kind == IdentitiesKind ) _identitiesSave = null;
			_warnings.Add( $"A change to the {KindName( kind )} data wasn't saved: Superuser won't write it ({ErrorOf( kind )})" );
			return null;
		}

		if ( kind == 0 ) return SaveModeration( store, now );
		if ( kind == 2 ) return SaveRanks( store );
		if ( kind == IdentitiesKind ) return SaveIdentities( store );
		Ended( KindName( kind ), ++_savesStarted );
		switch ( kind )
		{
			case 1: return SaveOwners( store );
			case 3: return Save( store, _punishmentFile, SuperuserPunishmentFormat.Write( Punishment ), "punishment settings" );
			case 4: return Save( store, _modulesFile, SuperuserModulesFormat.Write( Modules ), "module switches" );
		}

		return Save( store, _reportsFile, SuperuserReportsFormat.Write( Reports ), "reports" );
	}

	void Ended( string kind, long started )
	{
		LastKind = kind;
		LastSaveStarted = started;
	}

	/// <summary>Why a change to this kind (moderation, owners, ranks, punishment, modules, reports, evasion identities) couldn't be saved, or null.</summary>
	public string WriteProblem( string kind )
	{
		for ( var index = 0; index < DocumentKinds; index++ )
			if ( KindName( index ) == kind ) return CanWrite( index ) ? null : $"Superuser won't write the {kind} data ({ErrorOf( index )})";
		if ( kind == SuperuserEvasionIdentitiesFormat.Kind ) return CanWrite( IdentitiesKind ) ? null : $"Superuser won't write the {kind} data ({ErrorOf( IdentitiesKind )})";
		return $"There is no '{kind}' data.";
	}

	static string KindName( int kind )
	{
		switch ( kind )
		{
			case 0: return SuperuserModerationFormat.Kind;
			case 1: return SuperuserOwnersFormat.Kind;
			case 2: return SuperuserRanksFormat.Kind;
			case 3: return SuperuserPunishmentFormat.Kind;
			case 4: return SuperuserModulesFormat.Kind;
			case 8: return SuperuserEvasionIdentitiesFormat.Kind;
		}

		return SuperuserReportsFormat.Kind;
	}

	bool CanWrite( int kind )
	{
		if ( kind == 0 ) return _moderationFile.CanWrite;
		if ( kind == 2 ) return _ranksFile.CanWrite;
		if ( kind == IdentitiesKind ) return _identitiesFile.CanWrite;
		return PlainFile( kind ).CanWrite;
	}

	string ErrorOf( int kind )
	{
		if ( kind == 0 ) return _moderationFile.Error;
		if ( kind == 2 ) return _ranksFile.Error;
		if ( kind == IdentitiesKind ) return _identitiesFile.Error;
		return PlainFile( kind ).Error;
	}

	SuperuserDocumentFile PlainFile( int kind )
	{
		if ( kind == 1 ) return _ownersFile;
		if ( kind == 3 ) return _punishmentFile;
		if ( kind == 4 ) return _modulesFile;
		return _reportsFile;
	}

	/// <summary>
	/// Writes one more file of <c>day</c>'s backup (every kind as loaded or last saved; a sharded kind's shards before
	/// its manifest, and no manifest after a shard failed, so a day with a manifest has its shards), then drops backups
	/// past their retention. True once this attempt is over: problems in <see cref="BackupProblem"/>, and
	/// <see cref="BackupWaiting"/> when a kind is left for a later attempt.
	/// </summary>
	public bool BackupStep( SuperuserStore store, string day )
	{
		if ( day != _backupDay ) BeginBackup( store, day );
		for ( var skip = _backupNext; skip < _backupNames.Count && _backupFailed.Contains( _backupOf[skip] ); skip++ ) _backupNext++;
		if ( _backupNext < _backupNames.Count )
		{
			WriteBackup( store, day, _backupNext );
			_backupNext++;
			return false;
		}

		_backupTexts = new List<string>();
		BackupProblem ??= SuperuserBackups.Prune( store );
		// A day that went wrong, or that a kind waits on, starts over at the next call
		if ( BackupProblem is not null || BackupWaiting ) _backupDay = "";
		return true;
	}

	/// <summary>The first problem of the backup <see cref="BackupStep"/> last finished or is writing; null when none.</summary>
	public string BackupProblem { get; private set; }

	/// <summary>
	/// Deletes audit log days older than <c>keptDays</c> (the audit.retention_days setting, by default
	/// <see cref="SuperuserAuditFormat.KeptDays"/>; always keeping that many of the newest days present), a bounded number
	/// of files a call (call it now and then; a backlog goes over several calls). Null when nothing failed, else what
	/// couldn't be removed.
	/// </summary>
	public string PruneAudit( SuperuserStore store, long now, int keptDays )
	{
		var days = Math.Clamp( keptDays, SuperuserAuditFormat.MinimumKeptDays, SuperuserAuditFormat.MaximumKeptDays );
		var folder = SuperuserDayParts.Folder( SuperuserStoragePaths.AuditDay( now, 0 ) );
		var oldestKept = SuperuserUtc.Day( now - days * 86400L );
		return SuperuserDayParts.Prune( store, folder, oldestKept, days );
	}

	/// <summary>A sharded kind waits for a save before its backup can match its manifest: the day isn't complete yet, try again later.</summary>
	public bool BackupWaiting { get; private set; }

	void WriteBackup( SuperuserStore store, string day, int index )
	{
		var file = _backupOf[index];
		var name = _backupNames[index];
		var text = _backupTexts[index];
		var failed = file is null ? SuperuserBackups.Write( store, day, name, text ) : store.Write( SuperuserBackups.Path( day, name ), text );
		if ( failed is null ) return;
		BackupProblem ??= $"Couldn't back up {name}: {failed}";
		if ( file is null ) return;
		// The rest of this kind waits for the next attempt; a manifest cut short mustn't mark the day complete either
		_backupFailed.Add( file );
		var manifest = SuperuserBackups.Path( day, file.Manifest.Name );
		if ( !store.Delete( manifest ) ) BackupProblem += $" The incomplete {manifest} couldn't be removed.";
	}

	// The texts as they are now: later saves don't change what this day's backup holds
	void BeginBackup( SuperuserStore store, string day )
	{
		_backupDay = day;
		_backupNext = 0;
		BackupProblem = null;
		BackupWaiting = false;
		_backupNames = new List<string>();
		_backupTexts = new List<string>();
		_backupOf = new List<SuperuserShardedFile>();
		_backupFailed = new List<SuperuserShardedFile>();
		foreach ( var file in Files() )
			if ( file.Text is not null ) AddBackup( file.Name, file.Text, null );
		BackupSharded( store, day, _ranksFile );
		BackupSharded( store, day, _moderationFile );
		// Ban-evasion identities stay out: their salt and hashes would make every backup a copy of pseudonymous IP data
	}

	// A day whose manifest backup reads is complete; else its shards are (re)written, then the manifest. A kind whose
	// shards don't match its manifest yet (a fallback load not saved) waits
	void BackupSharded( SuperuserStore store, string day, SuperuserShardedFile file )
	{
		var manifest = file.Manifest;
		if ( manifest.Text is null ) return;
		if ( SuperuserDocumentFormat.Read( store.Read( SuperuserBackups.Path( day, manifest.Name ) ), manifest.Kind, manifest.Schema ).Document is not null ) return;
		if ( !file.CanBackUp )
		{
			BackupWaiting = true;
			return;
		}

		var names = new List<string>();
		var texts = new List<string>();
		file.BackupShards( names, texts );
		for ( var i = 0; i < names.Count; i++ ) AddBackup( names[i], texts[i], file );
		AddBackup( manifest.Name, manifest.Text, file );
	}

	void AddBackup( string name, string text, SuperuserShardedFile file )
	{
		_backupNames.Add( name );
		_backupTexts.Add( text );
		_backupOf.Add( file );
	}

	List<SuperuserDocumentFile> Files()
	{
		var files = new List<SuperuserDocumentFile> { _ownersFile, _punishmentFile, _modulesFile, _reportsFile };
		files.AddRange( Settings.Files() );
		return files;
	}

	// One step of the ledger's save (see SuperuserModerationSave); its flag is cleared when the save begins, so a change
	// made during it is saved by the next one. Pruned records go first to archive files named after the generation
	// about to be saved and the day of the first save that had some to archive, kept until a save succeeds (a retry
	// after midnight rewrites the same files); they are forgotten only once that ledger is saved too.
	string SaveModeration( SuperuserStore store, long now )
	{
		if ( _moderationSave is null )
		{
			_moderationDirty = false;
			_moderationStarted = ++_savesStarted;
			if ( _archiveTime == 0 && Ledger.PendingPruned().Count > 0 ) _archiveTime = now;
			try
			{
				_moderationSave = new SuperuserModerationSave( Ledger, _moderationFile, _archiveTime == 0 ? now : _archiveTime );
			}
			catch ( Exception e )
			{
				_moderationDirty = true;
				Ended( SuperuserModerationFormat.Kind, _moderationStarted );
				return "Couldn't save the moderation: " + e.Message;
			}
		}

		var save = _moderationSave;
		var failed = save.Step( store );
		if ( failed is null && !save.IsDone ) return null;
		_moderationSave = null;
		Ended( SuperuserModerationFormat.Kind, _moderationStarted );
		if ( failed is not null )
		{
			_moderationDirty = true;
			return failed;
		}

		_archiveTime = 0;
		if ( save.Archived == 0 ) return null;
		var refused = Ledger.ConfirmArchived( save.Archived );
		return refused is null ? null : "The moderation archive couldn't be confirmed: " + refused;
	}

	// One step of the ranks' save (see SuperuserRanksSave), flagged like the ledger's
	string SaveRanks( SuperuserStore store )
	{
		if ( _ranksSave is null )
		{
			_ranksDirty = false;
			_ranksStarted = ++_savesStarted;
			try
			{
				_ranksSave = new SuperuserRanksSave( Ranks, _ranksFile );
			}
			catch ( Exception e )
			{
				_ranksDirty = true;
				Ended( SuperuserRanksFormat.Kind, _ranksStarted );
				return "Couldn't save the ranks: " + e.Message;
			}
		}

		var save = _ranksSave;
		var failed = save.Step( store );
		if ( failed is null && !save.IsDone ) return null;
		_ranksSave = null;
		Ended( SuperuserRanksFormat.Kind, _ranksStarted );
		if ( failed is null ) return null;
		_ranksDirty = true;
		return failed;
	}

	// One step of the identities' save (see SuperuserEvasionIdentitiesSave), flagged like the ledger's
	string SaveIdentities( SuperuserStore store )
	{
		if ( _identitiesSave is null )
		{
			_identitiesDirty = false;
			_identitiesStarted = ++_savesStarted;
			try
			{
				_identitiesSave = new SuperuserEvasionIdentitiesSave( Identities, _identitiesFile );
			}
			catch ( Exception e )
			{
				_identitiesDirty = true;
				Ended( SuperuserEvasionIdentitiesFormat.Kind, _identitiesStarted );
				return "Couldn't save the evasion identities: " + e.Message;
			}
		}

		var save = _identitiesSave;
		var failed = save.Step( store );
		if ( failed is null && !save.IsDone ) return null;
		_identitiesSave = null;
		Ended( SuperuserEvasionIdentitiesFormat.Kind, _identitiesStarted );
		if ( failed is null ) return null;
		_identitiesDirty = true;
		return failed;
	}

	string SaveOwners( SuperuserStore store )
	{
		var failed = Save( store, _ownersFile, SuperuserOwnersFormat.Write( Owners ), "owners" );
		if ( failed is null && _importPending && store.Delete( SuperuserStoragePaths.OwnersImport ) ) _importPending = false;
		return failed;
	}

	// Saves one kind and clears its changed flag on success
	string Save( SuperuserStore store, SuperuserDocumentFile file, JsonObject data, string what )
	{
		var failed = file.Save( store, data );
		if ( failed is not null ) return $"Couldn't save the {what}: {failed}";
		Clear( file.Kind );
		return null;
	}

	void Clear( string kind )
	{
		switch ( kind )
		{
			case "moderation": _moderationDirty = false; break;
			case "owners": _ownersDirty = false; break;
			case "ranks": _ranksDirty = false; break;
			case "punishment": _punishmentDirty = false; break;
			case "modules": _modulesDirty = false; break;
			case "reports": _reportsDirty = false; break;
			case "evasion-identities": _identitiesDirty = false; break;
		}
	}

	void LoadOwners( SuperuserStore store, long now )
	{
		_ownersFile.Open( store, now );
		for ( var i = 0; i < MaximumRejects && _ownersFile.Document is not null; i++ )
		{
			try
			{
				Owners = SuperuserOwnersFormat.Read( _ownersFile.Document.Data );
				break;
			}
			catch ( Exception e )
			{
				_ownersFile.Reject( store, e.Message, now );
			}
		}

		Import( store );
	}

	// A hand-written superuser/owners.json (the owners envelope) is added to the owners and removed once saved
	void Import( SuperuserStore store )
	{
		var text = store.Read( SuperuserStoragePaths.OwnersImport );
		if ( text is null ) return;
		var read = SuperuserDocumentFormat.Read( text, SuperuserOwnersFormat.Kind, SuperuserOwnersFormat.Schema );
		try
		{
			if ( read.Document is null ) throw new Exception( read.Error );
			var added = 0;
			foreach ( var id in SuperuserOwnersFormat.Read( read.Document.Data ).Ids() )
			{
				if ( Owners.Contains( id ) ) continue;
				Owners.Add( id );
				added++;
			}

			_ownersDirty = true;
			_importPending = true;
			_warnings.Add( $"Added {added} owner(s) from {SuperuserStoragePaths.OwnersImport}." );
		}
		catch ( Exception e )
		{
			_warnings.Add( $"{SuperuserStoragePaths.OwnersImport} wasn't imported ({e.Message}); it was left as it is." );
		}
	}

	SuperuserRanksReader RanksReader() => _ranksFile.Data is null ? null : new SuperuserRanksReader( _ranksFile );

	SuperuserModerationReader ModerationReader() => _moderationFile.Data is null ? null : new SuperuserModerationReader( _moderationFile );

	SuperuserEvasionIdentitiesReader IdentitiesReader() => _identitiesFile.Data is null ? null : new SuperuserEvasionIdentitiesReader( _identitiesFile );
	SuperuserReportsReader ReportsReader() => _reportsFile.Document is null ? null : new SuperuserReportsReader( _reportsFile.Document.Data );

	bool StepReports( SuperuserStore store, long now )
	{
		if ( _reportsReader is null ) return true;
		if ( !_reportsReader.Step() ) return false;
		if ( _reportsReader.Error is null ) Reports = _reportsReader.Book;
		else if ( _reportsFile.Reject( store, _reportsReader.Error, now ) )
		{
			_reportsReader = ReportsReader();
			return false;
		}

		_reportsReader = null;
		return true;
	}

	// No file yet: the new salt is saved right away, so hashes made from now on keep matching after a restart
	bool StepIdentities( SuperuserStore store, long now )
	{
		if ( _identitiesReader is null )
		{
			_identitiesDirty = _identitiesFile.CanWrite;
			return true;
		}

		if ( !_identitiesReader.Step() ) return false;
		if ( _identitiesReader.Error is null )
		{
			Identities = _identitiesReader.Identities;
			_identitiesDirty = _identitiesFile.NeedsSave;
		}
		else if ( _identitiesFile.Reject( store, _identitiesReader.Error, now ) )
		{
			_identitiesReader = IdentitiesReader();
			return false;
		}

		_identitiesReader = null;
		_identitiesFile.Loaded();
		return true;
	}

	bool StepRanks( SuperuserStore store, long now )
	{
		if ( _ranksReader is null ) return true;
		if ( !_ranksReader.Step() ) return false;
		if ( _ranksReader.Error is null )
		{
			Ranks = _ranksReader.Ranks;
			_ranksDirty = _ranksFile.NeedsSave;
		}
		else if ( _ranksFile.Reject( store, _ranksReader.Error, now ) )
		{
			_ranksReader = RanksReader();
			return false;
		}

		_ranksReader = null;
		_ranksFile.Loaded();
		return true;
	}

	bool StepModeration( SuperuserStore store, long now )
	{
		if ( _moderationReader is null ) return true;
		if ( !_moderationReader.Step() ) return false;
		if ( _moderationReader.Error is null )
		{
			Ledger = _moderationReader.Ledger;
			_moderationDirty = _moderationFile.NeedsSave;
		}
		else if ( _moderationFile.Reject( store, _moderationReader.Error, now ) )
		{
			_moderationReader = ModerationReader();
			return false;
		}

		_moderationReader = null;
		_moderationFile.Loaded();
		return true;
	}

	// Told to staff at every start while IP bans made under a lost salt are in force
	void CheckSalt( long now )
	{
		var stale = UseCurrentSalt( now );
		if ( stale is not null ) _warnings.Add( stale );
	}

	/// <summary>
	/// IP bans match only under the address salt they were made with, and a lost and remade salt (the identities file
	/// gone or reset) makes them match nothing. Null when the ledger's salt check is the current salt's, or became it
	/// because no IP ban in force depends on the old one (the moderation is then saved again); else, in plain words, how
	/// many IP bans in force were made under the old salt (new IP bans wait until they are lifted, so one check covers all).
	/// </summary>
	public string UseCurrentSalt( long now )
	{
		var current = SuperuserModerationLedger.SaltCheckOf( Identities.Salt );
		if ( current == "" || Ledger.SaltCheck == current ) return null;
		var stale = Ledger.SaltCheck == "" ? 0 : Ledger.IpBansInForce( now );
		if ( stale > 0 )
			return $"{stale} IP ban(s) in force were made with an address salt this server no longer has (the ban-evasion identities were lost or reset), so they match no address; lift them, then ban again with /banip.";
		Ledger.UseSaltCheck( current );
		if ( WriteProblem( SuperuserModerationFormat.Kind ) is null ) MarkModeration();
		return null;
	}

	void LoadPunishment( SuperuserStore store, long now )
	{
		_punishmentFile.Open( store, now );
		for ( var i = 0; i < MaximumRejects && _punishmentFile.Document is not null; i++ )
		{
			try
			{
				Punishment = SuperuserPunishmentFormat.Read( _punishmentFile.Document.Data );
				return;
			}
			catch ( Exception e )
			{
				_punishmentFile.Reject( store, e.Message, now );
			}
		}
	}

	void LoadModules( SuperuserStore store, long now )
	{
		_modulesFile.Open( store, now );
		for ( var i = 0; i < MaximumRejects && _modulesFile.Document is not null; i++ )
		{
			try
			{
				Modules = SuperuserModulesFormat.Read( _modulesFile.Document.Data );
				return;
			}
			catch ( Exception e )
			{
				_modulesFile.Reject( store, e.Message, now );
			}
		}
	}

	// A kind left without a good copy runs on its defaults and refuses every save: say so once
	void Unsaveable()
	{
		for ( var kind = 0; kind < DocumentKinds; kind++ )
			if ( !CanWrite( kind ) ) _warnings.Add( $"Superuser is running without saved {KindName( kind )} data and won't save it: {ErrorOf( kind )}" );
		if ( !CanWrite( IdentitiesKind ) ) _warnings.Add( $"Superuser is running without saved {KindName( IdentitiesKind )} data and won't save it: {ErrorOf( IdentitiesKind )}" );
		foreach ( var file in Settings.Files() )
			if ( !file.CanWrite ) _warnings.Add( $"Superuser is running without the saved {file.Name} and won't save it: {file.Error}" );
	}
}

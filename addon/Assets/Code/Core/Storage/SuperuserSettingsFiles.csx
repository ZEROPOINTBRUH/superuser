/// <summary>
/// Every module's saved settings, one A/B document per module (superuser/modules/&lt;id&gt;/settings.a.json and .b.json).
/// Loaded at start one module a step (every folder under superuser/modules that has a settings file, whether the
/// module is installed or not); a module seen for the first time starts empty, its file made on its first save. A
/// module whose file can't be read runs on defaults and refuses changes (<see cref="WriteProblem"/>).
/// </summary>
public sealed class SuperuserSettingsFiles
{
	public const string Folder = "superuser/modules";
	// Reserved module namespace, separate from module settings, presets and rank overrides.
	public const string GameModule = "superuser.game";
	const string FileName = "settings";
	const int MaximumRejects = 40;

	Dictionary<string, SuperuserSettingValues> _modules = new Dictionary<string, SuperuserSettingValues>();
	Dictionary<string, SuperuserDocumentFile> _files = new Dictionary<string, SuperuserDocumentFile>();
	HashSet<string> _opened = new HashSet<string>();
	HashSet<string> _dirty = new HashSet<string>();
	List<string> _pending = new List<string>();
	int _next;

	public bool IsDirty => _dirty.Count > 0;

	public bool HasWarnings
	{
		get
		{
			foreach ( var file in _files.Values )
				if ( file.HasWarnings ) return true;
			return false;
		}
	}

	/// <summary>The data path base of a module's settings file: superuser/modules/canticheat/settings.</summary>
	public static string BasePath( string module ) => $"{Folder}/{module}/{FileName}";

	/// <summary>Finds the modules that have saved settings; then call <see cref="Step"/> until it returns true.</summary>
	public void Begin( SuperuserStore store )
	{
		_pending = new List<string>();
		_next = 0;
		var folders = store.Folders( Folder );
		for ( var i = 0; i < folders.Count && i < SuperuserBackups.MaximumListed; i++ )
		{
			var id = folders[i];
			if ( !SuperuserKey.IsValid( id ) || _pending.Count >= SuperuserModuleSwitches.MaximumModules ) continue;
			var names = store.Files( Folder + "/" + id );
			if ( names.Contains( FileName + ".a.json" ) || names.Contains( FileName + ".b.json" ) ) _pending.Add( id );
		}

		_pending.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
	}

	/// <summary>Loads one module's settings; true once every one is loaded.</summary>
	public bool Step( SuperuserStore store, long now )
	{
		if ( _next >= _pending.Count ) return true;
		var id = _pending[_next];
		_next++;
		var file = File( id );
		Open( store, id, file, now );
		for ( var i = 0; i < MaximumRejects && file.Document is not null; i++ )
		{
			try
			{
				_modules[id] = SuperuserSettingsFormat.Read( file.Document.Data );
				break;
			}
			catch ( Exception e )
			{
				file.Reject( store, e.Message, now );
			}
		}

		return _next >= _pending.Count;
	}

	/// <summary>A module's settings, made empty when it has none yet. Throws on a malformed id or past the module cap.</summary>
	public SuperuserSettingValues Module( string id )
	{
		if ( _modules.ContainsKey( id ) ) return _modules[id];
		if ( !SuperuserKey.IsValid( id ) ) throw new Exception( $"Module id '{id}' must be a lowercase key." );
		if ( _modules.Count >= SuperuserModuleSwitches.MaximumModules ) throw new Exception( $"At most {SuperuserModuleSwitches.MaximumModules} modules keep settings." );
		var settings = new SuperuserSettingValues();
		_modules[id] = settings;
		File( id );
		return settings;
	}

	/// <summary>A module's settings, or null when it has none (reads never make one).</summary>
	public SuperuserSettingValues Find( string id ) => id is not null && _modules.ContainsKey( id ) ? _modules[id] : null;

	/// <summary>One explicit game setting only; never substitute a default for a missing or obsolete value.</summary>
	public string GameValue( SuperuserSettingDefinition definition )
	{
		var saved = Find( GameModule );
		if ( saved is null || definition is null || definition.Kind == "text" || definition.Kind == "list" ) return null;
		var value = saved.Value( definition.Key );
		if ( value is null || definition.Refusal( value ) is not null ) return null;
		return definition.Canonical( value );
	}

	/// <summary>Journal a confirmed change through the normal settings save, backup and recovery path.</summary>
	public static SuperuserJournalChange GameChange( string key, string value )
	{
		var change = SuperuserModuleChanges.Setting( GameModule, new List<string> { key }, new List<string> { "" }, new List<string> { value } );
		return SuperuserJournalChange.ModuleState( change );
	}

	public void Mark( string id ) => _dirty.Add( id );

	/// <summary>Why a change to this module's settings couldn't be saved, or null.</summary>
	public string WriteProblem( string id )
	{
		if ( !SuperuserKey.IsValid( id ) ) return $"Module id '{id}' must be a lowercase key.";
		if ( !_files.ContainsKey( id ) || !_opened.Contains( id ) || _files[id].CanWrite ) return null;
		return $"Superuser won't write the settings of {id} ({_files[id].Error})";
	}

	/// <summary>Saves every changed module (each file small). Null when all saved, else the first problem; those stay changed.</summary>
	public string Save( SuperuserStore store, long now, List<string> warnings )
	{
		string failed = null;
		foreach ( var id in _dirty.ToList() )
		{
			var file = File( id );
			if ( !_opened.Contains( id ) ) Open( store, id, file, now );
			if ( !file.CanWrite )
			{
				_dirty.Remove( id );
				warnings.Add( $"A change to the settings of {id} wasn't saved: Superuser won't write it ({file.Error})" );
				continue;
			}

			var problem = file.Save( store, SuperuserSettingsFormat.Write( _modules[id] ) );
			if ( problem is null ) _dirty.Remove( id );
			else failed ??= $"Couldn't save the settings of {id}: {problem}";
		}

		return failed;
	}

	/// <summary>The opened files, for backups and warnings.</summary>
	public List<SuperuserDocumentFile> Files()
	{
		var files = new List<SuperuserDocumentFile>();
		foreach ( var id in _opened ) files.Add( _files[id] );
		return files;
	}

	SuperuserDocumentFile File( string id )
	{
		if ( !_files.ContainsKey( id ) ) _files[id] = new SuperuserDocumentFile( SuperuserSettingsFormat.Kind, SuperuserSettingsFormat.Schema, BasePath( id ) );
		return _files[id];
	}

	void Open( SuperuserStore store, string id, SuperuserDocumentFile file, long now )
	{
		file.Open( store, now );
		_opened.Add( id );
	}
}

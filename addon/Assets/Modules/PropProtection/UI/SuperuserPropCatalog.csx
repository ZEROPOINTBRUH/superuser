/// <summary>One local picker snapshot. Keys are spawner Data or the tool type, never the displayed name.</summary>
public sealed class SuperuserPropCatalog
{
	const int MaximumItems = 16384;
	const int MaximumLists = 256;
	const int MaximumListEntries = 4096;
	const int MaximumMounts = 64;
	const int MaximumTools = 512;
	const int MaximumKeyLength = 256;
	const int PerFrame = 192;
	const long SliceTicks = 10000;

	public List<SuperuserPropAsset> Items { get; private set; } = new List<SuperuserPropAsset>();
	public bool Ready { get; private set; }

	string _kind;
	HashSet<string> _keys = new HashSet<string>();
	List<SpawnlistResource> _lists;
	int _list;
	int _entry;
	string _listTitle;
	string _heading;
	List<string> _paths;
	List<string> _folders;
	int _folder;
	string _prefix;
	List<ScriptedEntity> _entities;
	List<ToolMode> _tools;
	Sandbox.Mounting.MountInfo[] _mounts;
	int _mount;
	List<Sandbox.Mounting.ResourceLoader> _loaders;
	string _game;
	int _next;

	/// <summary>Start a models, entities or tools catalog without scanning anything until it is visible.</summary>
	public SuperuserPropCatalog( string kind )
	{
		_kind = kind;
	}

	/// <summary>Advance one visible frame. Each source is listed once, then consumed in bounded slices.</summary>
	public void Update()
	{
		if ( Ready ) return;
		var until = DateTime.UtcNow.Ticks + SliceTicks;
		if ( Items.Count >= MaximumItems ) Finish();
		else if ( _kind == "tools" ) Tools( until );
		else if ( _lists is null ) _lists = SpawnlistResource.GetVisible().Take( MaximumLists ).ToList();
		else if ( _list < _lists.Count ) Spawnlists( until );
		else if ( _mounts is not null ) Mounts( until );
		else if ( _kind == "entities" ) Entities( until );
		else Models( until );
	}

	void Finish()
	{
		Ready = true;
		_keys = null;
		_lists = null;
		_paths = null;
		_folders = null;
		_entities = null;
		_tools = null;
		_mounts = null;
		_loaders = null;
	}

	// Prefer the spawn menu's authored titles and headings to names derived from the mounted files.
	void Spawnlists( long until )
	{
		for ( int i = 0; i < PerFrame && _list < _lists.Count; i++ )
		{
			SpawnlistResource list = _lists[_list];
			if ( list.Items is null || _entry >= list.Items.Count || _entry >= MaximumListEntries )
			{
				_list++;
				_entry = 0;
				continue;
			}
			if ( _entry == 0 )
			{
				_listTitle = list.DisplayName;
				_heading = Sandbox.InventorySection.Localize( list.Description );
			}
			var entry = list.Items[_entry++];
			if ( entry is null ) continue;
			if ( entry.Kind == SpawnlistItemKind.Title ) _heading = Sandbox.InventorySection.Localize( entry.Title );
			else if ( entry.Kind == SpawnlistItemKind.Item )
			{
				var ident = entry.GetIdent();
				if ( string.IsNullOrEmpty( ident ) ) continue;
				var colon = ident.IndexOf( ':' );
				if ( colon <= 0 ) continue;
				var type = ident.Substring( 0, colon );
				if ( _kind == "models" ? type != "prop" && type != "mount" : type != "prefab" && type != "mountprefab" ) continue;
				var key = ident.Substring( colon + 1 );
				if ( Accept( key ) ) Add( key, entry.Title, _listTitle, _heading, list.Icon );
			}
			if ( DateTime.UtcNow.Ticks >= until ) break;
		}
	}

	// FindFile materializes its entire answer before returning. Never walk the mounted root in one frame.
	void Models( long until )
	{
		if ( _folders is null )
		{
			_folders = FileSystem.Mounted.FindDirectory( "models", "*", false ).Take( MaximumItems ).ToList();
			_prefix = "models/";
			_paths = FileSystem.Mounted.FindFile( "models", "*.vmdl_c", false ).Take( MaximumItems ).ToList();
			return;
		}
		if ( _next >= _paths.Count )
		{
			if ( _folder >= _folders.Count )
			{
				_mounts = Sandbox.Mounting.Directory.GetAll();
				return;
			}
			var folder = _folders[_folder++];
			_prefix = "models/" + folder + "/";
			var subtree = folder.Contains( '/' );
			if ( !subtree )
			{
				foreach ( var child in FileSystem.Mounted.FindDirectory( _prefix, "*", false ) )
				{
					if ( _folders.Count >= MaximumItems ) break;
					_folders.Add( folder + "/" + child );
				}
			}
			_paths = FileSystem.Mounted.FindFile( _prefix, "*.vmdl_c", subtree ).Take( MaximumItems - Items.Count ).ToList();
			_next = 0;
			return;
		}
		var end = Math.Min( _paths.Count, _next + PerFrame );
		while ( _next < end )
		{
			var path = _prefix + _paths[_next++];
			path = path.Substring( 0, path.Length - 2 );
			if ( Accept( path ) ) Add( path, "", "Installed", Folder( path ), "inventory_2" );
			if ( DateTime.UtcNow.Ticks >= until ) break;
		}
	}

	// Sandbox owns the registry, including Workshop entities outside entities/. Collect via its public
	// filter, returning false to avoid rendering or sorting a second spawn menu.
	void Entities( long until )
	{
		if ( _entities is null )
		{
			_entities = new List<ScriptedEntity>();
			var source = new Sandbox.EntityListLocal();
			System.Func<ScriptedEntity, bool> collect = entity =>
			{
				if ( _entities.Count < MaximumItems ) _entities.Add( entity );
				return false;
			};
			source.Where = collect;
			source.LanguageChanged();
			source.Delete( true );
			return;
		}
		var end = Math.Min( _entities.Count, _next + PerFrame );
		while ( _next < end )
		{
			var entity = _entities[_next++];
			if ( Accept( entity.ResourcePath ) ) Entity( entity );
			if ( DateTime.UtcNow.Ticks >= until ) break;
		}
		if ( _next >= _entities.Count ) _mounts = Sandbox.Mounting.Directory.GetAll();
	}

	void Entity( ScriptedEntity entity )
	{
		var category = SpawnMenuCategory.Title( SpawnMenuCategory.Root( entity.Category ) );
		var source = Sandbox.InventorySection.Localize( category );
		var section = SpawnMenuCategory.Section( entity.Category );
		if ( !string.IsNullOrEmpty( section ) ) source += " / " + Sandbox.InventorySection.Localize( section );
		Add( entity.ResourcePath, entity.Title, source, Sandbox.InventorySection.Localize( entity.Description ), "category" );
	}

	// A mounted game may still be waiting for its first use. Never start indexing it or build its prefabs here.
	void Mounts( long until )
	{
		if ( _loaders is null )
		{
			while ( _mount < _mounts.Length && _mount < MaximumMounts )
			{
				var info = _mounts[_mount++];
				if ( !info.Mounted ) continue;
				var game = Sandbox.Mounting.Directory.Get( info.Ident );
				if ( game is null || !game.IsIndexed ) continue;
				_game = info.Title;
				var type = _kind == "models" ? Sandbox.Mounting.ResourceType.Model : Sandbox.Mounting.ResourceType.PrefabFile;
				_loaders = game.GetAll( type ).Take( MaximumItems ).ToList();
				_next = 0;
				return;
			}
			Finish();
			return;
		}
		var end = Math.Min( _loaders.Count, _next + PerFrame );
		while ( _next < end )
		{
			Sandbox.Mounting.ResourceLoader loader = _loaders[_next++];
			if ( loader.Flags.Contains( Sandbox.Mounting.ResourceFlags.DeveloperOnly ) ) continue;
			var path = loader.Path;
			if ( !Accept( path ) ) continue;
			var title = _kind == "entities" ? MountedPrefabs.Title( path ) : "";
			Add( path, title, _game, Folder( path ), _kind == "entities" ? "category" : "inventory_2" );
			if ( DateTime.UtcNow.Ticks >= until ) return;
		}
		if ( _next >= _loaders.Count ) _loaders = null;
	}

	// Sandbox creates every concrete mode on the toolgun, including inactive modes from installed addons.
	// The live modes supply localized titles and hints; TypeDescription only exposes ToString to scripts.
	void Tools( long until )
	{
		if ( _tools is null && _paths is null )
		{
			var gun = Player.FindLocalWeapon<Toolgun>();
			if ( gun is not null ) _tools = gun.GetComponents<ToolMode>( true ).Take( MaximumTools ).ToList();
			if ( _tools is null || _tools.Count == 0 ) ListToolTypes();
			return;
		}
		var count = _paths is null ? _tools.Count : _paths.Count;
		var end = Math.Min( count, _next + PerFrame );
		while ( _next < end )
		{
			if ( _paths is not null )
			{
				string key = _paths[_next++];
				var name = key.EndsWith( "Tool" ) ? key.Substring( 0, key.Length - 4 ) : key;
				if ( Accept( key ) ) Add( key, name.ToTitleCase(), "Toolgun", "", "build" );
			}
			else
			{
				ToolMode tool = _tools[_next++];
				if ( !tool.IsValid() || tool.TypeDescription is null ) continue;
				var key = tool.TypeDescription.ToString();
				if ( Accept( key ) ) Add( key, tool.Name, "Toolgun", Sandbox.InventorySection.Localize( tool.Description ), "build" );
			}
			if ( DateTime.UtcNow.Ticks >= until ) return;
		}
		if ( _next >= count ) Finish();
	}

	// A spectator may not have a toolgun. Exclude Sandbox's abstract base classes and open generics.
	void ListToolTypes()
	{
		_paths = new List<string>();
		foreach ( var type in TypeLibrary.GetTypes<ToolMode>().Take( MaximumTools ) )
		{
			var key = type.ToString();
			if ( key == "ToolMode" || key == "BaseConstraintToolMode" || key == "BaseLengthConstraintTool" || key.Contains( '`' ) ) continue;
			_paths.Add( key );
		}
	}

	bool Accept( string key )
	{
		if ( Items.Count >= MaximumItems || string.IsNullOrWhiteSpace( key ) || key.Length > MaximumKeyLength ) return false;
		if ( key.Contains( ',' ) || key.Contains( ';' ) || key.Contains( '\n' ) || key.Contains( '\r' ) || key.Contains( '*' ) ) return false;
		return _keys.Add( key.ToLowerInvariant() );
	}

	void Add( string key, string title, string source, string summary, string icon )
	{
		title = Sandbox.InventorySection.Localize( title );
		if ( string.IsNullOrWhiteSpace( title ) )
		{
			var name = key.Substring( key.LastIndexOf( '/' ) + 1 );
			var extension = name.IndexOf( '.' );
			if ( extension > 0 && key.Contains( '/' ) ) name = name.Substring( 0, extension );
			title = name.Replace( '_', ' ' ).Replace( '-', ' ' ).ToTitleCase();
		}
		var asset = new SuperuserPropAsset( key, title );
		asset.Source = source ?? "";
		if ( !key.StartsWith( "mount://" ) && (key.EndsWith( ".vmdl" ) || key.EndsWith( ".sent" ) || key.EndsWith( ".prefab" )) )
			asset.Thumb = "thumb:" + key;
		asset.Summary = summary ?? "";
		asset.Icon = string.IsNullOrEmpty( icon ) ? "category" : icon;
		Items.Add( asset );
	}

	static string Folder( string path )
	{
		var end = path.LastIndexOf( '/' );
		var start = path.StartsWith( "mount://" ) ? path.IndexOf( '/', 8 ) + 1 : 0;
		return end > start ? path.Substring( start, end - start ) : "";
	}
}

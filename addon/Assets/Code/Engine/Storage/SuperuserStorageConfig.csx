/// <summary>One editable set of live settings, including rank overrides and presets. Never expose the inactive A/B copy as a second set of defaults.</summary>
public sealed class SuperuserStorageConfig
{
	Dictionary<string, SuperuserDocument> _modules = new Dictionary<string, SuperuserDocument>();
	string _saved;
	bool _dirty;

	public void Put( string id, string text )
	{
		var read = SuperuserDocumentFormat.Read( text, SuperuserSettingsFormat.Kind, SuperuserSettingsFormat.Schema );
		if ( read.Document is null ) throw new Exception( $"Settings for {id}: {read.Error}" );
		if ( _modules.ContainsKey( id ) && _modules[id].Generation >= read.Document.Generation ) return;
		SuperuserSettingsFormat.Read( read.Document.Data );
		_modules[id] = read.Document;
		_dirty = true;
	}

	public void Load( SuperuserStore disk, string path, SuperuserStore memory )
	{
		var text = disk.Read( path );
		try
		{
			Decode( text );
		}
		catch ( Exception e )
		{
			if ( text is not null ) SuperuserBufferedStore.Quarantine( disk, path, text, e.Message );
			if ( e.Message.StartsWith( "Unsupported" ) ) throw new Exception( e.Message );
			text = disk.Read( path + ".bak" );
			if ( text is null ) throw new Exception( $"Cannot recover {path}: {e.Message}" );
			Decode( text );
			_dirty = true;
		}
		_saved = text;
		foreach ( var id in _modules.Keys )
		{
			var problem = memory.Write( SuperuserSettingsFiles.BasePath( id ) + ".a.json", SuperuserDocumentFormat.Write( _modules[id] ) );
			if ( problem is not null ) throw new Exception( problem );
		}
	}

	void Decode( string text )
	{
		var json = SuperuserJson.Parse( text );
		if ( SuperuserJson.Long( json, "v", "config" ) != 1 ) throw new Exception( "Unsupported config.json version." );
		SuperuserJson.Fields( json, "v,modules", "config" );
		var modules = SuperuserJson.Array( json, "modules", SuperuserModuleSwitches.MaximumModules, "config" );
		_modules.Clear();
		for ( var i = 0; i < modules.Count; i++ )
		{
			var item = SuperuserJson.Item( modules, i, "config" );
			SuperuserJson.Fields( item, "id,generation,settings", "config" );
			var id = SuperuserJson.Text( item, "id", SuperuserKey.MaximumLength, "config" );
			if ( !SuperuserKey.IsValid( id ) || _modules.ContainsKey( id ) ) throw new Exception( $"Duplicate or invalid settings module: {id}." );
			var data = SuperuserJson.Object( item, "settings", id );
			SuperuserSettingsFormat.Read( data );
			_modules[id] = new SuperuserDocument( SuperuserSettingsFormat.Kind, SuperuserSettingsFormat.Schema, SuperuserJson.Long( item, "generation", id ), data );
		}
	}

	public string Save( SuperuserStore disk, string path )
	{
		if ( !_dirty && _saved is not null ) return null;
		var json = new JsonObject();
		json["v"] = JsonValue.Create( 1 );
		var modules = new JsonArray();
		foreach ( var id in _modules.Keys )
		{
			var item = new JsonObject();
			item["id"] = JsonValue.Create( id );
			item["generation"] = JsonValue.Create( _modules[id].Generation );
			item["settings"] = _modules[id].Data.DeepClone();
			modules.Add( item );
		}
		json["modules"] = modules;
		var text = json.ToJsonString();
		if ( text.Length > SuperuserJson.MaximumLength ) return "config.json exceeds the settings file limit.";
		var failed = SuperuserBufferedStore.Verified( disk, path + ".bak", _saved ?? text ) ?? SuperuserBufferedStore.Verified( disk, path, text );
		if ( failed is not null ) return failed;
		_saved = text;
		_dirty = false;
		return null;
	}
}

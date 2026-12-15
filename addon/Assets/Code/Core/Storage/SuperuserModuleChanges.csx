/// <summary>
/// The journal's changes to modules' saved state, as the JSON a journal file holds (see <see cref="SuperuserJournalChange"/>):
/// settings ({"type":"setting","module","sets":[{"key","rank","value"}]}, rank "" for the server value, no value to
/// remove it), presets ({"type":"preset","module","name","values":[{"key","value"}]}, no values to delete it) and module
/// files ({"type":"data","module","name","generation","json"}, no json to delete it). Applying one twice changes nothing more.
/// </summary>
public static class SuperuserModuleChanges
{
	public const string SettingType = "setting";
	public const string PresetType = "preset";
	public const string DataType = "data";

	/// <summary>Server values and rank overrides of one module, all applied or none; a null value removes it.</summary>
	public static JsonObject Setting( string module, List<string> keys, List<string> ranks, List<string> values )
	{
		var sets = new JsonArray();
		for ( var i = 0; i < keys.Count; i++ )
		{
			var json = new JsonObject();
			json["key"] = JsonValue.Create( keys[i] );
			json["rank"] = JsonValue.Create( ranks[i] );
			if ( values[i] is not null ) json["value"] = JsonValue.Create( values[i] );
			sets.Add( json );
		}

		var root = Root( SettingType, module );
		root["sets"] = sets;
		return root;
	}

	/// <summary>Saves a preset of the module's settings; <c>values</c> null deletes it.</summary>
	public static JsonObject Preset( string module, string name, Dictionary<string, string> values )
	{
		var root = Root( PresetType, module );
		root["name"] = JsonValue.Create( name );
		if ( values is null ) return root;
		var items = new JsonArray();
		var keys = values.Keys.ToList();
		keys.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		foreach ( var key in keys )
		{
			var json = new JsonObject();
			json["key"] = JsonValue.Create( key );
			json["value"] = JsonValue.Create( values[key] );
			items.Add( json );
		}

		root["values"] = items;
		return root;
	}

	/// <summary>A module file written as <c>generation</c> (<c>json</c> null deletes it).</summary>
	public static JsonObject Data( string module, string name, long generation, string json )
	{
		var root = Root( DataType, module );
		root["name"] = JsonValue.Create( name );
		root["generation"] = JsonValue.Create( generation );
		if ( json is not null ) root["json"] = JsonValue.Create( json );
		return root;
	}

	/// <summary>Reads one back from a journal file; throws naming what is wrong.</summary>
	public static JsonObject Read( JsonObject json, string where )
	{
		var type = SuperuserJson.Text( json, "type", SuperuserKey.MaximumLength, where );
		Module( json, where );
		if ( type == SettingType ) Sets( json, where );
		else if ( type == PresetType ) PresetValues( json, where );
		else
		{
			SuperuserJson.Long( json, "generation", where );
			if ( json["json"] is not null ) SuperuserJson.Text( json, "json", SuperuserModuleData.MaximumLength, where );
		}

		if ( type != SettingType ) Name( json, where );
		return (JsonObject)json.DeepClone();
	}

	/// <summary>Why applying it would be refused now (an unwritable settings file, a cap), or null; changes nothing.</summary>
	public static string Check( JsonObject change, SuperuserData data )
	{
		var module = Module( change, "change" );
		var problem = data.Settings.WriteProblem( module );
		if ( problem is not null ) return problem;
		try
		{
			var copy = Copy( data.Settings.Find( module ) );
			Change( change, copy );
			return null;
		}
		catch ( Exception e )
		{
			return e.Message;
		}
	}

	/// <summary>Applies a setting or preset change and marks the module's settings for saving. Null when done, else why (nothing changed).</summary>
	public static string Apply( JsonObject change, SuperuserData data )
	{
		var problem = Check( change, data );
		if ( problem is not null ) return problem;
		var module = Module( change, "change" );
		Change( change, data.Settings.Module( module ) );
		data.MarkSettings( module );
		return null;
	}

	static void Change( JsonObject change, SuperuserSettingValues settings )
	{
		var type = SuperuserJson.Text( change, "type", SuperuserKey.MaximumLength, "change" );
		if ( type == PresetType )
		{
			settings.SetPreset( Name( change, "change" ), PresetValues( change, "change" ) );
			return;
		}

		var sets = Sets( change, "change" );
		for ( var i = 0; i < sets.Count; i++ )
		{
			var json = (JsonObject)sets[i];
			var value = json["value"] is null ? null : SuperuserJson.Text( json, "value", SuperuserSettingDefinition.MaximumValueLength, "change" );
			settings.Set( SuperuserJson.Text( json, "key", SuperuserKey.MaximumLength, "change" ), SuperuserJson.Text( json, "rank", SuperuserKey.MaximumLength, "change" ), value );
		}
	}

	// A copy to try a change on, so a cap refuses it before anything changes
	static SuperuserSettingValues Copy( SuperuserSettingValues settings )
	{
		return settings is null ? new SuperuserSettingValues() : settings.Clone();
	}

	/// <summary>
	/// Writes (or deletes) a module file at startup from the journal, in order. One the disk refuses waits like a live
	/// write (<see cref="SuperuserModuleData.Defer"/>): the data stays unsaved, so the journal keeps its file. One that can
	/// never land (a newer Superuser's file) is reported, so the journal keeps its file aside without holding the drain.
	/// </summary>
	public static string ReplayData( JsonObject change, SuperuserStore store, SuperuserData data, long now )
	{
		var module = Module( change, "change" );
		var name = Name( change, "change" );
		var json = change["json"] is null ? null : SuperuserJson.Text( change, "json", SuperuserModuleData.MaximumLength, "change" );
		var generation = SuperuserJson.Long( change, "generation", "change" );
		var problem = data.ModuleData.Apply( store, module, name, json, generation, now );
		if ( problem is null ) data.ModuleData.Settled( module, name );
		else if ( data.ModuleData.WriteProblem( module, name ) is null ) data.ModuleData.Defer( module, name, json, generation );
		else return problem;
		return null;
	}

	public static string Module( JsonObject json, string where )
	{
		var module = SuperuserJson.Text( json, "module", SuperuserKey.MaximumLength, where );
		if ( !SuperuserKey.IsValid( module ) ) throw new Exception( $"{where}: module '{module}' must be a lowercase key." );
		return module;
	}

	static JsonObject Root( string type, string module )
	{
		var root = new JsonObject();
		root["type"] = JsonValue.Create( type );
		root["module"] = JsonValue.Create( module );
		return root;
	}

	static string Name( JsonObject json, string where )
	{
		var name = SuperuserJson.Text( json, "name", SuperuserKey.MaximumLength, where );
		if ( !SuperuserKey.IsValid( name ) ) throw new Exception( $"{where}: name '{name}' must be a lowercase key." );
		return name;
	}

	static JsonArray Sets( JsonObject json, string where )
	{
		var sets = SuperuserJson.Array( json, "sets", SuperuserSettingValues.MaximumKeys, where );
		for ( var i = 0; i < sets.Count; i++ )
		{
			var item = SuperuserJson.Item( sets, i, where );
			SuperuserJson.Text( item, "key", SuperuserKey.MaximumLength, where );
			SuperuserJson.Text( item, "rank", SuperuserKey.MaximumLength, where );
			if ( item["value"] is not null ) SuperuserJson.Text( item, "value", SuperuserSettingDefinition.MaximumValueLength, where );
		}

		return sets;
	}

	static Dictionary<string, string> PresetValues( JsonObject json, string where )
	{
		if ( json["values"] is null ) return null;
		var items = SuperuserJson.Array( json, "values", SuperuserSettingValues.MaximumKeys, where );
		var values = new Dictionary<string, string>();
		for ( var i = 0; i < items.Count; i++ )
		{
			var item = SuperuserJson.Item( items, i, where );
			values[SuperuserJson.Text( item, "key", SuperuserKey.MaximumLength, where )] = SuperuserJson.Text( item, "value", SuperuserSettingDefinition.MaximumValueLength, where );
		}

		return values;
	}
}

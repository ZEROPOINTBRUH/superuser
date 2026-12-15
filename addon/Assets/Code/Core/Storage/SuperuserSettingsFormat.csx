/// <summary>
/// A module's settings file data (kind "settings", schema 1, superuser/modules/&lt;id&gt;/settings.a.json and .b.json):
/// {"values":[{"key","value"}],"overrides":[{"key","rank","value"}],"presets":[{"name","values":[{"key","value"}]}]}.
/// </summary>
public static class SuperuserSettingsFormat
{
	public const string Kind = "settings";
	public const int Schema = 1;

	public static JsonObject Write( SuperuserSettingValues settings )
	{
		var values = new JsonArray();
		foreach ( var key in settings.Keys() ) values.Add( Pair( key, settings.Value( key ) ) );
		var overrides = new JsonArray();
		foreach ( var key in settings.OverriddenKeys() )
		{
			foreach ( var rank in settings.OverrideRanks( key ) )
			{
				var json = Pair( key, settings.Override( key, rank ) );
				json["rank"] = JsonValue.Create( rank );
				overrides.Add( json );
			}
		}

		var presets = new JsonArray();
		foreach ( var name in settings.PresetNames() )
		{
			var preset = settings.Preset( name );
			var keys = preset.Keys.ToList();
			keys.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
			var items = new JsonArray();
			foreach ( var key in keys ) items.Add( Pair( key, preset[key] ) );
			var json = new JsonObject();
			json["name"] = JsonValue.Create( name );
			json["values"] = items;
			presets.Add( json );
		}

		var data = new JsonObject();
		data["values"] = values;
		data["overrides"] = overrides;
		data["presets"] = presets;
		return data;
	}

	public static SuperuserSettingValues Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "values,overrides,presets", "settings" );
		var settings = new SuperuserSettingValues();
		var values = SuperuserJson.Array( data, "values", SuperuserSettingValues.MaximumKeys, "settings" );
		for ( var i = 0; i < values.Count; i++ )
		{
			var where = $"value {i + 1}";
			var json = SuperuserJson.Item( values, i, where );
			SuperuserJson.Fields( json, "key,value", where );
			var key = Key( json, where );
			if ( settings.Value( key ) is not null ) throw new Exception( $"{where}: '{key}' is listed twice." );
			settings.Set( key, "", Value( json, where ) );
		}

		var overrides = SuperuserJson.Array( data, "overrides", SuperuserSettingValues.MaximumOverrides, "settings" );
		for ( var i = 0; i < overrides.Count; i++ )
		{
			var where = $"override {i + 1}";
			var json = SuperuserJson.Item( overrides, i, where );
			SuperuserJson.Fields( json, "key,value,rank", where );
			var key = Key( json, where );
			var rank = SuperuserJson.Text( json, "rank", SuperuserKey.MaximumLength, where );
			if ( !SuperuserKey.IsValid( rank ) || settings.Override( key, rank ) is not null ) throw new Exception( $"{where}: rank '{rank}' is malformed or listed twice." );
			settings.Set( key, rank, Value( json, where ) );
		}

		ReadPresets( data, settings );
		return settings;
	}

	static void ReadPresets( JsonObject data, SuperuserSettingValues settings )
	{
		var presets = SuperuserJson.Array( data, "presets", SuperuserSettingValues.MaximumPresets + 1, "settings" );
		for ( var i = 0; i < presets.Count; i++ )
		{
			var where = $"preset {i + 1}";
			var json = SuperuserJson.Item( presets, i, where );
			SuperuserJson.Fields( json, "name,values", where );
			var name = SuperuserJson.Text( json, "name", SuperuserKey.MaximumLength, where );
			if ( settings.HasPreset( name ) ) throw new Exception( $"{where}: '{name}' is listed twice." );
			var items = SuperuserJson.Array( json, "values", SuperuserSettingValues.MaximumKeys, where );
			var values = new Dictionary<string, string>();
			for ( var j = 0; j < items.Count; j++ )
			{
				var at = $"{where} value {j + 1}";
				var item = SuperuserJson.Item( items, j, at );
				SuperuserJson.Fields( item, "key,value", at );
				var key = Key( item, at );
				if ( values.ContainsKey( key ) ) throw new Exception( $"{at}: '{key}' is listed twice." );
				values[key] = Value( item, at );
			}

			settings.SetPreset( name, values );
		}
	}

	static JsonObject Pair( string key, string value )
	{
		var json = new JsonObject();
		json["key"] = JsonValue.Create( key );
		json["value"] = JsonValue.Create( value );
		return json;
	}

	static string Key( JsonObject json, string where )
	{
		var key = SuperuserJson.Text( json, "key", SuperuserKey.MaximumLength, where );
		if ( !SuperuserKey.IsValid( key ) ) throw new Exception( $"{where}: '{key}' isn't a setting key." );
		return key;
	}

	static string Value( JsonObject json, string where ) => SuperuserJson.Text( json, "value", SuperuserSettingDefinition.MaximumValueLength, where );
}

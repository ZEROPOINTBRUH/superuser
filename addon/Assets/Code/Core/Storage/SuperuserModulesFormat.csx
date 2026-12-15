/// <summary>
/// The module switches file's data (kind "modules", schema 1, superuser/modules.a.json and .b.json):
/// {"enableNewModules":true,"modules":[{"id":"canticheat","enabled":false}]}.
/// </summary>
public static class SuperuserModulesFormat
{
	public const string Kind = "modules";
	public const int Schema = 1;

	public static JsonObject Write( SuperuserModuleSwitches switches )
	{
		var modules = new JsonArray();
		foreach ( var id in switches.Ids() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( id );
			json["enabled"] = JsonValue.Create( switches.IsEnabled( id ) );
			modules.Add( json );
		}

		var data = new JsonObject();
		data["enableNewModules"] = JsonValue.Create( switches.EnableNewModules );
		data["modules"] = modules;
		return data;
	}

	public static SuperuserModuleSwitches Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "enableNewModules,modules", "modules" );
		var switches = new SuperuserModuleSwitches();
		switches.EnableNewModules = Boolean( data, "enableNewModules", "modules" );
		var modules = SuperuserJson.Array( data, "modules", SuperuserModuleSwitches.MaximumModules, "modules" );
		for ( var i = 0; i < modules.Count; i++ )
		{
			var where = $"module {i + 1}";
			var json = SuperuserJson.Item( modules, i, where );
			SuperuserJson.Fields( json, "id,enabled", where );
			var id = SuperuserJson.Text( json, "id", SuperuserKey.MaximumLength, where );
			if ( switches.IsKnown( id ) ) throw new Exception( $"{where}: '{id}' is listed twice." );
			switches.Set( id, Boolean( json, "enabled", where ) );
		}

		return switches;
	}

	static bool Boolean( JsonObject json, string name, string where )
	{
		var node = json[name];
		if ( node is not JsonValue ) throw new Exception( $"{where}: '{name}' must be true or false." );
		try
		{
			return node.GetValue<bool>();
		}
		catch ( Exception )
		{
			throw new Exception( $"{where}: '{name}' must be true or false." );
		}
	}
}

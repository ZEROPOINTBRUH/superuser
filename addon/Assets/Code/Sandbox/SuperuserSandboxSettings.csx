/// <summary>
/// Sandbox's server settings (<c>ServerSettings.All</c>: its replicated game ConVars and other addons') for Superuser's
/// settings, changed on the host through <c>ServerSettings.Set</c> so Sandbox's own checks, its admin events, its
/// "setting changed" notice and replication all apply. Sandbox's own settings come with their kind, range, choices,
/// default and current value from <see cref="SuperuserSandboxSettingTable"/>; any other is listed as text with no
/// current value, since scripts can't read a ConVar's type or value.
/// </summary>
public static class SuperuserSandboxSettings
{
	public const int MaximumSettings = 256;
	const float ListSeconds = 0.5f;
	const double Tolerance = 0.0001;

	/// <summary>The settings as Superuser's game-settings JSON, built again at most twice a second or after a change.</summary>
	public static string List( SuperuserSandboxSettingsCache cache )
	{
		if ( cache.Text is not null && RealTime.Now - cache.BuiltAt < ListSeconds ) return cache.Text;
		var items = new JsonArray();
		foreach ( var setting in ServerSettings.All )
		{
			if ( items.Count >= MaximumSettings ) break;
			var item = Item( cache, setting );
			if ( item is not null ) items.Add( item );
		}

		var root = new JsonObject();
		root["settings"] = items;
		cache.Text = root.ToJsonString();
		cache.BuiltAt = RealTime.Now;
		return cache.Text;
	}

	// Titles and descriptions stay as Sandbox gives them: "#server.…" phrase tokens, which s&box labels translate
	static JsonObject Item( SuperuserSandboxSettingsCache cache, ServerSettings.Setting setting )
	{
		var key = setting.Name;
		if ( !SuperuserKey.IsValid( key ) ) return null;
		var item = new JsonObject();
		item["key"] = JsonValue.Create( key );
		item["title"] = JsonValue.Create( setting.Title ?? key );
		item["description"] = JsonValue.Create( setting.Description ?? "" );
		item["section"] = JsonValue.Create( "settings" );
		var known = SuperuserSandboxSettingTable.Find( key );
		if ( known is not null ) return Known( cache, item, known );
		item["group"] = JsonValue.Create( Group( setting ) );
		item["kind"] = JsonValue.Create( "text" );
		item["choices"] = new JsonArray();
		return item;
	}

	static JsonObject Known( SuperuserSandboxSettingsCache cache, JsonObject item, SuperuserSandboxSetting known )
	{
		item["group"] = JsonValue.Create( known.Group );
		item["kind"] = JsonValue.Create( known.Kind );
		if ( known.Kind == "number" || known.Kind == "integer" )
		{
			item["min"] = JsonValue.Create( known.Minimum );
			item["max"] = JsonValue.Create( known.Maximum );
		}

		if ( known.Step > 0 ) item["step"] = JsonValue.Create( known.Step );
		item["choices"] = SuperuserJson.TextArray( known.Choices == "" ? new List<string>() : known.Choices.Split( ',' ).ToList() );
		item["default"] = JsonValue.Create( known.Default );
		var value = SuperuserSandboxSettingTable.Read( known.Key );
		if ( value is not null ) item["value"] = JsonValue.Create( value );
		else if ( cache.Seen.ContainsKey( known.Key ) ) item["last"] = JsonValue.Create( cache.Seen[known.Key] );
		return item;
	}

	// Another addon's setting: its own group and section names (a group token's words would be composed into text)
	static string Group( ServerSettings.Setting setting )
	{
		var group = string.IsNullOrEmpty( setting.Group ) ? "Other" : setting.Group;
		var section = setting.Section;
		return string.IsNullOrEmpty( section ) ? "Sandbox: " + group : "Sandbox: " + group + " · " + section;
	}

	/// <summary>
	/// On the host, with a value Superuser already checked against the listed kind and range: has Sandbox set it.
	/// Null when it changed, else why not.
	/// </summary>
	public static string Change( SuperuserSandboxSettingsCache cache, string key, string value )
	{
		if ( !Listed( key ) ) return $"Sandbox has no server setting '{key}'.";
		var known = SuperuserSandboxSettingTable.Find( key );
		var text = (value ?? "").Trim();
		cache.Text = null;
		cache.Applying = key;
		cache.Applied = false;
		try
		{
			ServerSettings.Set( key, Typed( known, text ) );
		}
		finally
		{
			cache.Applying = null;
		}

		var now = known is null ? null : SuperuserSandboxSettingTable.Read( key );
		if ( now is null ) return cache.Applied ? null : $"Sandbox didn't change {key}: it already had that value, or Sandbox refused it.";
		if ( Same( known.Kind, now, text ) ) return null;
		return $"Sandbox kept {key} at {now}: it refused the change.";
	}

	/// <summary>
	/// On the host, when Sandbox applied a change through ServerSettings.Set (its admin event: from Superuser or Sandbox's
	/// settings page): remembers the value of a table setting scripts can't read, listed as its last seen value (the
	/// Undo goes back to it). A change typed as a bare ConVar in the console raises no event and isn't seen.
	/// </summary>
	public static void Saw( SuperuserSandboxSettingsCache cache, string key, string value )
	{
		var known = key is null ? null : SuperuserSandboxSettingTable.Find( key );
		if ( known is null || SuperuserSandboxSettingTable.Read( key ) is not null ) return;
		var text = (value ?? "").Trim();
		var kind = known.Kind;
		if ( kind == "integer" && SuperuserArgumentParser.IsInteger( text ) ) cache.Seen[key] = SuperuserArgumentParser.Whole( SuperuserArgumentParser.ReadInteger( text ) );
	}

	// Bounded as List is: a setting past the ones listed isn't offered, so it isn't changed either
	static bool Listed( string key )
	{
		var seen = 0;
		foreach ( var setting in ServerSettings.All )
		{
			if ( ++seen > MaximumSettings ) break;
			if ( setting.Name == key ) return true;
		}

		return false;
	}

	// What ServerSettings.Set takes: the ConVar's own type (an enum by its name), so Sandbox writes it in its own format
	static object Typed( SuperuserSandboxSetting known, string text )
	{
		string kind = known is null ? "text" : known.Kind;
		if ( kind == "bool" ) return text == "true";
		if ( kind == "integer" ) return (int)SuperuserArgumentParser.ReadInteger( text );
		if ( kind == "number" ) return (float)SuperuserArgumentParser.ReadNumber( text );
		return text;
	}

	static bool Same( string kind, string now, string wanted )
	{
		if ( kind != "number" && kind != "integer" ) return now == wanted;
		if ( !SuperuserArgumentParser.IsNumber( now ) || !SuperuserArgumentParser.IsNumber( wanted ) ) return false;
		return Math.Abs( SuperuserArgumentParser.ReadNumber( now ) - SuperuserArgumentParser.ReadNumber( wanted ) ) < Tolerance;
	}
}

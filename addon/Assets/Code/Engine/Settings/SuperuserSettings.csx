/// <summary>
/// Settings on the host: the modules' declared settings and the values in effect (<see cref="Registry"/>), the
/// game's own settings through its adapter, per-player reads (a player's ranks are looked up once per connection), the
/// menu's pages of settings, and telling a module when one of its settings changed. <see cref="Version"/> moves on
/// every change, so the menu knows when its pages are stale.
/// </summary>
public sealed class SuperuserSettings
{
	public const int PageSize = 20;
	public const int MaximumGameSettings = 512;

	SuperuserSettingRegistry _registry = new SuperuserSettingRegistry();
	Dictionary<Guid, string> _players = new Dictionary<Guid, string>();
	string _gameText;
	List<JsonObject> _gameSettings = new List<JsonObject>();
	string _gameError = "";

	public SuperuserSettingRegistry Registry => _registry;

	/// <summary>A new number whenever a setting, an override or the set of settings changed.</summary>
	public int Version { get; private set; }

	/// <summary>Something changed the settings (here, a module starting or stopping, or the game's own settings page).</summary>
	public void Changed() => Version++;

	/// <summary>A player is online: their Steam ID, kept by connection for per-player reads.</summary>
	public void Joined( Connection connection, string steamId )
	{
		_players[connection.Id] = steamId;
	}

	public void Left( Connection connection )
	{
		_players.Remove( connection.Id );
	}

	/// <summary>The ranks whose overrides apply to this player, the winner first; null when they aren't a player.</summary>
	public List<string> Ranks( SuperuserHostState state, Connection connection )
	{
		if ( connection is null || state.Resolver is null ) return null;
		var id = _players.ContainsKey( connection.Id ) ? _players[connection.Id] : SuperuserHostState.PlayerId( connection );
		return id is null ? null : state.Resolver.SettingRanks( id );
	}

	/// <summary>A module's settings were changed and saved in memory: the values in effect are worked out again and the module hears of each key.</summary>
	public void Applied( SuperuserHostState state, string module, List<string> keys )
	{
		_registry.Refresh( state.Data.Settings, module );
		Version++;
		foreach ( var key in keys ) state.Modules.SettingChanged( module, key );
	}

	// ---- The game's settings (its adapter)

	/// <summary>The game's settings as its adapter lists them ({"key","title",...} objects), read again when they changed.</summary>
	public List<JsonObject> GameSettings( SuperuserHost host )
	{
		var text = AdapterSettings( host );
		if ( text == _gameText ) return _gameSettings;
		_gameText = text;
		_gameSettings = new List<JsonObject>();
		if ( text == "" ) return _gameSettings;
		try
		{
			var items = SuperuserJson.Array( SuperuserJson.Parse( text ), "settings", MaximumGameSettings, "game settings" );
			for ( var i = 0; i < items.Count; i++ )
			{
				var item = SuperuserJson.Item( items, i, "game settings" );
				if ( SuperuserKey.IsValid( Text( item, "key" ) ) ) _gameSettings.Add( item );
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: the game's settings couldn't be read: " + e.Message );
		}

		return _gameSettings;
	}

	// The adapter is the game's code: when it throws, its settings are left out (logged once per new error) and the
	// rest (ranks, owners, commands, modules' settings) carries on without them
	string AdapterSettings( SuperuserHost host )
	{
		var adapter = host is null ? null : host.Adapter;
		if ( adapter is null ) return "";
		try
		{
			var text = adapter.GameSettings() ?? "";
			_gameError = "";
			return text;
		}
		catch ( Exception e )
		{
			if ( e.Message != _gameError ) Log.Warning( "Superuser: the game's adapter couldn't list its settings, so they are left out: " + e.Message );
			_gameError = e.Message;
			return "";
		}
	}

	/// <summary>One of the game's settings by key, or null.</summary>
	public JsonObject GameSetting( SuperuserHost host, string key )
	{
		foreach ( var item in GameSettings( host ) )
			if ( Text( item, "key" ) == key ) return item;
		return null;
	}

	/// <summary>
	/// A game setting as a definition (kind, range, choices), to check a value before it reaches the game's adapter;
	/// null when the adapter describes it in a way that can't be checked.
	/// </summary>
	public static SuperuserSettingDefinition GameDefinition( JsonObject item )
	{
		var key = Text( item, "key" );
		var dot = key.IndexOf( '.' );
		string kind = Text( item, "kind" );
		if ( dot <= 0 ) return null;
		try
		{
			var minimum = Number( item, "min", -SuperuserArgumentParser.MaximumMagnitude );
			var maximum = Number( item, "max", SuperuserArgumentParser.MaximumMagnitude );
			var choices = new List<string>();
			if ( item["choices"] is JsonArray list )
				for ( var i = 0; i < list.Count && i < SuperuserSettingDefinition.MaximumChoices; i++ ) choices.Add( list[i]?.ToString() ?? "" );
			var stand = kind == "bool" ? "false" : kind == "choice" ? (choices.Count > 0 ? choices[0] : "") : kind == "text" ? ""
				: SuperuserArgumentParser.Format( kind == "integer" ? Math.Ceiling( minimum ) : minimum );
			var title = Text( item, "title" ) == "" ? key : Text( item, "title" );
			return new SuperuserSettingDefinition( key.Substring( 0, dot ), key, kind, stand, minimum, maximum, kind == "choice" ? string.Join( ",", choices ) : "",
				"", SuperuserSettingDefinition.SharedSection, title.Length > SuperuserSettingDefinition.MaximumTitleLength ? key : title, "", false );
		}
		catch ( Exception )
		{
			return null;
		}
	}

	// A number field (a JSON number, or text holding one); the fallback when it is missing
	static double Number( JsonObject item, string name, double fallback )
	{
		if ( item[name] is null ) return fallback;
		try
		{
			return item[name].GetValue<double>();
		}
		catch ( Exception )
		{
			var text = Text( item, name );
			return text != "" && SuperuserArgumentParser.IsNumber( text ) ? SuperuserArgumentParser.ReadNumber( text ) : fallback;
		}
	}

	/// <summary>The keys of every setting (modules' and the game's), for the permission keys admin.settings.&lt;key&gt;.</summary>
	public List<string> Keys( SuperuserHost host )
	{
		var keys = new List<string>();
		foreach ( var definition in _registry.Definitions( "" ) ) keys.Add( definition.Key );
		foreach ( var item in GameSettings( host ) ) keys.Add( Text( item, "key" ) );
		return keys;
	}

	// ---- The menu

	/// <summary>
	/// A page of the settings <c>actor</c> may change: {"count","pages","items":[{"key","title","description","group",
	/// "section","kind","min","max","step","choices","value","default","advanced","overrides":[{"rank","value"}]}]}.
	/// <c>section</c>: "" for all, "settings" for the shared page, or a module's id; <c>search</c> matches key, title or group.
	/// </summary>
	public static JsonObject Page( SuperuserHostState state, string actor, string section, string search, int page )
	{
		var matches = Matching( state, actor, section ?? "", (search ?? "").Trim().ToLowerInvariant() );
		var pages = Math.Max( 1, (matches.Count + PageSize - 1) / PageSize );
		var first = Math.Clamp( page, 0, pages - 1 ) * PageSize;
		var items = new JsonArray();
		for ( var i = first; i < matches.Count && i < first + PageSize; i++ ) items.Add( matches[i] );
		var root = new JsonObject();
		root["count"] = JsonValue.Create( matches.Count );
		root["pages"] = JsonValue.Create( pages );
		root["items"] = items;
		return root;
	}

	/// <summary>Every setting <c>actor</c> may change, at most <c>most</c>, in the same item shape as <see cref="Page"/>.</summary>
	public static JsonArray Visible( SuperuserHostState state, string actor, int most )
	{
		var items = new JsonArray();
		foreach ( var item in Matching( state, actor, "", "" ) )
		{
			if ( items.Count >= most ) break;
			items.Add( item );
		}

		return items;
	}

	static List<JsonObject> Matching( SuperuserHostState state, string actor, string section, string search )
	{
		var settings = state.Settings;
		var host = SuperuserHost.Find( Game.ActiveScene );
		var matches = new List<JsonObject>();
		if ( state.Resolver is null ) return matches;
		foreach ( var definition in settings._registry.Definitions( "" ) )
		{
			if ( SuperuserSettingActions.OwnersRefusal( state, actor, definition ) is not null ) continue;
			if ( !Shows( state, actor, definition.Key, definition.Title, definition.Group, definition.Section, section, search ) ) continue;
			matches.Add( Item( settings._registry, definition ) );
		}

		foreach ( var game in settings.GameSettings( host ) )
		{
			var place = Text( game, "section" ) == "" ? SuperuserSettingDefinition.SharedSection : Text( game, "section" );
			if ( !Shows( state, actor, Text( game, "key" ), Text( game, "title" ), Text( game, "group" ), place, section, search ) ) continue;
			var item = (JsonObject)game.DeepClone();
			item["section"] = JsonValue.Create( place );
			item["advanced"] = JsonValue.Create( false );
			item["overrides"] = new JsonArray();
			matches.Add( item );
		}

		return matches;
	}

	static bool Shows( SuperuserHostState state, string actor, string key, string title, string group, string place, string section, string search )
	{
		if ( section != "" && place != section ) return false;
		if ( search != "" && !key.Contains( search ) && !title.ToLowerInvariant().Contains( search ) && !group.ToLowerInvariant().Contains( search ) ) return false;
		return state.Resolver.MayChangeSetting( actor, key ).IsAllowed;
	}

	static JsonObject Item( SuperuserSettingRegistry registry, SuperuserSettingDefinition definition )
	{
		var item = new JsonObject();
		item["key"] = JsonValue.Create( definition.Key );
		item["title"] = JsonValue.Create( definition.Title );
		item["description"] = JsonValue.Create( definition.Description );
		item["group"] = JsonValue.Create( definition.Group );
		item["section"] = JsonValue.Create( definition.Section );
		item["kind"] = JsonValue.Create( definition.Kind );
		item["min"] = JsonValue.Create( definition.Minimum );
		item["max"] = JsonValue.Create( definition.Maximum );
		item["step"] = JsonValue.Create( definition.Step );
		item["choices"] = SuperuserJson.TextArray( definition.Choices );
		item["value"] = JsonValue.Create( registry.Value( definition.Key ) );
		item["default"] = JsonValue.Create( definition.Default );
		item["advanced"] = JsonValue.Create( definition.Advanced );
		var overrides = new JsonArray();
		var ranks = registry.Overrides( definition.Key );
		var names = ranks.Keys.ToList();
		names.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		foreach ( var rank in names )
		{
			var entry = new JsonObject();
			entry["rank"] = JsonValue.Create( rank );
			entry["value"] = JsonValue.Create( ranks[rank] );
			overrides.Add( entry );
		}

		item["overrides"] = overrides;
		return item;
	}

	/// <summary>A text field of a game setting, "" when missing or not text.</summary>
	public static string Text( JsonObject item, string name )
	{
		try
		{
			return item[name] is JsonValue ? item[name].ToString() : "";
		}
		catch ( Exception )
		{
			return "";
		}
	}
}

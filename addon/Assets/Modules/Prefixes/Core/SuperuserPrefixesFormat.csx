/// <summary>
/// The Prefixes module's JSON, read strictly (a wrong field throws in plain words, naming it):
/// <list type="bullet">
/// <item>one prefix: {"id","name","tag","template","tagStyle","nameStyle","palette"}, styles as "preset:rain" or a script;</item>
/// <item>the catalog file prefixes.catalog: {"schema":1,"prefixes":[…],"ranks":[{"rank","prefix"}],"players":[{"steamId","prefix"}]};</item>
/// <item>the display every machine reads: the settings, the prefixes worn by online players, and who wears which.</item>
/// </list>
/// Maps are written as lists of pairs, because a script can't read a JSON object's keys. Engine-free.
/// </summary>
public static class SuperuserPrefixesFormat
{
	public const int Schema = 1;
	const int MostStyleText = SuperuserPrefixEffectProgram.MaximumSourceLength + 16;
	const int MostHex = 9;
	const string PrefixFields = "id,name,tag,template,tagStyle,nameStyle,palette";

	public static JsonObject PrefixJson( SuperuserPrefix prefix )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( prefix.Id );
		json["name"] = JsonValue.Create( prefix.Name );
		json["tag"] = JsonValue.Create( prefix.Tag );
		json["template"] = JsonValue.Create( prefix.Template );
		json["tagStyle"] = JsonValue.Create( prefix.TagStyle.Text() );
		json["nameStyle"] = JsonValue.Create( prefix.NameStyle.Text() );
		json["palette"] = SuperuserJson.TextArray( prefix.Palette.Hex() );
		return json;
	}

	/// <summary>A prefix from its object; throws with what's wrong (the prefix's own checks included).</summary>
	public static SuperuserPrefix PrefixFrom( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, PrefixFields, where );
		var id = SuperuserJson.Text( json, "id", SuperuserPrefix.MaximumIdLength, where );
		var name = SuperuserJson.Text( json, "name", SuperuserPrefix.MaximumNameLength, where );
		var tag = SuperuserJson.Text( json, "tag", SuperuserPrefix.MaximumTagLength, where );
		var template = SuperuserJson.Text( json, "template", SuperuserPrefixTemplate.MaximumLength, where );
		var tagStyle = SuperuserJson.Text( json, "tagStyle", MostStyleText, where );
		var nameStyle = SuperuserJson.Text( json, "nameStyle", MostStyleText, where );
		var palette = SuperuserJson.Texts( json, "palette", SuperuserPrefixPalette.MaximumColors, MostHex, where );
		try
		{
			return new SuperuserPrefix( id, name, tag, template, SuperuserPrefixStyle.Parse( tagStyle ), SuperuserPrefixStyle.Parse( nameStyle ), palette );
		}
		catch ( Exception e )
		{
			throw new Exception( $"{where}: prefix '{id}': {e.Message}" );
		}
	}

	/// <summary>A prefix from its JSON text (the editor's save); throws with what's wrong.</summary>
	public static SuperuserPrefix PrefixFromText( string text )
	{
		return PrefixFrom( SuperuserJson.Parse( text ), "prefix" );
	}

	/// <summary>The catalog file's text.</summary>
	public static string WriteCatalog( SuperuserPrefixCatalog catalog )
	{
		var root = new JsonObject();
		root["schema"] = JsonValue.Create( Schema );
		var prefixes = new JsonArray();
		foreach ( var prefix in catalog.Prefixes() ) prefixes.Add( PrefixJson( prefix ) );
		root["prefixes"] = prefixes;
		root["ranks"] = Pairs( catalog.Groups(), "rank" );
		root["players"] = Pairs( catalog.Users(), "steamId" );
		return root.ToJsonString();
	}

	/// <summary>A catalog from its file's text; a file of another schema, past a cap or with a bad entry throws.</summary>
	public static SuperuserPrefixCatalog ReadCatalog( string text )
	{
		var where = "prefixes.catalog";
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, "schema,prefixes,ranks,players", where );
		var schema = SuperuserJson.Long( root, "schema", where );
		if ( schema != Schema ) throw new Exception( $"{where}: schema {schema} isn't one this Superuser reads ({Schema})." );
		var catalog = new SuperuserPrefixCatalog();
		var prefixes = SuperuserJson.Array( root, "prefixes", SuperuserPrefixCatalog.MaximumPrefixes, where );
		for ( var i = 0; i < prefixes.Count; i++ ) catalog.Save( PrefixFrom( SuperuserJson.Item( prefixes, i, where ), where ) );
		var ranks = SuperuserJson.Array( root, "ranks", SuperuserPrefixCatalog.MaximumGroupAssignments, where );
		for ( var i = 0; i < ranks.Count; i++ )
		{
			var pair = Pair( ranks, i, "rank", where );
			catalog.AssignGroup( pair[0], pair[1] );
		}

		var players = SuperuserJson.Array( root, "players", SuperuserPrefixCatalog.MaximumUserAssignments, where );
		for ( var i = 0; i < players.Count; i++ )
		{
			var pair = Pair( players, i, "steamId", where );
			catalog.AssignUser( pair[0], pair[1] );
		}

		return catalog;
	}

	/// <summary>
	/// What every machine draws: the display settings, the prefixes in <c>worn</c> (each once) and who wears which
	/// (Steam ID to prefix id).
	/// </summary>
	public static string WriteDisplay( SuperuserPrefixesSettings settings, List<SuperuserPrefix> worn, Dictionary<string, string> players )
	{
		var root = new JsonObject();
		root["schema"] = JsonValue.Create( Schema );
		root["bodyTag"] = JsonValue.Create( settings.BodyTag );
		root["distance"] = JsonValue.Create( settings.Distance );
		root["scoreboard"] = JsonValue.Create( settings.Scoreboard );
		root["nameplates"] = JsonValue.Create( settings.Nameplates );
		root["bodyTagAvatar"] = JsonValue.Create( settings.BodyTagAvatar );
		root["bodyTagRole"] = JsonValue.Create( settings.BodyTagRole );
		root["bodyTagBuddy"] = JsonValue.Create( settings.BodyTagBuddy );
		root["bodyTagPrefix"] = JsonValue.Create( settings.BodyTagPrefix );
		root["hideNameplates"] = JsonValue.Create( settings.HideNameplates );
		var prefixes = new JsonArray();
		foreach ( var prefix in worn ) prefixes.Add( PrefixJson( prefix ) );
		root["prefixes"] = prefixes;
		root["players"] = Pairs( players, "steamId" );
		return root.ToJsonString();
	}

	/// <summary>The display from its text into <c>into</c>; throws on a wrong shape. A single bad prefix is left out (its wearers draw plain; the first problem is kept in <see cref="SuperuserPrefixesDisplay.Problem"/>).</summary>
	public static void ReadDisplay( string text, SuperuserPrefixesDisplay into )
	{
		var where = "prefix display";
		var root = SuperuserJson.Parse( text );
		SuperuserJson.Fields( root, "schema,bodyTag,bodyTagAvatar,bodyTagRole,bodyTagBuddy,bodyTagPrefix,distance,scoreboard,nameplates,hideNameplates,prefixes,players", where );
		if ( SuperuserJson.Long( root, "schema", where ) != Schema ) throw new Exception( $"{where}: unknown schema." );
		var settings = new SuperuserPrefixesSettings();
		settings.BodyTag = Flag( root, "bodyTag", where );
		settings.Distance = Math.Clamp( SuperuserJson.Long( root, "distance", where ), SuperuserPrefixesSettings.LeastDistance, SuperuserPrefixesSettings.MostDistance );
		settings.Scoreboard = Flag( root, "scoreboard", where );
		settings.Nameplates = Flag( root, "nameplates", where );
		settings.BodyTagAvatar = Flag( root, "bodyTagAvatar", where );
		settings.BodyTagRole = Flag( root, "bodyTagRole", where );
		settings.BodyTagBuddy = Flag( root, "bodyTagBuddy", where );
		settings.BodyTagPrefix = Flag( root, "bodyTagPrefix", where );
		settings.HideNameplates = Flag( root, "hideNameplates", where );
		var prefixes = new Dictionary<string, SuperuserPrefix>();
		var skipped = "";
		var list = SuperuserJson.Array( root, "prefixes", SuperuserPrefixCatalog.MaximumPrefixes, where );
		for ( var i = 0; i < list.Count; i++ )
		{
			try
			{
				var prefix = PrefixFrom( SuperuserJson.Item( list, i, where ), where );
				prefixes[prefix.Id] = prefix;
			}
			catch ( Exception e )
			{
				if ( skipped == "" ) skipped = e.Message;
			}
		}

		var players = new Dictionary<string, string>();
		var pairs = SuperuserJson.Array( root, "players", SuperuserPrefixesDisplay.MostPlayers, where );
		for ( var i = 0; i < pairs.Count; i++ )
		{
			var pair = Pair( pairs, i, "steamId", where );
			if ( SuperuserSteamId.IsValid( pair[0] ) && prefixes.ContainsKey( pair[1] ) ) players[pair[0]] = pair[1];
		}

		into.Take( settings, prefixes, players, skipped );
	}

	static bool Flag( JsonObject json, string name, string where )
	{
		if ( json[name] is not JsonValue ) throw new Exception( $"{where}: '{name}' must be true or false." );
		try
		{
			return json[name].GetValue<bool>();
		}
		catch ( Exception )
		{
			throw new Exception( $"{where}: '{name}' must be true or false." );
		}
	}

	// Pairs sorted by key, so the same map always writes the same text
	static JsonArray Pairs( Dictionary<string, string> map, string keyName )
	{
		var keys = map.Keys.ToList();
		keys.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		var array = new JsonArray();
		foreach ( var key in keys )
		{
			var pair = new JsonObject();
			pair[keyName] = JsonValue.Create( key );
			pair["prefix"] = JsonValue.Create( map[key] );
			array.Add( pair );
		}

		return array;
	}

	static List<string> Pair( JsonArray array, int index, string keyName, string where )
	{
		var item = SuperuserJson.Item( array, index, where );
		SuperuserJson.Fields( item, keyName + ",prefix", where );
		return new List<string> { SuperuserJson.Text( item, keyName, 64, where ), SuperuserJson.Text( item, "prefix", SuperuserPrefix.MaximumIdLength, where ) };
	}
}

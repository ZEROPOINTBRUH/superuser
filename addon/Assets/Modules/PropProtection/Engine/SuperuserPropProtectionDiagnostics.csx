/// <summary>On-demand host samples shared by all viewers. Visibility, including a model's rank and dominant owner, is decided anew for each page.</summary>
public sealed class SuperuserPropProtectionDiagnostics
{
	const int OverviewSize = 10;
	const int PageSize = 20;
	const double SampleSeconds = 1.0;
	const double ConfirmSeconds = 60.0;
	const int MaximumViewers = 128;

	double _countedAt = -1.0;
	double _modelsAt = -1.0;
	int _ownerVersion;
	int _modelVersion;
	Dictionary<string, int> _props = new Dictionary<string, int>();
	Dictionary<string, int> _awake = new Dictionary<string, int>();
	Dictionary<string, int> _spawns = new Dictionary<string, int>();
	Dictionary<string, Dictionary<string, int>> _models = new Dictionary<string, Dictionary<string, int>>();
	Dictionary<string, int> _totals = new Dictionary<string, int>();
	List<string> _visible = new List<string>();
	List<string> _ranked = new List<string>();
	Dictionary<Guid, Dictionary<string, string>> _tokens = new Dictionary<Guid, Dictionary<string, string>>();
	Dictionary<Guid, double> _shownAt = new Dictionary<Guid, double>();

	/// <summary>The overview is just the ten largest live owners. Full pages also include people whose last spawn was removed.</summary>
	public string Owners( SuperuserPropProtectionProps registry, Connection caller, string key, string search, int page )
	{
		if ( key != "" && key != "props" && key != "awake" && key != "spawns" ) return null;
		var now = RealTime.NowDouble;
		if ( now - _countedAt >= SampleSeconds || (!registry.Cleaning && _ownerVersion != registry.RemovalVersion) )
		{
			_ownerVersion = registry.RemovalVersion;
			registry.CountOwners( _props );
			registry.CountAwake( _awake );
			registry.Activity.Recent( SuperuserPropProtectionState.Now(), _spawns );
			foreach ( var id in _spawns.Keys )
				if ( !_props.ContainsKey( id ) ) _props[id] = 0;
			_countedAt = now;
		}

		var overview = key == "";
		var counts = key == "awake" ? _awake : key == "spawns" ? _spawns : _props;
		var lower = search.ToLowerInvariant();
		_ranked.Clear();
		foreach ( var id in _props.Keys )
		{
			if ( (overview && _props[id] == 0) || Superuser.IsHidden( id, caller ) ) continue;
			if ( lower != "" && !id.Contains( lower ) && !Name( id ).ToLowerInvariant().Contains( lower ) ) continue;
			if ( !counts.ContainsKey( id ) ) counts[id] = 0;
			_ranked.Add( id );
		}
		Rank( counts );
		var count = overview ? Math.Min( OverviewSize, _ranked.Count ) : _ranked.Count;
		var first = First( page, count );
		var items = new JsonArray();
		for ( var i = first; i < count && i < first + PageSize; i++ )
		{
			var id = _ranked[i];
			var item = new JsonObject();
			item["id"] = JsonValue.Create( id );
			item["name"] = JsonValue.Create( Name( id ) );
			item["props"] = JsonValue.Create( _props[id] );
			item["awake"] = JsonValue.Create( Value( _awake, id ) );
			item["spawns"] = JsonValue.Create( Value( _spawns, id ) );
			items.Add( item );
		}
		return Page( items, count );
	}

	/// <summary>Only owners the viewer sees contribute to the counts, labels, sort or page total.</summary>
	public string Models( SuperuserPropProtectionProps registry, Connection caller, string search, int page )
	{
		var now = RealTime.NowDouble;
		if ( now - _modelsAt >= SampleSeconds || (!registry.Cleaning && _modelVersion != registry.RemovalVersion) )
		{
			_modelVersion = registry.RemovalVersion;
			registry.CountModels( _models );
			_modelsAt = now;
		}
		var lower = search.ToLowerInvariant();
		_totals.Clear();
		_visible.Clear();
		foreach ( var id in _models.Keys )
		{
			if ( Superuser.IsHidden( id, caller ) ) continue;
			_visible.Add( id );
			var models = _models[id];
			foreach ( var path in models.Keys ) _totals[path] = Value( _totals, path ) + models[path];
		}
		_ranked.Clear();
		foreach ( var path in _totals.Keys )
			if ( lower == "" || path.Contains( lower ) || Title( path ).ToLowerInvariant().Contains( lower ) ) _ranked.Add( path );
		Rank( _totals );

		var previous = Tokens( caller, now );
		var current = new Dictionary<string, string>();
		var first = First( page, _ranked.Count );
		var items = new JsonArray();
		for ( var i = first; i < _ranked.Count && i < first + PageSize; i++ )
		{
			var path = _ranked[i];
			var token = previous is not null && previous.ContainsKey( path ) ? previous[path] : Guid.NewGuid().ToString( "N" );
			current[path] = token;
			items.Add( ModelRow( path, token ) );
		}
		if ( !_tokens.ContainsKey( caller.Id ) && _tokens.Count >= MaximumViewers )
		{
			_tokens.Clear();
			_shownAt.Clear();
		}
		_tokens[caller.Id] = current;
		_shownAt[caller.Id] = now;
		return Page( items, _ranked.Count );
	}

	JsonObject ModelRow( string path, string token )
	{
		var first = "";
		var second = "";
		var owners = 0;
		foreach ( var id in _visible )
		{
			if ( !_models[id].ContainsKey( path ) ) continue;
			owners++;
			if ( Ahead( id, first, path ) )
			{
				second = first;
				first = id;
			}
			else if ( Ahead( id, second, path ) ) second = id;
		}
		var summary = Name( first );
		if ( second != "" ) summary += $" ({_models[first][path]}), {Name( second )} ({_models[second][path]})";
		if ( owners > 2 ) summary += $" +{owners - 2}";
		var item = new JsonObject();
		item["model"] = JsonValue.Create( path );
		item["title"] = JsonValue.Create( Title( path ) );
		item["count"] = JsonValue.Create( _totals[path] );
		item["owners"] = JsonValue.Create( summary );
		item["id"] = JsonValue.Create( first );
		item["token"] = JsonValue.Create( token );
		return item;
	}

	bool Ahead( string id, string other, string path )
	{
		if ( other == "" ) return true;
		var count = _models[id][path];
		var compared = _models[other][path];
		return count > compared || (count == compared && string.CompareOrdinal( id, other ) < 0);
	}

	// Only the last displayed page of this connection can be confirmed. A refresh keeps a token only for the very same path.
	Dictionary<string, string> Tokens( Connection caller, double now )
	{
		if ( caller is null || !_shownAt.ContainsKey( caller.Id ) || now - _shownAt[caller.Id] > ConfirmSeconds ) return null;
		return _tokens[caller.Id];
	}

	/// <summary>Consumes a host-issued token once. Never interpret an argument as a path or a partial match.</summary>
	public string TakeModel( Connection caller, string token )
	{
		var tokens = Tokens( caller, RealTime.NowDouble );
		if ( tokens is null ) return null;
		string selected = null;
		foreach ( var path in tokens.Keys )
		{
			if ( tokens[path] != token ) continue;
			selected = path;
			break;
		}
		if ( selected is not null ) tokens.Remove( selected );
		return selected;
	}

	public void Left( Connection player )
	{
		_tokens.Remove( player.Id );
		_shownAt.Remove( player.Id );
	}

	public static string Events( SuperuserPropProtectionActivity activity )
	{
		var items = activity.Events( SuperuserPropProtectionState.Now(), PageSize );
		return Page( items, items.Count );
	}

	static int First( int page, int count ) => Math.Clamp( page, 0, Math.Max( 0, (count - 1) / PageSize ) ) * PageSize;

	static int Value( Dictionary<string, int> counts, string key ) => counts.ContainsKey( key ) ? counts[key] : 0;

	void Rank( Dictionary<string, int> counts )
	{
		_ranked.Sort( ( a, b ) => counts[a] == counts[b] ? string.CompareOrdinal( a, b ) : counts[b] - counts[a] );
	}

	static string Name( string id )
	{
		var name = Superuser.SeenName( id );
		return string.IsNullOrEmpty( name ) ? id : name;
	}

	static string Title( string path )
	{
		var name = path.Substring( path.LastIndexOf( '/' ) + 1 );
		var extension = name.LastIndexOf( '.' );
		if ( extension > 0 ) name = name.Substring( 0, extension );
		return name.Replace( '_', ' ' ).Replace( '-', ' ' ).ToTitleCase();
	}

	static string Page( JsonArray items, int count )
	{
		var result = new JsonObject();
		result["count"] = JsonValue.Create( count );
		result["items"] = items;
		return result.ToJsonString();
	}
}

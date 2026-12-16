/// <summary>Only committed shapes enforce. A draft belongs to one connection and is sent only to that editor.</summary>
public sealed class SuperuserGameplayZones
{
	const string Permission = "gameplay.zones";
	string _map = "";
	string _file;
	float _checkAt;
	List<SuperuserGameplayZone> _saved = new List<SuperuserGameplayZone>();
	Dictionary<Guid, SuperuserGameplayZone> _drafts = new Dictionary<Guid, SuperuserGameplayZone>();
	Dictionary<Guid, float> _next = new Dictionary<Guid, float>();

	public static void Register()
	{
		Superuser.Permission( Permission, "Edit prop-free areas", "Draw, change and remove prop-free areas on this map.", "admin" );
		Superuser.Command( new SuperuserCommandDescriptor( "propzone", Permission, "Edit a prop-free area on this map. Example: /propzone edit spawn #39DCAC 256", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "Edit a new or existing area, save, cancel, list or remove.", new List<string> { "edit", "save", "cancel", "list", "remove" } ) )
			.Argument( SuperuserArgumentDescriptor.Text( "name", "Area name for edit or remove, e.g. spawn." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Text( "color", "Outline color, e.g. #39DCAC." ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Integer( "height", "Units above the highest corner (default 256)." ).Between( 16, 16384 ).Optional() ) );
	}

	public static string MapKey( Scene scene )
	{
		var name = "";
		foreach ( var map in scene.GetAllComponents<MapInstance>() )
		{
			if ( string.IsNullOrEmpty( map.MapName ) ) continue;
			if ( name == "" || map.UseMapFromLaunch ) name = map.MapName;
			if ( map.UseMapFromLaunch ) break;
		}
		if ( name == "" && scene.Source is SceneFile source ) name = source.ResourcePath ?? "";
		var hash = name.IndexOf( '#' );
		return (hash < 0 ? name : name.Substring( 0, hash )).Trim().ToLowerInvariant();
	}

	public void Load( Scene scene )
	{
		_checkAt = RealTime.Now + 2f;
		var map = MapKey( scene );
		if ( map == _map ) return;
		_saved.Clear();
		foreach ( var player in Connection.All )
			if ( _drafts.ContainsKey( player.Id ) ) Close( player );
		_drafts.Clear();
		_next.Clear();
		_map = map;
		_file = null;
		if ( map == "" ) { UpdateNames( scene ); return; }
		try
		{
			var key = "gameplay.zones_" + SuperuserSha256.Hex( JsonValue.Create( map ).ToJsonString() ).Substring( 0, 32 );
			var text = Superuser.ModuleRead( key );
			if ( text is not null )
			{
				var data = SuperuserJson.Parse( text );
				if ( SuperuserJson.Text( data, "map", 512, key ) != map ) throw new Exception( "Wrong map in zone file." );
				var items = SuperuserJson.Array( data, "zones", SuperuserCompletion.MaximumZones, key );
				for ( int i = 0; i < items.Count; i++ )
				{
					var zone = SuperuserGameplayZone.Read( SuperuserJson.Item( items, i, key ) );
					if ( zone.Problem() is not null || Find( zone.Name ) is not null ) throw new Exception( "Invalid zone: " + zone.Name );
					_saved.Add( zone );
				}
			}
			_file = key;
		}
		catch ( Exception e )
		{
			_saved.Clear();
			Log.Error( "Superuser: cannot load prop-free areas for " + map + ": " + e.Message );
		}
		UpdateNames( scene );
	}

	// Only players who can run this command get its catalog entry. Never send draft names or coordinates.
	void UpdateNames( Scene scene )
	{
		var host = SuperuserHost.Find( scene );
		if ( host is null || host.State is null ) return;
		var command = host.State.Dispatcher.Find( "propzone" );
		if ( command is null ) return;
		var names = new List<string>();
		foreach ( var zone in _saved ) names.Add( zone.Name );
		names.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		command.Arguments[1].SuggestText( names );
		host.State.Menu.Changed();
	}

	public void Tick( Scene scene )
	{
		if ( RealTime.Now < _checkAt ) return;
		Load( scene );
		if ( _drafts.Count == 0 ) return;
		foreach ( var player in Connection.All )
			if ( _drafts.ContainsKey( player.Id ) && !Superuser.Has( player, Permission ) ) Close( player );
	}

	SuperuserGameplayZone Find( string name )
	{
		foreach ( var zone in _saved ) if ( zone.Name == name ) return zone;
		return null;
	}

	string Store( string name, SuperuserGameplayZone replacement )
	{
		var next = new List<SuperuserGameplayZone>();
		foreach ( var zone in _saved ) if ( zone.Name != name ) next.Add( zone );
		if ( replacement is not null ) next.Add( replacement );
		if ( next.Count > SuperuserCompletion.MaximumZones ) return $"This map already has {SuperuserCompletion.MaximumZones} areas.";
		var data = new JsonObject();
		var items = new JsonArray();
		foreach ( var zone in next ) items.Add( zone.Pack() );
		data["map"] = JsonValue.Create( _map );
		data["zones"] = items;
		var problem = Superuser.ModuleWrite( _file, data.ToJsonString() );
		if ( problem is null )
		{
			_saved = next;
			UpdateNames( Game.ActiveScene );
		}
		return problem;
	}

	public static void Run( Connection caller )
	{
		var net = SuperuserGameplayNet.Find( Game.ActiveScene );
		var hooks = net is null ? null : net.Components.Get<SuperuserGameplayHooks>();
		if ( hooks is null ) { Superuser.Refuse( "unavailable", "Gameplay is not running." ); return; }
		var zones = hooks.Limits.Zones;
		zones.Load( net.Scene );
		var action = Superuser.ArgText( "action" );
		var name = Superuser.HasArg( "name" ) ? Superuser.ArgText( "name" ).ToLowerInvariant() : "";
		var problem = zones.Command( caller, action, name );
		if ( problem is not null ) Superuser.Refuse( "invalid", problem );
	}

	string Command( Connection caller, string action, string name )
	{
		if ( _file is null ) return "No usable map or zone file. Check the server log.";
		if ( action == "list" )
		{
			var names = new List<string>();
			var listing = new JsonObject();
			listing["map"] = JsonValue.Create( _map );
			var items = new JsonArray();
			foreach ( var zone in _saved )
			{
				names.Add( zone.Name + " " + zone.Colour + " (" + zone.Height + ")" );
				var item = new JsonObject();
				item["name"] = JsonValue.Create( zone.Name );
				item["color"] = JsonValue.Create( zone.Colour );
				item["height"] = JsonValue.Create( zone.Height.ToString() );
				item["points"] = JsonValue.Create( zone.Points.Count.ToString() );
				items.Add( item );
			}
			listing["zones"] = items;
			SuperuserHost.Find( Game.ActiveScene ).State.Invocation.Listing = listing;
			Superuser.Reply( _map + ": " + (names.Count == 0 ? "No prop-free areas." : string.Join( ", ", names )) );
			return null;
		}
		if ( action == "edit" || action == "remove" )
		{
			if ( !SuperuserKey.IsValid( name ) || name.Length > 32 ) return "Give an area name of up to 32 characters, e.g. /propzone edit spawn.";
			foreach ( var draft in _drafts.Values ) if ( draft.Name == name ) return "This area is being edited. Save or cancel first.";
			if ( action == "remove" )
			{
				if ( Find( name ) is null ) return "No such area on this map.";
				var error = Store( name, null );
				if ( error is null ) Superuser.Reply( "Removed " + name + " from " + _map + "." );
				return error;
			}
			return Edit( caller, name );
		}
		if ( caller is null || !_drafts.ContainsKey( caller.Id ) ) return "Start with /propzone edit spawn.";
		if ( action == "save" )
		{
			var zone = _drafts[caller.Id];
			var error = zone.Problem() ?? Store( zone.Name, zone );
			if ( error is not null ) return error;
			Superuser.Reply( "Saved " + zone.Name + " on " + _map + "." );
		}
		else Superuser.Reply( "Discarded the draft." );
		Close( caller );
		return null;
	}

	string Edit( Connection caller, string name )
	{
		if ( caller is null ) return "Enter the editor in game.";
		if ( _drafts.ContainsKey( caller.Id ) ) return "Save or cancel your current area first.";
		var existing = Find( name );
		var zone = existing is null ? new SuperuserGameplayZone() : SuperuserGameplayZone.Read( SuperuserJson.Parse( existing.Pack().ToJsonString() ) );
		zone.Name = name;
		if ( Superuser.HasArg( "color" ) )
		{
			var colour = SuperuserColours.Parse( Superuser.ArgText( "color" ) );
			if ( !colour.HasValue ) return "Choose a color, e.g. #39DCAC.";
			zone.Colour = SuperuserColours.Hex( colour.Value );
		}
		if ( Superuser.HasArg( "height" ) ) zone.Height = (int)Superuser.ArgInteger( "height" );
		zone.Bounds();
		_drafts[caller.Id] = zone;
		Send( caller, zone );
		Superuser.Reply( "Editing " + name + ". Left click: point. Right click: undo. Use: color. Reload: save. /propzone cancel discards." );
		return null;
	}

	public void Left( Connection caller )
	{
		_drafts.Remove( caller.Id );
		_next.Remove( caller.Id );
	}

	void Close( Connection caller )
	{
		Left( caller );
		Send( caller, null );
	}

	static void Send( Connection caller, SuperuserGameplayZone zone )
	{
		var net = SuperuserGameplayNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		using ( Rpc.FilterInclude( caller ) ) net.ZoneView( zone is null ? "" : zone.Pack().ToJsonString() );
	}

	public void InputAction( Connection caller, string action, Vector3 point )
	{
		if ( caller is null || !_drafts.ContainsKey( caller.Id ) ) return;
		// Escape must still close the draft immediately after a point, undo or color change.
		if ( action != "cancel" && _next.ContainsKey( caller.Id ) && _next[caller.Id] > RealTime.Now ) return;
		_next[caller.Id] = RealTime.Now + 0.06f;
		if ( !Superuser.Has( caller, Permission ) ) { Close( caller ); return; }
		var zone = _drafts[caller.Id];
		var points = zone.Points;
		if ( action == "save" || action == "cancel" )
		{
			var result = SuperuserJson.Parse( Superuser.RunAnswer( caller, "propzone " + action ) );
			Superuser.Notify( caller, result["text"].GetValue<string>() );
			return;
		}
		if ( action == "undo" && points.Count > 0 ) points.RemoveAt( points.Count - 1 );
		else if ( action == "color" ) zone.Colour = SuperuserGameplayZoneEditor.NextColour( zone.Colour );
		else if ( action == "point" )
		{
			var player = Player.FindForConnection( caller );
			if ( !player.IsValid() || !(player.EyeTransform.Position.Distance( point ) <= 16385f) ) return;
			if ( points.Count >= SuperuserGameplayZone.MaxPoints ) { Superuser.Notify( caller, "At most 32 points per area." ); return; }
			points.Add( new Vector3( MathF.Round( point.x ), MathF.Round( point.y ), MathF.Round( point.z ) ) );
		}
		else return;
		zone.Bounds();
		Send( caller, zone );
	}

	public bool Contains( Vector3 min, Vector3 max )
	{
		foreach ( var zone in _saved ) if ( zone.Overlaps( min, max ) ) return true;
		return false;
	}

	public bool Overlaps( GameObject go )
	{
		if ( _saved.Count == 0 ) return false;
		var box = go.GetBounds();
		return Contains( box.Mins, box.Maxs );
	}

	Vector3 NearestExit( BBox box )
	{
		var best = Vector3.Zero;
		foreach ( var zone in _saved )
		{
			var offsets = new[] {
				new Vector3( zone.High.x - box.Mins.x + 4f, 0f, 0f ),
				new Vector3( zone.Low.x - box.Maxs.x - 4f, 0f, 0f ),
				new Vector3( 0f, zone.High.y - box.Mins.y + 4f, 0f ),
				new Vector3( 0f, zone.Low.y - box.Maxs.y - 4f, 0f )
			};
			foreach ( var offset in offsets )
			{
				if ( best.Length > 0f && offset.Length >= best.Length ) continue;
				if ( !Contains( box.Mins + offset, box.Maxs + offset ) ) best = offset;
			}
		}
		return best;
	}

	public void Guard( SuperuserGameplayPlacement entry )
	{
		if ( _saved.Count == 0 ) return;
		var go = entry.Object;
		var box = go.GetBounds();
		if ( !Contains( box.Mins, box.Maxs ) )
		{
			entry.LastOutside = go.WorldPosition;
			entry.HasOutside = true;
			return;
		}
		var delta = entry.LastOutside - go.WorldPosition;
		if ( !entry.HasOutside || Contains( box.Mins + delta, box.Maxs + delta ) )
		{
			// A new area can cover an old build. Move it clear rather than deleting it.
			delta = NearestExit( box );
		}
		go.WorldPosition += delta;
		go.Transform.ClearInterpolation();
		var body = go.Components.Get<Rigidbody>();
		if ( body is not null ) body.Velocity = Vector3.Zero;
	}
}

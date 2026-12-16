/// <summary>Host store of area volumes and a simple enter notice.</summary>
public sealed class SuperuserAreasNet : Component
{
	class Volume
	{
		public string Name;
		public bool Box;
		public float MinX, MinY, MinZ, MaxX, MaxY, MaxZ;
		public string Message;
	}

	List<Volume> _volumes = new List<Volume>();
	Dictionary<string, string> _inside = new Dictionary<string, string>();

	protected override void OnStart() => Load();

	protected override void OnUpdate()
	{
		if ( !SuperuserHost.IsHostMachine() || !Superuser.IsReady() ) return;
		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			if ( player is null || player.Network.Owner is null ) continue;
			var id = player.Network.Owner.SteamId.ToString();
			var at = player.WorldPosition;
			var name = "";
			foreach ( var volume in _volumes )
			{
				var hit = volume.Box && SuperuserAreasShape.Box( at.x, at.y, at.z, volume.MinX, volume.MinY, volume.MinZ, volume.MaxX, volume.MaxY, volume.MaxZ );
				if ( hit ) name = volume.Name;
			}
			var previous = _inside.ContainsKey( id ) ? _inside[id] : "";
			if ( name == previous ) continue;
			_inside[id] = name;
			if ( name == "" ) continue;
			var message = "";
			foreach ( var volume in _volumes )
				if ( volume.Name == name ) message = volume.Message;
			if ( message != "" ) Superuser.Notify( player.Network.Owner, message );
		}
	}

	public void Add( string name, string detail )
	{
		name = (name ?? "").Trim();
		var parts = (detail ?? "").Split( ' ', StringSplitOptions.RemoveEmptyEntries );
		if ( name == "" || parts.Length < 7 || parts[0] != "box" )
		{
			Superuser.Refuse( "invalid", "Usage: /area add <name> box minx miny minz maxx maxy maxz message" );
			return;
		}

		var volume = new Volume { Name = name, Box = true, Message = string.Join( " ", parts.Skip( 7 ) ) };
		if ( !float.TryParse( parts[1], out volume.MinX ) || !float.TryParse( parts[2], out volume.MinY ) || !float.TryParse( parts[3], out volume.MinZ )
			|| !float.TryParse( parts[4], out volume.MaxX ) || !float.TryParse( parts[5], out volume.MaxY ) || !float.TryParse( parts[6], out volume.MaxZ ) )
		{
			Superuser.Refuse( "invalid", "The box needs six numbers." );
			return;
		}

		RemoveSilent( name );
		_volumes.Add( volume );
		Save();
		Superuser.Reply( $"Added area {name}." );
	}

	public void Remove( string name )
	{
		if ( !RemoveSilent( name ) )
		{
			Superuser.Refuse( "notfound", "There is no area with that name." );
			return;
		}

		Save();
		Superuser.Reply( $"Removed area {name}." );
	}

	bool RemoveSilent( string name )
	{
		for ( int i = 0; i < _volumes.Count; i++ )
			if ( _volumes[i].Name == name )
			{
				_volumes.RemoveAt( i );
				return true;
			}
		return false;
	}

	void Save()
	{
		var items = new JsonArray();
		foreach ( var volume in _volumes )
		{
			var json = new JsonObject();
			json["name"] = JsonValue.Create( volume.Name );
			json["box"] = JsonValue.Create( true );
			json["minx"] = JsonValue.Create( volume.MinX );
			json["miny"] = JsonValue.Create( volume.MinY );
			json["minz"] = JsonValue.Create( volume.MinZ );
			json["maxx"] = JsonValue.Create( volume.MaxX );
			json["maxy"] = JsonValue.Create( volume.MaxY );
			json["maxz"] = JsonValue.Create( volume.MaxZ );
			json["message"] = JsonValue.Create( volume.Message ?? "" );
			items.Add( json );
		}
		var root = new JsonObject();
		root["volumes"] = items;
		Superuser.ModuleWrite( SuperuserAreasModule.File, root.ToJsonString() );
	}

	void Load()
	{
		_volumes.Clear();
		try
		{
			var text = Superuser.ModuleRead( SuperuserAreasModule.File );
			if ( text is null ) return;
			var root = SuperuserJson.Parse( text );
			if ( root["volumes"] is not JsonArray volumes ) return;
			foreach ( var item in volumes )
			{
				if ( item is not JsonObject json ) continue;
				_volumes.Add( new Volume
				{
					Name = SuperuserJson.Text( json, "name", 64, "area" ),
					Box = true,
					MinX = Num( json, "minx" ),
					MinY = Num( json, "miny" ),
					MinZ = Num( json, "minz" ),
					MaxX = Num( json, "maxx" ),
					MaxY = Num( json, "maxy" ),
					MaxZ = Num( json, "maxz" ),
					Message = SuperuserJson.Text( json, "message", 200, "area" ),
				} );
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "Areas: couldn't read volumes: " + e.Message );
		}
	}

	static float Num( JsonObject json, string name )
	{
		var value = json[name];
		if ( value is null ) return 0f;
		return float.TryParse( value.ToString(), out var number ) ? number : 0f;
	}

	public void Halt() => _volumes.Clear();

	public static SuperuserAreasNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserAreasNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	public static void Ensure( Scene scene )
	{
		if ( Find( scene ) is not null ) return;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser areas";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		holder.NetworkMode = NetworkMode.Never;
		Superuser.Own( holder );
		holder.Components.Create<SuperuserAreasNet>();
	}
}

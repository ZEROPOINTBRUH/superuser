/// <summary>Rotates saved advert lines on the host.</summary>
public sealed class SuperuserBroadcastsNet : Component
{
	List<string> _lines = new List<string>();
	int _next;
	float _at;

	/// <summary>The saved lines, one per row, for the Broadcasts page.</summary>
	[Sync( SyncFlags.FromHost )] public string Body { get; set; } = "";

	protected override void OnUpdate()
	{
		if ( !SuperuserHost.IsHostMachine() || !Superuser.IsReady() ) return;
		if ( _lines.Count == 0 ) Load();
		if ( _lines.Count == 0 ) return;
		if ( RealTime.Now < _at ) return;
		_at = RealTime.Now + (float)Superuser.SettingNumber( "broadcasts.interval" );
		var template = _lines[_next % _lines.Count];
		_next++;
		var map = SuperuserPlayerCommandsServer.CurrentMap();
		var host = Networking.ServerName ?? "";
		var told = 0;
		foreach ( var player in Connection.All )
		{
			if ( ++told > 256 ) break;
			Superuser.Notify( player, SuperuserBroadcastsText.Fill( template, player.DisplayName, map, host ) );
		}
		var seconds = (int)Superuser.SettingNumber( "broadcasts.center" );
		if ( seconds > 0 ) Announce( SuperuserBroadcastsText.Fill( template, "", map, host ) );
	}

	[Rpc.Host]
	public void AskSave( string json )
	{
		var caller = Rpc.Caller ?? Connection.Local;
		if ( caller is null || !Superuser.Has( caller, SuperuserBroadcastsModule.Manage ) ) return;
		if ( (json ?? "").Length > 8000 ) return;
		try
		{
			var root = SuperuserJson.Parse( json );
			SuperuserJson.Texts( root, "lines", 32, 240, "broadcasts" );
			var problem = Superuser.ModuleWrite( SuperuserBroadcastsModule.File, json );
			if ( problem is not null ) Log.Warning( "Broadcasts: " + problem );
			else
			{
				_lines.Clear();
				Load();
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "Broadcasts: save refused: " + e.Message );
		}
	}

	void Load()
	{
		_lines.Clear();
		try
		{
			var text = Superuser.ModuleRead( SuperuserBroadcastsModule.File );
			if ( text is null ) return;
			var root = SuperuserJson.Parse( text );
			foreach ( var line in SuperuserJson.Texts( root, "lines", 32, 240, "broadcasts" ) )
				if ( line != "" ) _lines.Add( line );
			Body = string.Join( "\n", _lines );
		}
		catch ( Exception e )
		{
			Log.Warning( "Broadcasts: couldn't read lines: " + e.Message );
		}
	}

	static void Announce( string text )
	{
		var net = SuperuserPlayerCommandsNet.Find( Game.ActiveScene );
		if ( net is not null ) net.Announce( text );
	}

	public void Halt() => _lines.Clear();

	public static SuperuserBroadcastsNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserBroadcastsNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	public static void Ensure( Scene scene )
	{
		if ( Find( scene ) is not null ) return;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser broadcasts";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		holder.Components.Create<SuperuserBroadcastsNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
	}
}

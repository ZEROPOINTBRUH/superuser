/// <summary>
/// sTime on the network: one object the host spawns while the module runs. <see cref="Times"/> (synced from the host,
/// sent again every 20 seconds and when someone joins or the setting changes) holds the total playtime of every player
/// online and whether the scoreboard shows it; every machine with a screen puts it on Sandbox's scoreboard
/// (<see cref="SuperuserSTimeScoreboard"/>).
/// </summary>
public sealed class SuperuserSTimeNet : Component
{
	const float SendSeconds = 20f;
	const int MostPlayers = 256;
	const int MostIdLength = 32;

	SuperuserSTimeScoreboard _board;
	Dictionary<string, long> _minutes = new Dictionary<string, long>();
	string _read = "";
	float _sentAt = -100f;
	bool _halted;

	/// <summary>{"on":1,"ids":[…],"minutes":[…]}: only the host writes it.</summary>
	[Sync( SyncFlags.FromHost )] public string Times { get; set; } = "";

	/// <summary>Whether the scoreboard shows the Time column, as the host last said.</summary>
	public bool ScoreboardOn { get; private set; }

	/// <summary>Bumped each time <see cref="Times"/> was read again: cells redraw only then.</summary>
	public int Version { get; private set; }

	/// <summary>A player's total playtime in minutes, as the host last sent it; -1 when not known.</summary>
	public long Minutes( string steamId ) => steamId is not null && _minutes.ContainsKey( steamId ) ? _minutes[steamId] : -1L;

	protected override void OnUpdate()
	{
		if ( _halted ) return;
		if ( SuperuserHost.IsHostMachine() && Superuser.IsReady() && RealTime.Now - _sentAt >= SendSeconds ) Send();
		Read();
		var local = Connection.Local;
		if ( local is not null && local.IsDedicatedServer ) return;
		if ( _board is null ) _board = new SuperuserSTimeScoreboard();
		_board.Tick( this );
	}

	protected override void OnDestroy()
	{
		Halt();
	}

	/// <summary>The times go out again on the next frame (someone joined, the setting changed).</summary>
	public void Resend()
	{
		_sentAt = -100f;
	}

	/// <summary>The module stopped: the scoreboard column goes.</summary>
	public void Halt()
	{
		_halted = true;
		var board = _board;
		_board = null;
		if ( board is not null ) board.Stop();
	}

	void Send()
	{
		_sentAt = RealTime.Now;
		var times = Superuser.Playtimes();
		var ids = new JsonArray();
		var minutes = new JsonArray();
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > MostPlayers ) break;
			var id = connection.SteamId.ToString();
			if ( !times.ContainsKey( id ) ) continue;
			ids.Add( JsonValue.Create( id ) );
			minutes.Add( JsonValue.Create( times[id] / 60L ) );
		}

		var root = new JsonObject();
		root["on"] = JsonValue.Create( Superuser.SettingBool( SuperuserSTimeModule.ScoreboardSetting ) ? 1L : 0L );
		root["ids"] = ids;
		root["minutes"] = minutes;
		var text = root.ToJsonString();
		if ( text != Times ) Times = text;
	}

	void Read()
	{
		var text = Times ?? "";
		if ( text == _read ) return;
		_read = text;
		_minutes.Clear();
		ScoreboardOn = false;
		Version++;
		if ( text == "" ) return;
		try
		{
			var where = "sTime times";
			var root = SuperuserJson.Parse( text );
			ScoreboardOn = SuperuserJson.Long( root, "on", where ) == 1L;
			var ids = SuperuserJson.Texts( root, "ids", MostPlayers, MostIdLength, where );
			var minutes = SuperuserJson.Longs( root, "minutes", MostPlayers, where );
			for ( var i = 0; i < ids.Count && i < minutes.Count; i++ ) _minutes[ids[i]] = minutes[i];
		}
		catch ( Exception e )
		{
			Log.Warning( "sTime: couldn't read the host's playtimes: " + e.Message );
		}
	}

	/// <summary>The object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserSTimeNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserSTimeNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static SuperuserSTimeNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser sTime";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserSTimeNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}
}

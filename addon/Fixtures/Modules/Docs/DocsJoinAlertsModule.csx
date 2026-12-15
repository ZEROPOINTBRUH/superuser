/// <summary>
/// Join and leave events with a module file: staff with joinalerts.see hear when a player joins the server for the
/// first time, and how long a returning player was away. First and last visits are kept in the module's file.
/// </summary>
public sealed class DocsJoinAlertsModule : SuperuserModule
{
	const string File = "joinalerts.seen";
	const string See = "joinalerts.see";
	const int MostPlayers = 2000;

	// Steam ID → when they last left, in Unix seconds
	Dictionary<string, long> _lastLeft = new Dictionary<string, long>();

	public override string Id() => "joinalerts";
	public override string Title() => "Join alerts";
	public override string Description() => "Tells staff about first-time players and returning ones.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( See, "Join alerts", "A chat line when a player joins for the first time or comes back.", "moderator" );
		_lastLeft = Load();
	}

	// Also called for every player already online when the module starts
	public override void OnJoin( Connection player )
	{
		var id = player.SteamId.ToString();
		if ( !_lastLeft.ContainsKey( id ) )
		{
			Tell( $"{player.DisplayName} joined for the first time." );
			return;
		}

		var hours = (Now() - _lastLeft[id]) / 3600;
		if ( hours >= 24 ) Tell( $"{player.DisplayName} is back after {hours / 24} days." );
	}

	public override void OnLeave( Connection player )
	{
		var id = player.SteamId.ToString();
		if ( !_lastLeft.ContainsKey( id ) && _lastLeft.Count >= MostPlayers ) return;
		_lastLeft[id] = Now();
		var problem = Save();
		if ( problem is not null ) Log.Warning( "Join alerts: not saved: " + problem );
	}

	// A chat line to every online player who holds the permission
	static void Tell( string text )
	{
		foreach ( var connection in Connection.All )
			if ( Superuser.Has( connection, See ) ) Superuser.Notify( connection, text );
	}

	// Unix seconds (DateTime.UtcNow counts 100 ns ticks from the year 1)
	static long Now() => (DateTime.UtcNow.Ticks - 621355968000000000) / 10000000;

	Dictionary<string, long> Load()
	{
		var seen = new Dictionary<string, long>();
		try
		{
			var text = Superuser.ModuleRead( File );
			if ( text is null ) return seen;
			var players = JsonNode.Parse( text )["players"].AsArray();
			for ( int i = 0; i < players.Count && i < MostPlayers; i++ )
				seen[players[i]["id"].GetValue<string>()] = players[i]["left"].GetValue<long>();
		}
		catch ( Exception e )
		{
			Log.Warning( "Join alerts: the saved visits couldn't be read: " + e.Message );
		}

		return seen;
	}

	string Save()
	{
		var players = new JsonArray();
		foreach ( var id in _lastLeft.Keys )
		{
			var item = new JsonObject();
			item["id"] = JsonValue.Create( id );
			item["left"] = JsonValue.Create( _lastLeft[id] );
			players.Add( item );
		}

		var root = new JsonObject();
		root["players"] = players;
		return Superuser.ModuleWrite( File, root.ToJsonString() );
	}
}

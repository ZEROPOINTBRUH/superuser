/// <summary>
/// sTime: how long players have played on this server. Their session and total time are what Superuser keeps of every
/// player (sessions and playtime, shown in their profile too); sTime puts them where people look: /playtime (your own,
/// or anyone's with stime.others), /toptime and the top players list on its Modules page, and a Time column on
/// Sandbox's scoreboard. sPromote builds on it.
/// </summary>
public sealed class SuperuserSTimeModule : SuperuserModule
{
	public const string SelfPermission = "stime.self";
	public const string OthersPermission = "stime.others";
	public const string TopPermission = "stime.top";
	public const string ScoreboardSetting = "stime.scoreboard";
	public const string TopList = "stime.top";
	const int TopLines = 10;
	const int PageSize = 20;
	const int MostConnections = 256;
	const int MostSeen = 1500;

	public override string Id() => "stime";
	public override string Title() => "sTime";
	public override string Description() => "Players' session and total playtime: /playtime, the top players, and a Time column on the scoreboard.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( SelfPermission, "Own playtime", "See your own session and total playtime with /playtime.", "player" );
		Superuser.Permission( OthersPermission, "Anyone's playtime", "See any player's playtime with /playtime <player>.", "moderator" );
		Superuser.Permission( TopPermission, "Top players", "See the players with the most playtime with /toptime.", "player" );
		Superuser.Command( new SuperuserCommandDescriptor( "playtime", OthersPermission, "Show a player's playtime this session and in total (yours when left out).", SuperuserExecutionPolicy.ReadOnly )
			.OrNarrow( SelfPermission )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose playtime: their name or Steam ID.", SuperuserTargetPolicy.AnyPlayer ).Optional() ) );
		Superuser.Command( new SuperuserCommandDescriptor( "toptime", TopPermission, "The players with the most playtime, 10 a page.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Integer( "page", "Which page, 1 first." ).Between( 1.0, 1000.0 ).Optional() ) );
		Superuser.Setting( ScoreboardSetting, "bool", "true", 0.0, 0.0, "", "Display", "", "Time on the scoreboard",
			"Adds a Time column with each player's total playtime to the scoreboard.", false );
		Superuser.MenuList( TopList, "" );
		SuperuserSTimeNet.Ensure( Game.ActiveScene ).Resend();
	}

	public override void Stop()
	{
		var net = SuperuserSTimeNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		net.Halt();
		net.GameObject.Destroy();
	}

	public override void OnSettingChanged( string key )
	{
		if ( key != ScoreboardSetting ) return;
		var net = SuperuserSTimeNet.Find( Game.ActiveScene );
		if ( net is not null ) net.Resend();
	}

	public override void OnJoin( Connection player )
	{
		var net = SuperuserSTimeNet.Find( Game.ActiveScene );
		if ( net is not null ) net.Resend();
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command == "toptime" ) Top();
		else Playtime( caller );
	}

	static void Playtime( Connection caller )
	{
		var self = caller is null ? "" : caller.SteamId.ToString();
		var id = Superuser.HasArg( "target" ) ? Superuser.ArgPlayer( "target" ) : self;
		if ( id == "" )
		{
			Superuser.Refuse( "invalid", "Name a player: the console has no playtime of its own." );
			return;
		}

		if ( caller is not null && id != self && !Superuser.Has( caller, OthersPermission ) )
		{
			Superuser.Refuse( "denied", "You may only see your own playtime." );
			return;
		}

		var total = Superuser.Playtime( id );
		if ( total < 0L )
		{
			Superuser.Refuse( "notfound", "That player hasn't played on this server." );
			return;
		}

		var name = id == self ? "You" : Superuser.SeenName( id );
		var session = Superuser.SessionTime( id );
		var sessions = Superuser.Sessions( id );
		var now = session > 0L ? SuperuserSTimeText.Long( session ) + " this session, " : "";
		var word = sessions == 1 ? "session" : "sessions";
		Superuser.Reply( $"{name}: {now}{SuperuserSTimeText.Long( total )} in total over {sessions} {word}." );
	}

	static void Top()
	{
		var page = Superuser.HasArg( "page" ) ? (int)Superuser.ArgInteger( "page" ) - 1 : 0;
		var ranked = Ranked( "" );
		var first = page * TopLines;
		if ( ranked.Count == 0 )
		{
			Superuser.Reply( "Nobody has played here yet." );
			return;
		}

		if ( first >= ranked.Count )
		{
			var pages = (ranked.Count + TopLines - 1) / TopLines;
			Superuser.Refuse( "invalid", pages == 1 ? "There is only 1 page." : $"There are {pages} pages." );
			return;
		}

		for ( var i = first; i < ranked.Count && i < first + TopLines; i++ )
			Superuser.Reply( $"{i + 1}. {Superuser.SeenName( ranked[i] )}: {SuperuserSTimeText.Long( Superuser.Playtime( ranked[i] ) )}" );
	}

	/// <summary>Every seen player whose name or Steam ID matches <paramref name="search"/> ("" all), most playtime first.</summary>
	public static List<string> Ranked( string search )
	{
		var seconds = Superuser.Playtimes();
		var lower = (search ?? "").Trim().ToLowerInvariant();
		var matched = new List<string>();
		var seen = 0;
		foreach ( var id in seconds.Keys )
		{
			if ( ++seen > MostSeen ) break;
			if ( lower != "" && !id.Contains( lower ) && !Superuser.SeenName( id ).ToLowerInvariant().Contains( lower ) ) continue;
			matched.Add( id );
		}

		matched.Sort( ( a, b ) => seconds[a] != seconds[b] ? seconds[b].CompareTo( seconds[a] ) : string.CompareOrdinal( a, b ) );
		return matched;
	}

	/// <summary>The top players list on the module's page: {"count","items":[{"steamId","name","seconds","sessions","last","online","place"}]}.</summary>
	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		if ( list != TopList ) return null;
		var ranked = Ranked( search );
		var first = Math.Clamp( page, 0, Math.Max( 0, (ranked.Count - 1) / PageSize ) ) * PageSize;
		var online = Online();
		var items = new JsonArray();
		for ( var i = first; i < ranked.Count && i < first + PageSize; i++ )
		{
			var id = ranked[i];
			var item = new JsonObject();
			item["steamId"] = JsonValue.Create( id );
			item["name"] = JsonValue.Create( Superuser.SeenName( id ) );
			item["place"] = JsonValue.Create( i + 1 );
			item["seconds"] = JsonValue.Create( Superuser.Playtime( id ) );
			item["sessions"] = JsonValue.Create( Superuser.Sessions( id ) );
			item["last"] = JsonValue.Create( Superuser.LastSeen( id ) );
			item["online"] = JsonValue.Create( online.Contains( id ) );
			items.Add( item );
		}

		var root = new JsonObject();
		root["count"] = JsonValue.Create( ranked.Count );
		root["items"] = items;
		return root.ToJsonString();
	}

	static HashSet<string> Online()
	{
		var ids = new HashSet<string>();
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > MostConnections ) break;
			ids.Add( connection.SteamId.ToString() );
		}

		return ids;
	}
}

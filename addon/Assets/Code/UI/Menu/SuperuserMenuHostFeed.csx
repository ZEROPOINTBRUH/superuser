/// <summary>
/// The menu's real data: the host's. On every machine it says hello to the host once per host (the host enlists
/// anyone made staff later itself); the
/// host answers only staff, pushing what they may see as it changes, and the version of every paged list. Requests
/// the menu queues go to the host as commands (answered to the menu, not the chat box); pages screens ask for go one
/// at a time, the next page fetched ahead once; a list whose version moved is fetched again only where screens still
/// show it. Losing staff access wipes everything held. Outranks the stand-in feed.
/// </summary>
public sealed class SuperuserMenuHostFeed : SuperuserMenuFeed
{
	const int MostAsked = 64;
	const int MostMessages = 64;

	const float AnswerSeconds = 5f;

	Guid _hostId;
	bool _hello;
	List<float> _askedTimes = new List<float>();
	int _nextId = 1;
	List<int> _askedIds = new List<int>();
	List<SuperuserMenuPage> _askedPages = new List<SuperuserMenuPage>();
	List<string> _commandIds = new List<string>();
	List<int> _commandRequests = new List<int>();
	Dictionary<string, int> _versions = new Dictionary<string, int>();
	List<int> _logIds = new List<int>();
	List<SuperuserMenuLogPage> _logPages = new List<SuperuserMenuLogPage>();
	HashSet<string> _prefetched = new HashSet<string>();

	public override int Priority() => 10;

	public override void Update( object data )
	{
		var menu = data as SuperuserMenuData;
		if ( menu is null ) return;
		var host = SuperuserHost.Find( Game.ActiveScene );
		if ( host is null ) return;
		if ( !_hello || !_hostId.Equals( host.Id ) )
		{
			_hello = true;
			_hostId = host.Id;
			Send( host, "{\"op\":\"hello\"}" );
		}

		Receive( menu, host );
		Ask( menu, host );
		Fetch( menu, host );
		FetchLogs( menu, host );
	}

	// ---- To the host

	void Send( SuperuserHost host, string json )
	{
		if ( Connection.Local is null ) return;
		if ( host.State is not null ) host.State.Menu.Ask( host.State, host, Connection.Local, json );
		else host.MenuAsk( json );
	}

	// Commands go as the command bar's do, under ids whose answers come back to the menu
	void Ask( SuperuserMenuData menu, SuperuserHost host )
	{
		var requests = menu.Requests();
		for ( int i = 0; i < requests.Count; i++ )
		{
			var request = requests[i];
			if ( request.Sent ) continue;
			request.Sent = true;
			if ( host.State is not null )
			{
				var result = SuperuserCommandRunner.Run( host.State, host, Connection.Local, request.Command );
				if ( result.Outcome == "success" ) request.Undo = result.Undo;
				request.Listing = result.Listing;
				menu.Answer( request.Request, result.Outcome == "success", result.Message );
				break;
			}

			var id = Guid.NewGuid().ToString();
			host.Client.Quiet( id );
			_commandIds.Add( id );
			_commandRequests.Add( request.Request );
			if ( _commandIds.Count > MostAsked )
			{
				_commandIds.RemoveAt( 0 );
				_commandRequests.RemoveAt( 0 );
			}

			host.Ask( SuperuserRequest.Write( id, request.Command ) );
		}
	}

	// Pages screens asked for (and the next one after each, once)
	void Fetch( SuperuserMenuData menu, SuperuserHost host )
	{
		Expire();
		var pages = menu.Pages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.Sent ) continue;
			page.Sent = true;
			string list = page.Query.List;
			if ( list == "commands" )
			{
				SuperuserMenuCommandPages.Fill( menu, page );
				menu.Answered( page );
				continue;
			}

			var id = _nextId++;
			_askedIds.Add( id );
			_askedPages.Add( page );
			_askedTimes.Add( RealTime.Now );
			if ( _askedIds.Count > MostAsked ) Unask( 0 );

			Send( host, PageJson( id, page.Query ) );
		}
	}

	// Log pages the Logs section asked for, each once (the data asks again for one that failed or got no answer)
	void FetchLogs( SuperuserMenuData menu, SuperuserHost host )
	{
		var pages = menu.LogPages();
		for ( int i = 0; i < pages.Count; i++ )
		{
			var page = pages[i];
			if ( page.State != "pending" || _logPages.IndexOf( page ) >= 0 ) continue;
			var id = _nextId++;
			_logIds.Add( id );
			_logPages.Add( page );
			if ( _logIds.Count > MostAsked )
			{
				_logIds.RemoveAt( 0 );
				_logPages.RemoveAt( 0 );
			}

			Send( host, LogJson( id, page.Query ) );
		}
	}

	static string LogJson( int id, SuperuserMenuLogQuery query )
	{
		var json = new JsonObject();
		json["op"] = JsonValue.Create( "log" );
		json["id"] = JsonValue.Create( id );
		json["kind"] = JsonValue.Create( query.Kind );
		json["command"] = JsonValue.Create( query.Command );
		json["actor"] = JsonValue.Create( query.Actor );
		json["target"] = JsonValue.Create( query.Target );
		json["outcome"] = JsonValue.Create( query.Outcome );
		json["page"] = JsonValue.Create( query.Page );
		return json.ToJsonString();
	}

	// A page whose answer didn't come (lost, or the host was busy) is asked for again
	void Expire()
	{
		for ( int i = _askedIds.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - _askedTimes[i] < AnswerSeconds ) continue;
			_askedPages[i].Sent = false;
			Unask( i );
		}
	}

	void Unask( int index )
	{
		_askedIds.RemoveAt( index );
		_askedPages.RemoveAt( index );
		_askedTimes.RemoveAt( index );
	}

	static string PageJson( int id, SuperuserMenuQuery query )
	{
		var json = new JsonObject();
		json["op"] = JsonValue.Create( "page" );
		json["id"] = JsonValue.Create( id );
		json["list"] = JsonValue.Create( query.List );
		json["key"] = JsonValue.Create( query.Key );
		json["search"] = JsonValue.Create( query.Search );
		json["page"] = JsonValue.Create( query.Page );
		return json.ToJsonString();
	}

	// ---- From the host

	void Receive( SuperuserMenuData menu, SuperuserHost host )
	{
		foreach ( var json in host.Client.TakeMenuAnswers() ) Answered( menu, json );
		var messages = host.Client.TakeMenu();
		for ( int i = 0; i < messages.Count && i < MostMessages; i++ )
		{
			try
			{
				var message = SuperuserJson.Parse( messages[i] );
				string op = SuperuserMenuHostRows.Text( message, "op" );
				if ( op == "state" ) SuperuserMenuHostState.Apply( menu, message, _versions );
				else if ( op == "page" ) Paged( menu, message );
				else if ( op == "log" ) LogPaged( menu, message );
			}
			catch ( Exception e )
			{
				Log.Warning( "Superuser: menu data from the host couldn't be read: " + e.Message );
			}
		}
	}

	void Answered( SuperuserMenuData menu, string json )
	{
		try
		{
			var answer = SuperuserJson.Parse( json );
			var index = _commandIds.IndexOf( SuperuserMenuHostRows.Text( answer, "id" ) );
			if ( index < 0 ) return;
			var result = menu.Result( _commandRequests[index] );
			if ( result is not null )
			{
				result.Undo = SuperuserMenuHostRows.Text( answer, "undo" );
				result.Listing = answer["listing"] as JsonObject;
			}
			menu.Answer( _commandRequests[index], SuperuserMenuHostRows.Text( answer, "outcome" ) == "success", SuperuserMenuHostRows.Text( answer, "text" ) );
			_commandIds.RemoveAt( index );
			_commandRequests.RemoveAt( index );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: an answer to the menu couldn't be read: " + e.Message );
		}
	}

	void Paged( SuperuserMenuData menu, JsonObject answer )
	{
		var index = _askedIds.IndexOf( SuperuserMenuHostRows.Int( answer, "id" ) );
		if ( index < 0 ) return;
		var page = _askedPages[index];
		Unask( index );
		if ( menu.Pages().IndexOf( page ) < 0 ) return;
		SuperuserMenuHostPages.Fill( page, answer );
		menu.Answered( page );
		Prefetch( menu, page );
	}

	void LogPaged( SuperuserMenuData menu, JsonObject answer )
	{
		var index = _logIds.IndexOf( SuperuserMenuHostRows.Int( answer, "id" ) );
		if ( index < 0 ) return;
		var page = _logPages[index];
		_logIds.RemoveAt( index );
		_logPages.RemoveAt( index );
		if ( menu.LogPages().IndexOf( page ) < 0 ) return;
		SuperuserMenuHostRows.LogPage( page, answer );
		menu.LogAnswered( page );
	}

	// The next page of what a screen shows comes ahead of time, once (a prefetched page doesn't fetch another)
	void Prefetch( SuperuserMenuData menu, SuperuserMenuPage page )
	{
		var query = page.Query;
		var key = query.List + "|" + query.Key + "|" + query.Search + "|" + query.Page;
		if ( page.State != "ok" || query.Page + 1 >= page.Pages || _prefetched.Contains( key ) ) return;
		var next = new SuperuserMenuQuery();
		next.CopyFrom( query );
		next.Page = query.Page + 1;
		if ( _prefetched.Count > MostAsked ) _prefetched.Clear();
		_prefetched.Add( query.List + "|" + query.Key + "|" + query.Search + "|" + next.Page );
		menu.Page( next );
	}
}

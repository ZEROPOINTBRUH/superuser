/// <summary>
/// What the admin menu shows and asks on this machine: the client side of the host's data, one instance per menu
/// (<see cref="SuperuserMenu.Data"/>). Screens read it; a feed (<see cref="SuperuserMenuFeed"/>: the fake one while
/// the host side is being built, the host-backed one later) fills it, changing the lists in place and calling
/// <see cref="Changed"/>. Reads are cheap and allocate nothing; <see cref="Version"/> goes up on every change, so
/// screens rebuild only then. Lists are shared: screens read them, only feeds change them. A request
/// (<see cref="Run"/>) is queued at once; the feed sends it and answers it later (<see cref="Answer"/>).
/// Sealed on purpose: a script class derived from a script base whose members name script types fails to load.
/// </summary>
public sealed class SuperuserMenuData
{
	const int MostResults = 64;
	const int MostLine = 512;

	List<SuperuserMenuPlayer> _players = new List<SuperuserMenuPlayer>();
	List<SuperuserMenuProblem> _problems = new List<SuperuserMenuProblem>();
	List<SuperuserMenuActivity> _activity = new List<SuperuserMenuActivity>();
	List<SuperuserCommandDescriptor> _commands = new List<SuperuserCommandDescriptor>();
	List<SuperuserMenuSetting> _settings = new List<SuperuserMenuSetting>();
	List<SuperuserMenuModule> _modules = new List<SuperuserMenuModule>();
	List<SuperuserMenuResult> _results = new List<SuperuserMenuResult>();
	HashSet<string> _permissions = new HashSet<string>();
	SuperuserMenuServer _server = new SuperuserMenuServer();
	bool _admin;
	bool _allPermissions;
	int _version = 1;
	int _nextRequest = 1;

	/// <summary>Goes up whenever anything a screen shows changed.</summary>
	public int Version() => _version;

	/// <summary>Feeds: something changed (screens rebuild what they show).</summary>
	public void Changed() => _version++;

	/// <summary>Whether this player holds any admin permission: only then is the menu built at all.</summary>
	public bool IsAdmin() => _admin;

	/// <summary>Whether this player holds the exact permission key (<c>admin.bans.edit</c>).</summary>
	public bool Has( string permission ) => _admin && (_allPermissions || _permissions.Contains( permission ?? "" ));

	/// <summary>Feeds: what this player may do (<paramref name="all"/>: every permission, as an owner).</summary>
	public void SetAccess( bool admin, bool all, List<string> permissions )
	{
		if ( !admin ) Forget();
		// Narrower (or other) access: kept pages may hold rows this admin can't see any more; they are asked for again
		if ( admin && !SameAccess( all, permissions ) ) _pages.Clear();
		_admin = admin;
		_allPermissions = all;
		_permissions.Clear();
		if ( permissions is not null )
			for ( int i = 0; i < permissions.Count && i < MostPermissions; i++ ) _permissions.Add( permissions[i] );
		_version++;
	}

	const int MostPermissions = 1024;

	bool SameAccess( bool all, List<string> permissions )
	{
		if ( all != _allPermissions ) return false;
		var count = permissions is null ? 0 : Math.Min( permissions.Count, MostPermissions );
		if ( count != _permissions.Count ) return false;
		for ( int i = 0; i < count; i++ )
			if ( !_permissions.Contains( permissions[i] ) ) return false;
		return true;
	}

	/// <summary>Drops everything the host sent and every request (access lost, or a feed starting over): nothing of it stays in memory.</summary>
	public void Forget()
	{
		_players.Clear();
		_problems.Clear();
		_activity.Clear();
		_commands.Clear();
		ClearSettings();
		_modules.Clear();
		_results.Clear();
		_pages.Clear();
		_commandInfo.Clear();
		_permissions.Clear();
		_admin = false;
		_allPermissions = false;
		_server = new SuperuserMenuServer();
		_logKinds.Clear();
		_logPages.Clear();
		_auditStore = new SuperuserMenuAuditStore();
		_owner = false;
		_immunity = 0;
		_steamId = "";
		_version++;
	}

	/// <summary>The server as a whole: name, map, players, uptime.</summary>
	public SuperuserMenuServer Server() => _server;

	/// <summary>The players online, in join order.</summary>
	public List<SuperuserMenuPlayer> Players() => _players;

	/// <summary>What needs an admin now (Home shows these first), worst first.</summary>
	public List<SuperuserMenuProblem> Problems() => _problems;

	/// <summary>The latest staff actions and server events, newest first (at most 50).</summary>
	public List<SuperuserMenuActivity> Activity() => _activity;

	/// <summary>The commands this player may run (the host sends each player only theirs).</summary>
	public List<SuperuserCommandDescriptor> Commands() => _commands;

	/// <summary>The settings this player may see, for the palette and the Settings section.</summary>
	public List<SuperuserMenuSetting> Settings() => _settings;

	/// <summary>The settings snapshot changes much less often than the player and activity feeds.</summary>
	public int SettingsVersion { get; private set; }

	public void ClearSettings()
	{
		_settings.Clear();
		SettingsVersion++;
	}

	/// <summary>The modules installed on the server (a running module's section is in the rail).</summary>
	public List<SuperuserMenuModule> Modules() => _modules;

	/// <summary>Asks the host to run <paramref name="commandLine"/> ("kick Ralph afk"); returns the request's id (0: refused here, nothing queued).</summary>
	public int Run( string commandLine )
	{
		var line = (commandLine ?? "").Trim();
		if ( line.StartsWith( "/" ) ) line = line.Substring( 1 ).Trim();
		if ( line == "" || line.Length > MostLine ) return 0;
		var result = new SuperuserMenuResult();
		result.Request = _nextRequest++;
		result.Command = line;
		result.AskedAt = RealTime.Now;
		_results.Add( result );
		if ( _results.Count > MostResults ) _results.RemoveAt( 0 );
		_version++;
		return result.Request;
	}

	/// <summary>Where request <paramref name="request"/> stands; null for an unknown id.</summary>
	public SuperuserMenuResult Result( int request )
	{
		for ( int i = 0; i < _results.Count; i++ )
			if ( _results[i].Request == request ) return _results[i];
		return null;
	}

	/// <summary>Feeds: the requests asked for, oldest first (send those not yet <see cref="SuperuserMenuResult.Sent"/>).</summary>
	public List<SuperuserMenuResult> Requests() => _results;

	/// <summary>Feeds: the host answered request <paramref name="request"/>.</summary>
	public void Answer( int request, bool ok, string text )
	{
		var result = Result( request );
		if ( result is null || result.State != "pending" ) return;
		result.State = ok ? "ok" : "failed";
		result.Text = text ?? "";
		_version++;
	}

	Dictionary<string, SuperuserMenuCommandInfo> _commandInfo = new Dictionary<string, SuperuserMenuCommandInfo>();
	SuperuserMenuCommandInfo _noCommandInfo = new SuperuserMenuCommandInfo();

	/// <summary>Command <paramref name="name"/>'s module and when to ask first; an empty one (Superuser's own, never asks) when the feed said nothing. Never null; read it, never change it.</summary>
	public SuperuserMenuCommandInfo CommandInfo( string name )
	{
		if ( name is not null && _commandInfo.ContainsKey( name ) ) return _commandInfo[name];
		return _noCommandInfo;
	}

	/// <summary>Feeds: what the menu knows about a command (kept by its name; at most 1024).</summary>
	public void SetCommandInfo( SuperuserMenuCommandInfo info )
	{
		if ( info is null || (info.Name ?? "") == "" ) return;
		if ( !_commandInfo.ContainsKey( info.Name ) && _commandInfo.Count >= 1024 ) return;
		_commandInfo[info.Name] = info;
		_version++;
	}

	// Paged lists: every list that can grow comes from the host a page at a time (SuperuserMenuQuery / SuperuserMenuPage)
	const int MostPages = 32;
	List<SuperuserMenuPage> _pages = new List<SuperuserMenuPage>();
	int _pageStamp;

	/// <summary>
	/// The page <paramref name="query"/> asks for: the one already kept for the same query (asked again: kept longer,
	/// and fetched again when its list changed on the host since), else a new pending one the feed answers. At most 32
	/// pages are kept; the one asked for longest ago goes first. Ask on a change of query or <see cref="Version"/>, not
	/// per frame: only pages screens still ask for are fetched again. Null for a query without a list.
	/// </summary>
	public SuperuserMenuPage Page( SuperuserMenuQuery query )
	{
		if ( query is null || (query.List ?? "").Trim() == "" ) return null;
		// Kept pages hold the cleaned query (trimmed, cut): compare the same form
		var wanted = new SuperuserMenuQuery();
		wanted.CopyFrom( query );
		for ( int i = 0; i < _pages.Count; i++ )
		{
			if ( !_pages[i].Query.Same( wanted ) ) continue;
			_pages[i].AskedAt = RealTime.Now;
			if ( _pages[i].Stale || Retry( _pages[i] ) )
			{
				_pages[i].Stale = false;
				_pages[i].Sent = false;
			}

			return _pages[i];
		}

		var page = new SuperuserMenuPage();
		page.Query = wanted;
		page.AskedAt = RealTime.Now;
		if ( _pages.Count >= MostPages ) _pages.RemoveAt( Oldest() );
		_pages.Add( page );
		return page;
	}

	const float RetrySeconds = 5f;
	const int MostRetries = 3;

	// A failed answer is asked for again once it is a few seconds old (a rate limit or a busy host passes), at most
	// three times in a row; its problem shows until the new answer lands
	static bool Retry( SuperuserMenuPage page )
	{
		if ( page.State != "failed" || !page.Sent || page.Retries >= MostRetries ) return false;
		if ( RealTime.Now - page.AnsweredAt < RetrySeconds ) return false;
		page.Retries++;
		return true;
	}

	int Oldest()
	{
		int oldest = 0;
		for ( int i = 1; i < _pages.Count; i++ )
			if ( _pages[i].AskedAt < _pages[oldest].AskedAt ) oldest = i;
		return oldest;
	}

	/// <summary>Feeds: the pages kept (send those not <see cref="SuperuserMenuPage.Sent"/>, answer with <see cref="Answered"/>).</summary>
	public List<SuperuserMenuPage> Pages() => _pages;

	/// <summary>Feeds: an answer was written into <paramref name="page"/> (Items, Count, Pages, State, Problem): it gets a new <see cref="SuperuserMenuPage.Stamp"/>.</summary>
	/// <remarks>Holds the page's promises whatever the feed wrote: at most <see cref="SuperuserMenuPage.PageSize"/> items, Count at least the items, Pages at least 1.</remarks>
	public void Answered( SuperuserMenuPage page )
	{
		if ( page is null ) return;
		var size = SuperuserMenuPage.PageSize;
		if ( page.Items.Count > size ) page.Items.RemoveRange( size, page.Items.Count - size );
		page.Count = Math.Max( page.Count, page.Items.Count );
		page.Pages = Math.Max( 1, page.Pages );
		page.AnsweredAt = RealTime.Now;
		if ( page.State != "failed" ) page.Retries = 0;
		page.Stamp = ++_pageStamp;
		_version++;
	}

	/// <summary>Feeds: <paramref name="list"/> changed on the host: its kept pages are fetched again when screens next ask for them (the old items show until then).</summary>
	public void ListChanged( string list )
	{
		for ( int i = 0; i < _pages.Count; i++ )
			if ( _pages[i].Query.List == list ) _pages[i].Stale = true;
		_version++;
	}

	/// <summary>Drops the kept pages of <paramref name="list"/> ("" every list): screens asking again get new pending pages.</summary>
	public void ForgetPages( string list )
	{
		var name = list ?? "";
		for ( int i = _pages.Count - 1; i >= 0; i-- )
			if ( name == "" || _pages[i].Query.List == name ) _pages.RemoveAt( i );
		_version++;
	}

	/// <summary>The menu closed: every kept page is dropped (nothing stays cached while it is shut).</summary>
	public void Closed()
	{
		ForgetPages( "" );
	}

	// Bans and Logs: the logs the host offers, their pages asked for, and the audit store (owners). Restrictions come
	// through Page( List "restrictions" ).
	const int MostLogPages = 16;
	List<string> _logKinds = new List<string>();
	List<SuperuserMenuLogPage> _logPages = new List<SuperuserMenuLogPage>();
	int _logStamp;
	SuperuserMenuAuditStore _auditStore = new SuperuserMenuAuditStore();
	bool _owner;

	/// <summary>Whether this player is an owner (retention and export of the audit log, rank definitions).</summary>
	public bool IsOwner() => _admin && _owner;

	/// <summary>Feeds: whether this player is an owner.</summary>
	public void SetOwner( bool owner )
	{
		_owner = owner;
		_version++;
	}

	/// <summary>The logs the host offers this admin, in tab order: "audit", then any of "connections", "kills", "spawns", "tools".</summary>
	public List<string> LogKinds() => _logKinds;

	/// <summary>The audit log's storage, for owners.</summary>
	public SuperuserMenuAuditStore AuditStore() => _auditStore;

	/// <summary>Seconds a log page may wait for its answer, and a failed one stays, before asking for it again.</summary>
	public const float LogPageSeconds = 5f;

	/// <summary>
	/// The page <paramref name="query"/> asks for: the one already asked for with the same query, else a new pending
	/// one the feed answers (<see cref="LogPages"/>). A kept page that failed, or got no answer, more than
	/// <see cref="LogPageSeconds"/> after it was asked for is asked for again (a new page). Ask on a change of query or
	/// <see cref="Version"/>, not per frame.
	/// </summary>
	public SuperuserMenuLogPage Log( SuperuserMenuLogQuery query )
	{
		if ( query is null ) return null;
		for ( int i = 0; i < _logPages.Count; i++ )
		{
			var kept = _logPages[i];
			if ( !kept.Query.Same( query ) ) continue;
			if ( kept.State == "ok" || RealTime.Now - kept.AskedAt < LogPageSeconds ) return kept;
			_logPages.RemoveAt( i );
			break;
		}
		var page = new SuperuserMenuLogPage();
		page.Query.Kind = query.Kind ?? "";
		page.Query.Command = query.Command ?? "";
		page.Query.Actor = query.Actor ?? "";
		page.Query.Target = query.Target ?? "";
		page.Query.Outcome = query.Outcome ?? "";
		page.Query.Page = Math.Max( 0, query.Page );
		page.AskedAt = RealTime.Now;
		_logPages.Add( page );
		if ( _logPages.Count > MostLogPages ) _logPages.RemoveAt( 0 );
		return page;
	}

	/// <summary>Asks for <paramref name="query"/>'s page again now (Retry): the kept one, whatever it holds, goes.</summary>
	public SuperuserMenuLogPage LogAgain( SuperuserMenuLogQuery query )
	{
		for ( int i = _logPages.Count - 1; i >= 0; i-- )
			if ( _logPages[i].Query.Same( query ) ) _logPages.RemoveAt( i );
		_version++;
		return Log( query );
	}

	/// <summary>Feeds: the pages asked for, oldest first (answer those still pending with <see cref="LogAnswered"/>).</summary>
	public List<SuperuserMenuLogPage> LogPages() => _logPages;

	/// <summary>Feeds: an answer was written into <paramref name="page"/> (Entries, Pages, State, Problem): it gets a new <see cref="SuperuserMenuLogPage.Stamp"/>.</summary>
	public void LogAnswered( SuperuserMenuLogPage page )
	{
		if ( page is null ) return;
		page.Stamp = ++_logStamp;
		_version++;
	}

	/// <summary>Feeds: a log changed on the host; every page is asked for again.</summary>
	public void ForgetLogs()
	{
		_logPages.Clear();
		_version++;
	}

	int _immunity;

	/// <summary>This player's immunity (owners 100): they give and take only ranks below it.</summary>
	public int Immunity() => _immunity;

	/// <summary>Feeds: this player's immunity.</summary>
	public void SetImmunity( int immunity )
	{
		_immunity = immunity;
		_version++;
	}

	string _steamId = "";

	/// <summary>This player's Steam ID on the host ("" before access arrives).</summary>
	public string SteamId() => _steamId;

	/// <summary>Feeds: this player's Steam ID.</summary>
	public void SetSteamId( string steamId )
	{
		_steamId = steamId ?? "";
		_version++;
	}
}

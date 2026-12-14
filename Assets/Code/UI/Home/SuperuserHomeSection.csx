/// <summary>
/// Home: what needs an admin first (problems, worst first, each with a way to deal with it), then the latest staff
/// actions with their commands; beside them the server at a glance (players, uptime, map). With nothing to deal with,
/// the mark sits large and quiet over "Nothing needs you". Rebuilt only when the data changes; the times tick once a
/// second.
/// </summary>
public sealed class SuperuserHomeSection : SuperuserMenuSection
{
	const int MostProblems = 6;
	const int MostActivity = 6;
	const float TickSeconds = 1f;

	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _problems;
	SuperuserHomeReports _reports;
	Sandbox.UI.Panel _activity;
	Sandbox.UI.Label _players;
	Sandbox.UI.Label _staff;
	Sandbox.UI.Label _uptime;
	Sandbox.UI.Label _map;
	Sandbox.UI.Label _server;
	Sandbox.UI.Label _version;
	List<Sandbox.UI.Label> _ago = new List<Sandbox.UI.Label>();
	List<long> _agoTicks = new List<long>();
	int _shownVersion = -1;
	float _tickedAt = -100f;

	public override string Id() => "home";
	public override string Title() => SuperuserLocale.Text( "Home" );
	public override string Icon() => "home";
	public override int Order() => 0;
	public override float PopWidth() => 760f;
	public override float PopHeight() => 520f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "home" );
		var columns = body.AddChild<Sandbox.UI.Panel>( "home-columns" );
		var main = columns.AddChild<Sandbox.UI.Panel>( "home-main" );
		Heading( main, SuperuserLocale.Text( "Needs attention" ) );
		_problems = main.AddChild<Sandbox.UI.Panel>( "home-problems" );
		_reports = main.AddChild( new SuperuserHomeReports() );
		var recent = Heading( main, SuperuserLocale.Text( "Recent activity" ) );
		System.Action logs = () => { SuperuserMenuSections.Go( _body, "logs", "" ); };
		recent.AddChild( new SuperuserButton( SuperuserLocale.Text( "All activity" ), "ghost", logs ) ).AddClass( "home-more" );
		_activity = main.AddChild<Sandbox.UI.Panel>( "home-activity" );
		var side = columns.AddChild<Sandbox.UI.Panel>( "home-side" );
		Heading( side, SuperuserLocale.Text( "Server" ) );
		_server = Fact( side, SuperuserLocale.Text( "Name" ) );
		_map = Fact( side, SuperuserLocale.Text( "Map" ) );
		_players = Fact( side, SuperuserLocale.Text( "Players" ) );
		_staff = Fact( side, SuperuserLocale.Text( "Staff online" ) );
		_uptime = Fact( side, SuperuserLocale.Text( "Uptime" ) );
		_version = Fact( side, "Superuser" );
	}

	static Sandbox.UI.Panel Heading( Sandbox.UI.Panel parent, string text )
	{
		var row = parent.AddChild<Sandbox.UI.Panel>( "home-heading" );
		row.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "home-heading-text" );
		return row;
	}

	static Sandbox.UI.Label Fact( Sandbox.UI.Panel parent, string name )
	{
		var row = parent.AddChild<Sandbox.UI.Panel>( "home-fact" );
		row.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "home-fact-name" );
		// Values wrap: a long server name or several staff names are read whole, never cut
		var value = row.AddChild( new Sandbox.UI.Label( "" ) );
		value.AddClass( "home-fact-value" );
		return value;
	}

	public override void Shown()
	{
		_shownVersion = -1;
		_tickedAt = -100f;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		var version = data.Version();
		if ( version != _shownVersion )
		{
			_shownVersion = version;
			ShowProblems( data );
			_reports.Refresh( data );
			ShowActivity( data );
			ShowServer( data );
			_tickedAt = RealTime.Now;
		}
		if ( RealTime.Now - _tickedAt < TickSeconds ) return;
		_tickedAt = RealTime.Now;
		Tick( data );
	}

	// Once a second: the times move on
	void Tick( SuperuserMenuData data )
	{
		_uptime.Text = SuperuserMenuTime.Since( data.Server().StartedTicks );
		for ( int i = 0; i < _ago.Count; i++ ) _ago[i].Text = SuperuserMenuTime.Ago( _agoTicks[i] );
		_reports.TickTimes();
	}

	void ShowProblems( SuperuserMenuData data )
	{
		_problems.DeleteChildren( true );
		var problems = data.Problems();
		if ( problems.Count == 0 )
		{
			var calm = _problems.AddChild<Sandbox.UI.Panel>( "home-calm" );
			SuperuserIcons.Add( calm, "superuser-mark" ).AddClass( "home-calm-mark" );
			calm.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "No active issues" ) ) ).AddClass( "home-calm-text" );
			return;
		}
		for ( int i = 0; i < problems.Count && i < MostProblems; i++ ) AddProblem( problems[i] );
		if ( problems.Count > MostProblems )
			_problems.AddChild( new Sandbox.UI.Label( SuperuserLocale.Format( "and {0} more", (problems.Count - MostProblems).ToString(), null, null ) ) ).AddClass( "home-more-text" );
	}

	void AddProblem( SuperuserMenuProblem problem )
	{
		var row = _problems.AddChild<Sandbox.UI.Panel>( "home-problem" );
		var words = row.AddChild<Sandbox.UI.Panel>( "home-problem-words" );
		// The state is the title's colour (red broken or lost, amber waiting), never a dot beside it
		var title = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( problem.Title ) ) ) );
		title.AddClass( "home-problem-title" );
		title.AddClass( problem.Severity == "red" ? "red" : "amber" );
		if ( (problem.Detail ?? "") != "" )
			words.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( problem.Detail ) ) ).AddClass( "home-problem-detail" );
		if ( (problem.Section ?? "") == "" ) return;
		var section = problem.Section;
		var key = problem.Key ?? "";
		System.Action open = () => { SuperuserMenuSections.Go( _body, section, key ); };
		row.AddChild( new SuperuserButton( SuperuserLocale.Text( "Open" ), "secondary", open ) ).AddClass( "home-problem-open" );
	}

	void ShowActivity( SuperuserMenuData data )
	{
		_activity.DeleteChildren( true );
		_ago.Clear();
		_agoTicks.Clear();
		var activity = data.Activity();
		if ( activity.Count == 0 )
		{
			_activity.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "No staff actions yet" ) ) ).AddClass( "home-quiet" );
			return;
		}
		for ( int i = 0; i < activity.Count && i < MostActivity; i++ ) AddActivity( activity[i] );
	}

	void AddActivity( SuperuserMenuActivity entry )
	{
		var row = _activity.AddChild<Sandbox.UI.Panel>( "home-entry" );
		var ago = row.AddChild( new Sandbox.UI.Label( SuperuserMenuTime.Ago( entry.AtTicks ) ) );
		ago.AddClass( "home-entry-ago" );
		_ago.Add( ago );
		_agoTicks.Add( entry.AtTicks );
		var avatar = row.AddChild( new SuperuserAvatar() );
		avatar.AddClass( "home-entry-avatar" );
		if ( (entry.ActorSteamId ?? "") != "" ) avatar.Show( entry.ActorSteamId );
		var words = row.AddChild<Sandbox.UI.Panel>( "home-entry-words" );
		var line = words.AddChild<Sandbox.UI.Panel>( "home-entry-line superuser-clip-joined" );
		line.AddChild( new Sandbox.UI.Label( entry.Actor ) ).AddClass( "home-entry-actor" );
		line.AddChild( new Sandbox.UI.Label( entry.Text ) ).AddClass( "home-entry-text" );
		// The command it ran shows on hover only
		row.TooltipClass = "superuser-tooltip";
		row.Tooltip = entry.Command ?? "";
		if ( entry.Outcome == "failed" ) row.AddChild( new SuperuserChip( SuperuserLocale.Text( "Failed" ), "error" ) ).AddClass( "home-entry-chip" );
	}

	void ShowServer( SuperuserMenuData data )
	{
		var server = data.Server();
		_server.Text = server.Name != "" ? server.Name : SuperuserLocale.Text( "Unnamed server" );
		_map.Text = MapName( server.Map );
		_players.Text = server.MaxPlayers > 0 ? server.Players + " / " + server.MaxPlayers : server.Players.ToString();
		_staff.Text = StaffOnline( data );
		_uptime.Text = SuperuserMenuTime.Since( server.StartedTicks );
		_version.Text = server.Version != "" ? server.Version : SuperuserLocale.Text( "Unknown" );
	}

	// A map loaded by its Workshop number reads as one ("Workshop map 3819030036"), as the Maps page names it
	static string MapName( string map )
	{
		if ( string.IsNullOrEmpty( map ) ) return SuperuserLocale.Text( "Unknown" );
		if ( map.Length > 20 ) return map;
		for ( int i = 0; i < map.Length; i++ ) if ( map[i] < '0' || map[i] > '9' ) return map;
		return SuperuserLocale.Format( "Workshop map {0}", map, null, null );
	}

	static string StaffOnline( SuperuserMenuData data )
	{
		var players = data.Players();
		var names = "";
		var count = 0;
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
		{
			if ( !players[i].IsStaff ) continue;
			count++;
			if ( count <= 3 ) names += (names == "" ? "" : ", ") + players[i].Name;
		}
		if ( count == 0 ) return SuperuserLocale.Text( "None" );
		return count > 3 ? SuperuserLocale.Format( "{0} and {1} more", names, (count - 3).ToString(), null ) : names;
	}

	public override void Open( string key )
	{
		if ( key == "reports" && _reports is not null ) _reports.FocusQueue();
		_shownVersion = -1;
	}
}

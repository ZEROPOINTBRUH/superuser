/// <summary>
/// sTime's block on its Modules page: the players with the most playtime, 20 a page (place, player, total time,
/// sessions, last seen), from the host's stime.top list. Asked again only when the menu's data moves; a double-click
/// opens the player's profile.
/// </summary>
public sealed class SuperuserSTimePanel : SuperuserModulePanel
{
	const long UnixEpochTicks = 621355968000000000L;
	const long TicksPerSecond = 10000000L;
	const int Columns = 5;

	Sandbox.UI.Panel _body;
	SuperuserTable _table;
	SuperuserPager _pager;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	int _version = -1;
	int _stamp = -1;

	public override string Module() => "stime";

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		_query.List = SuperuserSTimeModule.TopList;
		var section = body.AddChild( new SuperuserPropertySection( "Top players", false ) );
		section.SetTip( "Everyone who has played here, most playtime first. The time of a player online includes their session." );
		_table = section.Content.AddChild( new SuperuserTable() );
		_table.AddColumn( "#", 44f, false, true );
		_table.AddPlayerColumn( "Player", 0f, false );
		_table.AddColumn( "Total", 96f, false, true );
		_table.AddColumn( "Sessions", 80f, false, true );
		_table.AddColumn( "Last seen", 110f, false, true );
		_table.Empty = "Nobody has played here yet";
		System.Action<string> open = steamId => { SuperuserMenuSections.Go( _body, "players", steamId ); };
		_table.RowActivated = open;
		_pager = section.Content.AddChild( new SuperuserPager() );
		System.Action<int> turned = page => { Turn( page ); };
		_pager.Changed = turned;
	}

	void Turn( int page )
	{
		_query.Page = page;
		_version = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		if ( data is null || data.Version() == _version ) return;
		_version = data.Version();
		var page = data.Page( _query );
		if ( page is null || page.Stamp == _stamp ) return;
		_stamp = page.Stamp;
		if ( page.State == "failed" ) _table.Empty = page.Problem;
		if ( page.State != "ok" && page.State != "failed" ) return;
		Fill( page );
		_pager.Set( page.Query.Page, Math.Max( 1, page.Pages ) );
	}

	void Fill( SuperuserMenuPage page )
	{
		var count = 0;
		for ( var i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var item = page.Items[i] as JsonObject;
			if ( item is null ) continue;
			if ( count >= _rows.Count ) _rows.Add( NewRow() );
			Row( _rows[count], item );
			count++;
		}

		while ( _rows.Count > count ) _rows.RemoveAt( _rows.Count - 1 );
		_table.SetRows( _rows );
	}

	static SuperuserTableRow NewRow()
	{
		var row = new SuperuserTableRow();
		for ( var c = 0; c < Columns; c++ )
		{
			row.Cells.Add( "" );
			row.SortKeys.Add( null );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}

		return row;
	}

	static void Row( SuperuserTableRow row, JsonObject item )
	{
		var id = Text( item, "steamId" );
		var online = item["online"] is not null && item["online"].GetValue<bool>();
		var last = Long( item, "last" );
		var sessions = Long( item, "sessions" );
		row.Key = id;
		row.Cells[0] = Long( item, "place" ).ToString();
		row.Cells[1] = Text( item, "name" );
		row.SteamIds[1] = id;
		row.Cells[2] = SuperuserSTimeText.Long( Long( item, "seconds" ) );
		row.Cells[3] = sessions.ToString();
		row.Cells[4] = online ? "Online now" : last > 0L ? SuperuserMenuTime.Ago( UnixEpochTicks + last * TicksPerSecond ) : "";
		row.Tones[4] = online ? "ok" : "";
	}

	static string Text( JsonObject item, string name ) => item[name] is null ? "" : item[name].ToString();

	static long Long( JsonObject item, string name )
	{
		if ( item[name] is null ) return 0L;
		try { return item[name].GetValue<long>(); }
		catch ( Exception ) { return 0L; }
	}
}

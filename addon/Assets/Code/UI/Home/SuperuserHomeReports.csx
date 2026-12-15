/// <summary>
/// Open player reports queue on Home, shown only to staff with <see cref="SuperuserPermissions.ReportsRead"/> while at
/// least one report is open. Shows avatar, target and reporter profile links, age, reason, pager and Handle/Dismiss
/// actions gated on <see cref="SuperuserPermissions.ReportsHandle"/>. Rebuilt only when the page changes.
/// </summary>
public sealed class SuperuserHomeReports : Sandbox.UI.Panel
{
	const int MaximumPending = 32;
	const int MaximumViewers = 32;

	Sandbox.UI.Label _heading;
	Sandbox.UI.Panel _rows;
	SuperuserPager _pager;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	List<Sandbox.UI.Label> _ago = new List<Sandbox.UI.Label>();
	List<long> _agoTicks = new List<long>();
	List<string> _pendingIds = new List<string>();
	List<int> _pendingRequests = new List<int>();
	int _page;
	int _shownStamp = -1;
	int _shownPending = -1;
	bool _shownCanHandle;

	public SuperuserHomeReports()
	{
		AddClass( "home-reports" );
		AddClass( "hidden" );
		_query.List = "reports";
		var header = AddChild<Sandbox.UI.Panel>( "home-heading" );
		_heading = header.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Open reports" ) ) );
		_heading.AddClass( "home-heading-text" );
		_rows = AddChild<Sandbox.UI.Panel>( "home-reports-list" );
		_pager = AddChild( new SuperuserPager() );
		System.Action<int> turned = Turn;
		_pager.Changed = turned;
	}

	/// <summary>Brings the queue back to page 1 and forces a redraw on the next refresh.</summary>
	public void FocusQueue()
	{
		_page = 0;
		_shownStamp = -1;
		_shownPending = -1;
	}

	/// <summary>Called when the menu's data version moved; asks for the current page and rebuilds only on change.</summary>
	public void Refresh( SuperuserMenuData data )
	{
		if ( !data.Has( SuperuserPermissions.ReportsRead ) )
		{
			Hide();
			return;
		}

		PrunePending( data );
		_query.Page = _page;
		var page = data.Page( _query );
		if ( page.State != "ok" ) return;
		if ( page.Count == 0 )
		{
			Hide();
			return;
		}

		if ( _page >= page.Pages )
		{
			_page = Math.Max( 0, page.Pages - 1 );
			_query.Page = _page;
			page = data.Page( _query );
			if ( page.State != "ok" ) return;
		}

		var canHandle = data.Has( SuperuserPermissions.ReportsHandle );
		if ( page.Stamp == _shownStamp && _pendingIds.Count == _shownPending && canHandle == _shownCanHandle ) return;
		_shownStamp = page.Stamp;
		_shownPending = _pendingIds.Count;
		_shownCanHandle = canHandle;
		Rebuild( data, page, canHandle );
	}

	/// <summary>Once a second: moves relative timestamps forward without allocating panels.</summary>
	public void TickTimes()
	{
		for ( int i = 0; i < _ago.Count && i < SuperuserMenuPage.PageSize; i++ )
			_ago[i].Text = SuperuserMenuTime.Ago( _agoTicks[i] );
	}

	void Turn( int page )
	{
		_page = Math.Max( 0, page );
		_shownStamp = -1;
		var data = SuperuserMenuSections.Data( this );
		Refresh( data );
	}

	void Hide()
	{
		AddClass( "hidden" );
		if ( _shownStamp == 0 ) return;
		_shownStamp = 0;
		_shownPending = 0;
		_rows.DeleteChildren( true );
		_ago.Clear();
		_agoTicks.Clear();
		_pager.Set( 0, 1 );
	}

	void Rebuild( SuperuserMenuData data, SuperuserMenuPage page, bool canHandle )
	{
		RemoveClass( "hidden" );
		_heading.Text = SuperuserLocale.Format( "Open reports ({0})", page.Count.ToString(), null, null );
		_rows.DeleteChildren( true );
		_ago.Clear();
		_agoTicks.Clear();
		var canView = CanViewPlayers( data );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var report = page.Items[i] as SuperuserMenuReport;
			if ( report is not null ) AddRow( report, canHandle, canView );
		}

		_pager.Set( _page, page.Pages );
	}

	void AddRow( SuperuserMenuReport report, bool canHandle, bool canView )
	{
		var row = _rows.AddChild<Sandbox.UI.Panel>( "home-report" );
		var avatar = row.AddChild( new SuperuserAvatar() );
		avatar.AddClass( "home-report-avatar" );
		if ( (report.TargetSteamId ?? "") != "" ) avatar.Show( report.TargetSteamId );
		if ( canView && (report.TargetSteamId ?? "") != "" )
		{
			avatar.AddClass( "clickable" );
			LinkClick( avatar, report.TargetSteamId );
		}

		var words = row.AddChild<Sandbox.UI.Panel>( "home-report-words" );
		AddMeta( words, report, canView );
		words.AddChild( new Sandbox.UI.Label( report.Text ) ).AddClass( "home-report-text" );
		if ( canHandle ) AddActions( row, report );
	}

	void AddMeta( Sandbox.UI.Panel words, SuperuserMenuReport report, bool canView )
	{
		var meta = words.AddChild<Sandbox.UI.Panel>( "home-report-meta" );
		var targetName = report.TargetName != "" ? report.TargetName : report.TargetSteamId;
		var target = meta.AddChild( new Sandbox.UI.Label( targetName ) );
		target.AddClass( canView ? "home-report-link" : "home-report-name" );
		if ( canView && (report.TargetSteamId ?? "") != "" ) LinkClick( target, report.TargetSteamId );

		meta.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "reported by" ) ) ).AddClass( "home-report-by" );
		var reporterName = report.ReporterName != "" ? report.ReporterName : report.ReporterSteamId;
		var reporter = meta.AddChild( new Sandbox.UI.Label( reporterName ) );
		reporter.AddClass( canView ? "home-report-link" : "home-report-name" );
		if ( canView && (report.ReporterSteamId ?? "") != "" ) LinkClick( reporter, report.ReporterSteamId );

		meta.AddChild( new Sandbox.UI.Label( report.ShortId ) ).AddClass( "home-report-id" );
		var ago = meta.AddChild( new Sandbox.UI.Label( SuperuserMenuTime.Ago( report.CreatedTicks ) ) );
		ago.AddClass( "home-report-ago" );
		_ago.Add( ago );
		_agoTicks.Add( report.CreatedTicks );
	}

	void AddActions( Sandbox.UI.Panel row, SuperuserMenuReport report )
	{
		var actions = row.AddChild<Sandbox.UI.Panel>( "home-report-actions" );
		var busy = IsPending( report.Id );
		var id = report.Id;
		var shortId = report.ShortId;
		System.Action handle = () => { Resolve( id, shortId, true ); };
		var handleButton = actions.AddChild( new SuperuserButton( SuperuserLocale.Text( busy ? "Working…" : "Handle" ), "secondary", handle ) );
		handleButton.SetEnabled( !busy, SuperuserLocale.Text( "Waiting for the server" ) );
		if ( !busy ) handleButton.Tooltip = "/reports handle " + shortId;

		System.Action dismiss = () => { Resolve( id, shortId, false ); };
		var dismissButton = actions.AddChild( new SuperuserButton( SuperuserLocale.Text( "Dismiss" ), "ghost", dismiss ) );
		dismissButton.SetEnabled( !busy, SuperuserLocale.Text( "Waiting for the server" ) );
		if ( !busy ) dismissButton.Tooltip = "/reports dismiss " + shortId;
	}

	void Resolve( string id, string shortId, bool handle )
	{
		if ( IsPending( id ) ) return;
		var verb = handle ? "handle" : "dismiss";
		var done = SuperuserLocale.Format( handle ? "Handled report #{0}" : "Dismissed report #{0}", shortId, null, null );
		var request = SuperuserMenuSections.Change( this, "reports " + verb + " " + id, done, "" );
		if ( request <= 0 ) return;
		if ( _pendingIds.Count >= MaximumPending )
		{
			_pendingIds.RemoveAt( 0 );
			_pendingRequests.RemoveAt( 0 );
		}

		_pendingIds.Add( id );
		_pendingRequests.Add( request );
		_shownPending = -1;
	}

	void LinkClick( Sandbox.UI.Panel panel, string steamId )
	{
		var target = steamId;
		panel.TooltipClass = "superuser-tooltip";
		panel.Tooltip = SuperuserLocale.Text( "Open player profile" );
		System.Action open = () => { SuperuserMenuSections.Go( this, "players", target ); };
		panel.AddEventListener( "onclick", open );
	}

	bool IsPending( string id )
	{
		for ( int i = 0; i < _pendingIds.Count && i < MaximumPending; i++ )
			if ( _pendingIds[i] == id ) return true;
		return false;
	}

	void PrunePending( SuperuserMenuData data )
	{
		for ( int i = Math.Min( _pendingIds.Count, MaximumPending ) - 1; i >= 0; i-- )
		{
			var result = data.Result( _pendingRequests[i] );
			if ( result is null || result.State != "pending" )
			{
				_pendingIds.RemoveAt( i );
				_pendingRequests.RemoveAt( i );
			}
		}
	}

	static bool CanViewPlayers( SuperuserMenuData data )
	{
		var viewers = SuperuserPermissions.PlayerViewers();
		for ( int i = 0; i < viewers.Count && i < MaximumViewers; i++ )
			if ( data.Has( viewers[i] ) ) return true;
		return false;
	}
}

/// <summary>
/// Bans: every ban and voice gag in force that this admin may see, across all players, newest first, one page of 20
/// from the host at a time (the next page fetched in the background). A table of the player (avatar and name), the
/// kind as a state icon in its colour (its hover says what, how long and by whom), the reason, who issued it and the
/// time left (counting live); search by name, Steam ID, reason or issuer; filter by kind. Selecting a row shows its
/// details with Lift (an optional reason, then Undo in the toast instead of a confirmation); right-click for the same
/// and more, double-click opens the player. Pages are asked for on a change of search, kind, page or data, never per
/// frame, and rebuilt only when an answer or a lift changed it; the visible page's time left is refreshed twice a
/// second, a text only when it would read differently. A page that fails or gets no answer says so with Retry. Its
/// pages are dropped when it leaves the screen or the menu closes. Pinned while playing it shows a compact view: the
/// first five rows, no tools, pager or details.
/// </summary>
public sealed class SuperuserBansSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Bans/SuperuserBans.scss";
	const string KindMemory = "bans/kind";
	const string List = "restrictions";
	const float LiveSeconds = 0.5f;
	const float TypingSeconds = 0.3f;
	const float AnswerSeconds = 5f;
	const int PinnedRows = 5;
	const int MostLifting = 32;
	const int ColumnPlayer = 0;
	const int ColumnKind = 1;
	const int ColumnBy = 3;
	const int ColumnLeft = 4;

	Sandbox.UI.Panel _body;
	SuperuserMenuData _data;
	SuperuserTextField _search;
	SuperuserSegmented _kind;
	Sandbox.UI.Label _count;
	SuperuserTable _table;
	SuperuserPager _pager;
	SuperuserBansDetail _detail;
	SuperuserBansProblem _problem;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	SuperuserMenuQuery _next = new SuperuserMenuQuery();
	SuperuserMenuPage _page;
	// The rows shown and, per row, its restriction and the time-left step its text shows (pooled: reused in order)
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<SuperuserTableRow> _pool = new List<SuperuserTableRow>();
	List<SuperuserMenuRestriction> _shown = new List<SuperuserMenuRestriction>();
	List<long> _steps = new List<long>();
	// Lifts asked for: the restriction's id, the request, and whether the host lifted it (the row then stays "Lifting…"
	// until the next answer for the page leaves it out)
	List<string> _liftIds = new List<string>();
	List<int> _liftRequests = new List<int>();
	List<bool> _liftDone = new List<bool>();
	string _typed = "";
	float _typedAt = -1f;
	float _liveAt = -100f;
	int _shownVersion = -1;
	int _shownStamp = -1;
	bool _liftsChanged;
	float _waitingSince = -1f;
	bool _menuOpen = true;

	public override string Id() => "bans";
	public override string Title() => SuperuserLocale.Text( "Bans" );
	public override string Icon() => "ban";
	public override int Order() => 20;
	public override string Permission() => SuperuserPermissions.Ban + "|" + SuperuserPermissions.Unban + "|" + SuperuserPermissions.UnbanOwn + "|"
		+ SuperuserPermissions.Gag + "|" + SuperuserPermissions.Ungag + "|" + SuperuserPermissions.History;
	public override float PopWidth() => 880f;
	public override float PopHeight() => 560f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "bans" );
		body.StyleSheet.Load( StyleSheetPath );
		BuildTools( body.AddChild<Sandbox.UI.Panel>( "bans-tools" ) );
		_table = body.AddChild( new SuperuserTable() );
		_table.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 200f, false );
		_table.AddIconColumn( SuperuserLocale.Text( "Kind" ), 48f, false );
		_table.AddColumn( SuperuserLocale.Text( "Reason" ), 0f, false, false );
		_table.AddPlayerColumn( SuperuserLocale.Text( "By" ), 140f, false );
		_table.AddColumn( SuperuserLocale.Text( "Time left" ), 116f, false, true );
		_table.SetQuiet( ColumnKind );
		_table.SetQuiet( ColumnLeft );
		System.Action<string> selected = key => { ShowDetail(); };
		_table.SelectionChanged = selected;
		System.Action<string> menu = OpenMenu;
		_table.RowMenu = menu;
		System.Action<string> open = OpenPlayer;
		_table.RowActivated = open;
		// The host pages the list: the table holds one page, this pager turns the host's pages
		_pager = body.AddChild( new SuperuserPager() );
		_pager.AddClass( "bans-pager" );
		System.Action<int> turned = Turn;
		_pager.Changed = turned;
		_problem = body.AddChild( new SuperuserBansProblem() );
		System.Action retry = Retry;
		_problem.Retry = retry;
		_detail = body.AddChild( new SuperuserBansDetail() );
		System.Action<string> lift = reason => { LiftSelected( reason ); };
		_detail.Lift = lift;
		System.Action<string> amend = AmendSelected;
		_detail.Amend = amend;
		System.Action openPlayer = () => { OpenPlayer( _table.Selected ); };
		_detail.Open = openPlayer;
		_query.List = List;
		_query.Key = _kind.Value;
		_next.List = List;
	}

	void BuildTools( Sandbox.UI.Panel tools )
	{
		var field = tools.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		field.AddClass( "bans-search" );
		SuperuserIcons.Add( field, "search" );
		_search = field.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-search" );
		_search.Placeholder = SuperuserLocale.Text( "Search name, Steam ID, ID, reason or issuer" );
		_kind = tools.AddChild( new SuperuserSegmented() );
		_kind.AddClass( "bans-kind" );
		_kind.Add( "", SuperuserLocale.Text( "All" ), "", SuperuserLocale.Text( "Bans and gags" ) );
		_kind.Add( "ban", SuperuserLocale.Text( "Bans" ), "ban", SuperuserLocale.Text( "Can't join the server" ) );
		_kind.Add( "gag", SuperuserLocale.Text( "Gags" ), "mic-off", SuperuserLocale.Text( "Can't use voice or public chat" ) );
		_kind.Set( SuperuserUiMemory.Get( KindMemory, "" ), false );
		System.Action<string> kind = value =>
		{
			SuperuserUiMemory.Set( KindMemory, value );
			_query.Key = value;
			_query.Page = 0;
			Ask();
		};
		_kind.Changed = kind;
		_count = tools.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "bans-count" );
	}

	public override void Shown()
	{
		_data = SuperuserMenuSections.Data( _body );
		Compact( !SuperuserMenuSections.MenuOpen( _body ) );
		_shownVersion = -1;
		_shownStamp = -1;
		_liveAt = -100f;
	}

	/// <summary>Off screen: its pages go (the host is asked again when it comes back).</summary>
	public override void Hidden()
	{
		if ( _data is not null ) _data.ForgetPages( List );
		_page = null;
		_shownStamp = -1;
		_waitingSince = -1f;
	}

	public override void Update()
	{
		if ( _body is null || _data is null ) return;
		Closing();
		Typing();
		Answers();
		Waiting();
		if ( _data.Version() != _shownVersion )
		{
			_shownVersion = _data.Version();
			Ask();
			_liveAt = RealTime.Now;
		}
		else if ( RealTime.Now - _liveAt >= LiveSeconds )
		{
			_liveAt = RealTime.Now;
			Live();
			// A failed page is asked for again by the data once it is a few seconds old
			if ( _page is not null && _page.State == "failed" ) Ask();
		}
	}

	// Pinned on with the menu closed: the compact view (the menu's closing dropped the kept pages; the visible one is
	// asked for again); the full view when it opens
	void Closing()
	{
		var open = SuperuserMenuSections.MenuOpen( _body );
		if ( open == _menuOpen ) return;
		Compact( !open );
		_shownVersion = -1;
		_shownStamp = -1;
	}

	// Pinned while playing: no tools, pager or details, the first rows only (light: CLAUDE.md's pinned budget)
	void Compact( bool compact )
	{
		_menuOpen = !compact;
		_body.SetClass( "pinned", compact );
		if ( compact ) _table.Select( "" );
	}

	// No answer for a while: say so, with Retry (the page stays asked for; a late answer still shows)
	void Waiting()
	{
		if ( _waitingSince < 0f || RealTime.Now - _waitingSince < AnswerSeconds ) return;
		_waitingSince = -1f;
		_problem.Show( "No answer from the server yet." );
	}

	void Retry()
	{
		_problem.Hide();
		_data.ForgetPages( List );
		_shownStamp = -1;
		Ask();
	}

	// The search is sent once typing stops for a moment
	void Typing()
	{
		var text = _search.Text ?? "";
		if ( text != _typed )
		{
			_typed = text;
			_typedAt = RealTime.Now;
		}
		if ( _typedAt < 0f || RealTime.Now - _typedAt < TypingSeconds ) return;
		_typedAt = -1f;
		var search = text.Trim();
		if ( search.Length > SuperuserMenuQuery.MostSearch ) search = search.Substring( 0, SuperuserMenuQuery.MostSearch );
		if ( search == _query.Search ) return;
		_query.Search = search;
		_query.Page = 0;
		Ask();
	}

	// Lifts the host answered: a lifted row waits for the page's next answer to leave; a refused one reads as before
	// (the toast says why)
	void Answers()
	{
		for ( int i = _liftRequests.Count - 1; i >= 0; i-- )
		{
			if ( _liftDone[i] ) continue;
			var result = _data.Result( _liftRequests[i] );
			if ( result is not null && result.State == "pending" ) continue;
			if ( result is not null && result.State == "ok" )
			{
				_liftDone[i] = true;
				continue;
			}
			ForgetLift( i );
			_liftsChanged = true;
			_shownVersion = -1;
		}
	}

	void ForgetLift( int i )
	{
		_liftRequests.RemoveAt( i );
		_liftIds.RemoveAt( i );
		_liftDone.RemoveAt( i );
	}

	void Turn( int page )
	{
		_query.Page = page;
		Ask();
	}

	// The page for the query now: shown once answered (while pending the last page stays, no flicker), rebuilt only
	// when its answer or a lift changed; then the next page is asked for in the background
	void Ask()
	{
		if ( _data is null ) return;
		_page = _data.Page( _query );
		var pending = _page is null || _page.State == "pending";
		_table.SetClass( "loading", pending );
		if ( pending )
		{
			if ( _waitingSince < 0f ) _waitingSince = RealTime.Now;
			if ( _shown.Count == 0 ) _table.Empty = SuperuserLocale.Text( "Loading…" );
			return;
		}
		_waitingSince = -1f;
		if ( _page.State == "failed" ) _problem.Show( _page.Problem != "" ? _page.Problem : "The server couldn't list them." );
		else _problem.Hide();
		if ( _page.Stamp == _shownStamp && !_liftsChanged ) return;
		if ( _page.Stamp != _shownStamp )
			for ( int i = _liftDone.Count - 1; i >= 0; i-- )
				if ( _liftDone[i] ) ForgetLift( i );
		_shownStamp = _page.Stamp;
		_liftsChanged = false;
		Show();
		if ( _page.State != "ok" || !_menuOpen || _query.Page + 1 >= _page.Pages ) return;
		_next.CopyFrom( _query );
		_next.Page = _query.Page + 1;
		_data.Page( _next );
	}

	void Show()
	{
		var now = System.DateTime.UtcNow.Ticks;
		_rows.Clear();
		_shown.Clear();
		_steps.Clear();
		var items = _page.Items;
		var most = _menuOpen ? SuperuserMenuPage.PageSize : PinnedRows;
		for ( int i = 0; _page.State == "ok" && i < items.Count && i < most; i++ )
		{
			var restriction = items[i] as SuperuserMenuRestriction;
			if ( restriction is null ) continue;
			var row = Pooled( _rows.Count );
			Fill( row, restriction, now );
			_rows.Add( row );
			_shown.Add( restriction );
		}
		_count.Text = _page.State == "ok" ? Counted( _page.Count, _query.Key ) : "";
		_table.Empty = _page.State == "failed" ? "" : Empty();
		_table.SetRows( _rows );
		_pager.Set( _query.Page, _page.State == "ok" ? _page.Pages : 1 );
		if ( _table.Selected != "" && Find( _table.Selected ) is null ) _table.Select( "" );
		else ShowDetail();
	}

	static string Counted( int count, string kind )
	{
		if ( kind == "ban" ) return count + (count == 1 ? " ban" : " bans");
		if ( kind == "gag" ) return count + (count == 1 ? " gag" : " gags");
		return count + " in force";
	}

	string Empty()
	{
		if ( !SeesAny() ) return SuperuserLocale.Text( "You can't see bans or gags." );
		if ( _query.Search != "" ) return SuperuserLocale.Text( "No bans or gags match." );
		if ( _query.Key == "ban" ) return SuperuserLocale.Text( "No one is banned." );
		if ( _query.Key == "gag" ) return SuperuserLocale.Text( "No one is gagged." );
		return SuperuserLocale.Text( "No one is banned or gagged." );
	}

	bool SeesAny() => _data.Has( SuperuserPermissions.Ban ) || _data.Has( SuperuserPermissions.Unban ) || _data.Has( SuperuserPermissions.UnbanOwn )
		|| _data.Has( SuperuserPermissions.Gag ) || _data.Has( SuperuserPermissions.Ungag ) || _data.Has( SuperuserPermissions.History );

	SuperuserTableRow Pooled( int index )
	{
		if ( index < _pool.Count ) return _pool[index];
		var row = new SuperuserTableRow();
		for ( int c = 0; c <= ColumnLeft; c++ )
		{
			row.Cells.Add( "" );
			row.SteamIds.Add( "" );
			row.Tones.Add( "" );
			row.Tips.Add( "" );
		}
		_pool.Add( row );
		return row;
	}

	void Fill( SuperuserTableRow row, SuperuserMenuRestriction restriction, long now )
	{
		var ban = restriction.Kind == "ban";
		row.Key = restriction.Id;
		row.Cells[ColumnPlayer] = restriction.Name != "" ? restriction.Name : restriction.SteamId;
		row.SteamIds[ColumnPlayer] = restriction.SteamId;
		row.Tips[ColumnPlayer] = restriction.SteamId;
		row.Cells[ColumnKind] = ban ? "ban" : "mic-off";
		row.Tones[ColumnKind] = ban ? "error" : "warn";
		row.Cells[2] = restriction.Reason;
		row.Cells[ColumnBy] = By( restriction );
		row.SteamIds[ColumnBy] = restriction.ActorSteamId;
		row.Tips[ColumnBy] = "Issued " + SuperuserLogsTime.Exact( restriction.CreatedTicks );
		row.Tips[ColumnLeft] = restriction.ExpiresTicks == 0 ? SuperuserLocale.Text( "Never ends" ) : "Ends " + SuperuserLogsTime.Exact( restriction.ExpiresTicks );
		var step = restriction.ExpiresTicks == 0 ? -1L : SuperuserLogsTime.LeftStep( SuperuserLogsTime.SecondsUntil( restriction.ExpiresTicks, now ) );
		_steps.Add( step );
		Timed( row, restriction, now );
	}

	// The cells that follow the clock: time left, and the kind icon's hover ("Banned: 22 h 54 min left, by Lisa")
	void Timed( SuperuserTableRow row, SuperuserMenuRestriction restriction, long now )
	{
		var lifting = _liftIds.Contains( restriction.Id );
		row.Tones[ColumnLeft] = lifting ? "warn" : "";
		row.Cells[ColumnLeft] = lifting ? SuperuserLocale.Text( "Lifting…" ) : LeftText( restriction, now );
		var what = restriction.Kind == "ban" ? (restriction.Ip ? "IP banned: " : "Banned: ") : "Gagged: ";
		var left = restriction.ExpiresTicks == 0 ? "permanent" : LeftText( restriction, now ) + " left";
		row.Tips[ColumnKind] = what + left + ", by " + By( restriction );
	}

	static string By( SuperuserMenuRestriction restriction ) => restriction.ActorName != "" ? restriction.ActorName : SuperuserLocale.Text( "Server" );

	static string LeftText( SuperuserMenuRestriction restriction, long now )
		=> restriction.ExpiresTicks == 0 ? SuperuserLocale.Text( "Permanent" ) : SuperuserLogsTime.Left( SuperuserLogsTime.SecondsUntil( restriction.ExpiresTicks, now ) );

	// Twice a second: each time left on the visible page that would now read differently gets its new text; one that
	// ran out asks the host for the page again
	void Live()
	{
		var now = System.DateTime.UtcNow.Ticks;
		var changed = false;
		for ( int i = 0; i < _shown.Count; i++ )
		{
			var restriction = _shown[i];
			if ( restriction.ExpiresTicks == 0 || _liftIds.Contains( restriction.Id ) ) continue;
			if ( restriction.ExpiresTicks <= now )
			{
				_data.ListChanged( List );
				_shownVersion = -1;
				return;
			}
			var step = SuperuserLogsTime.LeftStep( SuperuserLogsTime.SecondsUntil( restriction.ExpiresTicks, now ) );
			if ( step == _steps[i] ) continue;
			_steps[i] = step;
			Timed( _rows[i], restriction, now );
			changed = true;
		}
		if ( !changed ) return;
		_table.SetRows( _rows );
		_detail.ShowTime( now );
	}

	SuperuserMenuRestriction Find( string id )
	{
		for ( int i = 0; i < _shown.Count; i++ )
			if ( _shown[i].Id == id ) return _shown[i];
		return null;
	}

	void ShowDetail()
	{
		var restriction = Find( _table.Selected );
		if ( restriction is null )
		{
			_detail.ShowNone();
			return;
		}
		_detail.ShowRestriction( restriction, _liftIds.Contains( restriction.Id ), LiftRefusal( restriction ), AmendRefusal( restriction ) );
	}

	// Why this admin can't lift it ("" when they can)
	string LiftRefusal( SuperuserMenuRestriction restriction )
	{
		var ban = restriction.Kind == "ban";
		return SuperuserModerationMenu.LiftRefusal( ban, _data.Has( ban ? SuperuserPermissions.Unban : SuperuserPermissions.Ungag ),
			ban && _data.Has( SuperuserPermissions.UnbanOwn ), restriction.Policy, restriction.ActorSteamId, _data.SteamId() );
	}

	// Why this admin can't amend it ("" when they can)
	string AmendRefusal( SuperuserMenuRestriction restriction )
	{
		var ban = restriction.Kind == "ban";
		var editCount = restriction.Edits is null ? 0 : restriction.Edits.Count;
		return SuperuserModerationMenu.AmendRefusal( ban, _data.Has( SuperuserPermissions.Amend ), _data.Has( SuperuserPermissions.AmendOwn ),
			_data.Has( ban ? SuperuserPermissions.Ban : SuperuserPermissions.Gag ), restriction.Policy, restriction.ActorSteamId, _data.SteamId(), editCount );
	}

	void LiftSelected( string reason ) => Lift( Find( _table.Selected ), reason );

	void AmendSelected( string value )
	{
		var restriction = Find( _table.Selected );
		if ( restriction is null || AmendRefusal( restriction ) != "" ) return;
		var line = SuperuserBansLines.Amend( restriction, _detail.AmendField, value );
		if ( line == "" ) return;
		SuperuserMenuSections.Change( _body, line, "", "" );
	}
	// Asks the host to lift it; the toast offers Undo, which issues what was left of it again
	void Lift( SuperuserMenuRestriction restriction, string reason )
	{
		if ( restriction is null || LiftRefusal( restriction ) != "" || _liftIds.Contains( restriction.Id ) ) return;
		var ban = restriction.Kind == "ban";
		var name = restriction.Name != "" ? restriction.Name : restriction.SteamId;
		var line = SuperuserBansLines.Lift( restriction, reason );
		var undo = SuperuserBansLines.Restore( restriction, System.DateTime.UtcNow.Ticks );
		var request = SuperuserMenuSections.Change( _body, line, ban ? "Lifted " + name + "'s ban" : "Ungagged " + name, undo );
		if ( request == 0 ) return;
		if ( _liftIds.Count >= MostLifting ) ForgetLift( 0 );
		_liftIds.Add( restriction.Id );
		_liftRequests.Add( request );
		_liftDone.Add( false );
		_liftsChanged = true;
		_shownVersion = -1;
	}

	void OpenMenu( string id )
	{
		var restriction = Find( id );
		if ( restriction is null ) return;
		var menu = SuperuserContextMenu.OpenAt( _body, Mouse.Position );
		var name = restriction.Name != "" ? restriction.Name : restriction.SteamId;
		menu.AddPlayerHeading( restriction.SteamId, name );
		var refusal = LiftRefusal( restriction );
		System.Action lift = () => { Lift( restriction, "" ); };
		menu.Add( "unlock", SuperuserLocale.Text( restriction.Kind == "ban" ? "Lift ban" : "Ungag" ), "/" + SuperuserBansLines.Lift( restriction, "" ),
			refusal == "" && !_liftIds.Contains( restriction.Id ), refusal != "" ? refusal : SuperuserLocale.Text( "Already being lifted" ), lift );
		menu.AddSeparator();
		var steamId = restriction.SteamId;
		System.Action player = () => { OpenPlayer( id ); };
		menu.Add( "person", SuperuserLocale.Text( "Open player" ), "", true, "", player );
		System.Action logs = () => { SuperuserMenuSections.Go( _body, "logs", steamId ); };
		menu.Add( "search", SuperuserLocale.Text( "Show in logs" ), "", true, "", logs );
	}

	void OpenPlayer( string id )
	{
		var restriction = Find( id );
		if ( restriction is not null ) SuperuserMenuSections.Go( _body, "players", restriction.SteamId );
	}

	/// <summary>Escape: clears the search, then the selection.</summary>
	public override bool Back()
	{
		if ( _search is null ) return false;
		if ( (_search.Text ?? "") != "" )
		{
			_search.Text = "";
			return true;
		}
		if ( _table.Selected == "" ) return false;
		_table.Select( "" );
		return true;
	}

	/// <summary>Shows the restrictions of a player (a 17-digit Steam ID: searched for, both kinds); selects the first once it comes.</summary>
	public override void Open( string key )
	{
		if ( _search is null || (key ?? "") == "" || key.Length != 17 || !SuperuserSteamId.IsValid( key ) ) return;
		if ( _data is null ) _data = SuperuserMenuSections.Data( _body );
		_kind.Set( "", false );
		_search.Text = key;
		_typed = key;
		_typedAt = -1f;
		_query.Key = "";
		_query.Search = key;
		_query.Page = 0;
		Ask();
	}
}

/// <summary>
/// One player's profile, online or not: a clean header card (64px avatar, name, rank with prefix, states as icons,
/// ping/last seen, Steam ID, family sharing lender, compact action icons and Notes trigger on the right), an optional
/// refusal banner when this admin can't act on them, then clean tabs: Overview (active restrictions, 4 KPI tiles,
/// 14-day incident column graph + breakdown bars, evasion risk gauge and activity summary), Moderation (history and
/// notes), Anticheat (check distribution graph and clickable flags), Linked (risk gauge, signals and linked accounts)
/// and Connection (network addresses). Shown in place or in its own window; each tab fetches its lists lazily.
/// </summary>
public sealed class SuperuserPlayerProfile : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Players/SuperuserPlayers.scss";
	const float TickSeconds = 30f;
	const string FlagsList = "canticheat.flags";
	const string FlagsPermission = "canticheat.view";

	bool _windowed;
	SuperuserMenuData _data;
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	SuperuserMenuProfile _head;
	List<string> _states = new List<string>();
	List<JsonObject> _recentFlags = new List<JsonObject>();
	int _flagTotal = -1;
	int _version = -1;
	int _stamp = -1;
	float _tickedAt = -100f;
	string _tab = "overview";

	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _rank;
	SuperuserTableIconCell _stateIcons;
	Sandbox.UI.Label _state;
	Sandbox.UI.Label _id;
	Sandbox.UI.Panel _family;
	SuperuserPlayerActions _actions;
	Sandbox.UI.Panel _assignments;
	SuperuserButton _changeRank;
	SuperuserButton _changePrefix;
	Sandbox.UI.Panel _refusedBar;
	Sandbox.UI.Label _refusedText;
	Sandbox.UI.Label _loading;

	Sandbox.UI.Panel _body;
	SuperuserSegmented _tabs;
	Sandbox.UI.Panel _acTabBtn;
	Sandbox.UI.Panel _linkedTabBtn;
	Sandbox.UI.Panel _connTabBtn;

	Sandbox.UI.Panel _overviewPane;
	Sandbox.UI.Panel _activeRestrictions;
	Sandbox.UI.Panel _kpis;
	Sandbox.UI.Panel _incidentCard;
	Sandbox.UI.Panel _overviewRisk;
	Sandbox.UI.Panel _activityCard;

	SuperuserPlayerModeration _moderation;

	Sandbox.UI.Panel _flagsPane;
	Sandbox.UI.Panel _flagsChart;
	SuperuserPlayerList _flags;

	Sandbox.UI.Panel _linkedPane;
	Sandbox.UI.Panel _linkedRisk;
	SuperuserPlayerList _evidence;
	SuperuserPlayerList _linked;

	Sandbox.UI.Panel _connPane;
	Sandbox.UI.Panel _connFacts;
	SuperuserPlayerList _addresses;

	/// <summary>Tells views apart (script objects can't be compared).</summary>
	public int Key { get; private set; }

	/// <summary>The player shown ("" for none).</summary>
	public string SteamId => _query.Key;

	/// <summary>In place: back to the list (the header's back icon, Escape) and into a window of its own (the pop-out icon).</summary>
	public System.Action BackTo { get; set; }
	public System.Action PopOutTo { get; set; }

	/// <summary>Told a Steam ID to show (a linked account, the family-share lender).</summary>
	public System.Action<string> OpenOther { get; set; }

	public SuperuserPlayerProfile( bool windowed )
	{
		_windowed = windowed;
		_query.List = "profile";
		Key = System.Guid.NewGuid().GetHashCode();
		StyleSheet.Load( StyleSheetPath );
		AddClass( "player-profile" );
		SetClass( "windowed", windowed );
		BuildHeader();
		BuildRefused();
		_loading = AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Loading player" ) ) );
		_loading.AddClass( "player-loading" );
		BuildBody();
	}

	void BuildHeader()
	{
		var header = AddChild<Sandbox.UI.Panel>( "player-header" );
		if ( !_windowed )
		{
			System.Action back = () => { var fn = BackTo; if ( fn is not null ) fn.Invoke(); };
			var btn = header.AddChild( new SuperuserIconButton( "arrow-left", SuperuserLocale.Text( "Back to players" ), "Esc", back ) );
			btn.AddClass( "player-back" );
		}
		_avatar = header.AddChild( new SuperuserAvatar() );
		_avatar.AddClass( "large" );
		var words = header.AddChild<Sandbox.UI.Panel>( "player-words" );
		_name = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "profile-name" );
		var line = words.AddChild<Sandbox.UI.Panel>( "player-line" );
		_rank = line.AddChild( new Sandbox.UI.Label( "" ) );
		_rank.AddClass( "player-rank" );
		_stateIcons = line.AddChild( new SuperuserTableIconCell() );
		_stateIcons.AddClass( "player-states" );
		_state = line.AddChild( new Sandbox.UI.Label( "" ) );
		_state.AddClass( "player-state" );
		var idRow = words.AddChild<Sandbox.UI.Panel>( "player-line" );
		_id = idRow.AddChild( new Sandbox.UI.Label( "" ) );
		_id.AddClass( "player-id" );
		System.Action copy = () => { if ( _query.Key != "" ) SuperuserPlayerMenu.Copy( this, SuperuserLocale.Text( "Steam ID" ), _query.Key ); };
		idRow.AddChild( new SuperuserIconButton( "copy", SuperuserLocale.Text( "Copy Steam ID" ), "", copy ) ).AddClass( "player-copy" );
		_family = words.AddChild<Sandbox.UI.Panel>( "player-family" );
		header.AddChild<Sandbox.UI.Panel>( "player-header-spacer" );
		var tools = header.AddChild<Sandbox.UI.Panel>( "player-header-tools" );
		_actions = tools.AddChild( new SuperuserPlayerActions() );
		if ( !_windowed )
		{
			System.Action pop = () => { var fn = PopOutTo; if ( fn is not null ) fn.Invoke(); };
			tools.AddChild( new SuperuserIconButton( "pop-out", SuperuserLocale.Text( "Open in its own window" ), "", pop ) );
		}

		// Separate from the moderation icons so both actions fit even in a narrow profile window.
		_assignments = AddChild<Sandbox.UI.Panel>( "player-assignments hidden" );
		System.Action rank = () => { SuperuserPlayerAssignment.Open( this, _data, _head, true ); };
		System.Action prefix = () => { SuperuserPlayerAssignment.Open( this, _data, _head, false ); };
		_changeRank = _assignments.AddChild( new SuperuserButton( SuperuserLocale.Text( "Change rank" ), "secondary", rank ) );
		_changePrefix = _assignments.AddChild( new SuperuserButton( SuperuserLocale.Text( "Change prefix" ), "secondary", prefix ) );
	}

	void BuildRefused()
	{
		_refusedBar = AddChild<Sandbox.UI.Panel>( "player-refused-bar hidden" );
		_refusedText = _refusedBar.AddChild( new Sandbox.UI.Label( "" ) );
		_refusedText.AddClass( "player-refused" );
	}

	void BuildBody()
	{
		_body = AddChild<Sandbox.UI.Panel>( "player-body hidden" );
		_tabs = _body.AddChild( new SuperuserSegmented() );
		_tabs.AddClass( "player-tabs" );
		_tabs.Add( "overview", SuperuserLocale.Text( "Overview" ), "", "" );
		_tabs.Add( "moderation", SuperuserLocale.Text( "Moderation" ), "", "" );
		_acTabBtn = _tabs.Add( "anticheat", SuperuserLocale.Text( "Anticheat" ), "", "" );
		_linkedTabBtn = _tabs.Add( "linked", SuperuserLocale.Text( "Linked" ), "", "" );
		_connTabBtn = _tabs.Add( "connection", SuperuserLocale.Text( "Connection" ), "", "" );
		_tabs.Set( "overview", false );
		System.Action<string> picked = SwitchTab;
		_tabs.Changed = picked;

		var scroll = _body.AddChild<Sandbox.UI.Panel>( "player-tab-scroll superuser-scroll" );
		BuildOverview( scroll );
		_moderation = scroll.AddChild( new SuperuserPlayerModeration() );
		_moderation.AddClass( "hidden" );
		System.Action onHist = RedrawGraphs;
		_moderation.HistoryLoaded = onHist;
		BuildFlags( scroll );
		BuildLinked( scroll );
		BuildConnection( scroll );
	}

	void BuildOverview( Sandbox.UI.Panel into )
	{
		_overviewPane = into.AddChild<Sandbox.UI.Panel>( "player-pane player-overview" );
		_activeRestrictions = _overviewPane.AddChild<Sandbox.UI.Panel>( "player-active-box hidden" );
		_kpis = _overviewPane.AddChild<Sandbox.UI.Panel>( "profile-kpi-row" );
		var grid = _overviewPane.AddChild<Sandbox.UI.Panel>( "profile-graphs-row" );
		_incidentCard = grid.AddChild<Sandbox.UI.Panel>( "profile-card" );
		var right = grid.AddChild<Sandbox.UI.Panel>( "profile-right-col" );
		_overviewRisk = right.AddChild<Sandbox.UI.Panel>( "profile-card hidden" );
		_activityCard = right.AddChild<Sandbox.UI.Panel>( "profile-card" );
	}

	void BuildFlags( Sandbox.UI.Panel into )
	{
		_flagsPane = into.AddChild<Sandbox.UI.Panel>( "player-pane hidden" );
		_flagsChart = _flagsPane.AddChild<Sandbox.UI.Panel>( "profile-card hidden" );
		_flags = _flagsPane.AddChild( new SuperuserPlayerList( FlagsList, SuperuserLocale.Text( "No flags." ) ) );
		_flags.KeyPrefix = "player:";
		System.Action<SuperuserMenuPage> filled = Flags;
		_flags.Filled = filled;
	}

	void BuildLinked( Sandbox.UI.Panel into )
	{
		_linkedPane = into.AddChild<Sandbox.UI.Panel>( "player-pane hidden" );
		_linkedRisk = _linkedPane.AddChild<Sandbox.UI.Panel>( "profile-card hidden" );
		_linkedPane.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Signals" ) ) ).AddClass( "player-subheading" );
		_evidence = _linkedPane.AddChild( new SuperuserPlayerList( "evidence", SuperuserLocale.Text( "No signals recorded." ) ) );
		System.Action<SuperuserMenuPage> ev = Evidence;
		_evidence.Filled = ev;
		_linkedPane.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Linked accounts" ) ) ).AddClass( "player-subheading" );
		_linked = _linkedPane.AddChild( new SuperuserPlayerList( "linked", SuperuserLocale.Text( "No linked accounts." ) ) );
		System.Action<SuperuserMenuPage> ln = Linked;
		_linked.Filled = ln;
	}

	void BuildConnection( Sandbox.UI.Panel into )
	{
		_connPane = into.AddChild<Sandbox.UI.Panel>( "player-pane hidden" );
		_connFacts = _connPane.AddChild<Sandbox.UI.Panel>( "profile-card" );
		_connPane.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Network addresses" ) ) ).AddClass( "player-subheading" );
		_addresses = _connPane.AddChild( new SuperuserPlayerList( "addresses", SuperuserLocale.Text( "No address known." ) ) );
		System.Action<SuperuserMenuPage> addr = Addresses;
		_addresses.Filled = addr;
	}

	void SwitchTab( string tab )
	{
		_tab = tab ?? "overview";
		_overviewPane.SetClass( "hidden", _tab != "overview" );
		_moderation.SetClass( "hidden", _tab != "moderation" );
		_flagsPane.SetClass( "hidden", _tab != "anticheat" );
		_linkedPane.SetClass( "hidden", _tab != "linked" );
		_connPane.SetClass( "hidden", _tab != "connection" );
		_version = -1;
	}

	/// <summary>Shows player <paramref name="steamId"/> ("" empties the view).</summary>
	public void Show( string steamId )
	{
		steamId = steamId ?? "";
		if ( steamId == _query.Key && _head is not null ) return;
		_query.Key = steamId;
		_head = null;
		_stamp = -1;
		_version = -1;
		_flagTotal = -1;
		_recentFlags.Clear();
		_avatar.Show( steamId );
		_name.Text = steamId;
		_rank.Text = "";
		_stateIcons.Set( "", "", "" );
		_state.Text = "";
		_id.Text = steamId;
		_family.DeleteChildren( true );
		_actions.Clear( steamId );
		_assignments.AddClass( "hidden" );
		_refusedBar.AddClass( "hidden" );
		_loading.Text = SuperuserLocale.Text( "Loading player" );
		_loading.SetClass( "hidden", steamId == "" );
		_body.SetClass( "hidden", true );
		_tabs.Set( "overview", false );
		SwitchTab( "overview" );
		_moderation.Show( steamId );
		_evidence.Show( steamId );
		_linked.Show( steamId );
		_flags.Show( steamId );
		_addresses.Show( steamId );
		Title( steamId );
	}

	/// <summary>Arms an action from a right-click menu ("Ban...", "Warn..."): opens its modal.</summary>
	public void Arm( string action ) => _actions.Arm( action );

	/// <summary>Escape: clears a pending armed action; false when nothing was armed.</summary>
	public bool Back() => _actions.Disarm();

	public override void Tick()
	{
		base.Tick();
		if ( _query.Key == "" ) return;
		if ( _data is null )
		{
			if ( SuperuserMenuSections.Root( this ) is null ) return;
			_data = SuperuserMenuSections.Data( this );
		}
		var version = _data.Version();
		if ( version != _version )
		{
			_version = version;
			Refresh();
		}
		if ( RealTime.Now - _tickedAt >= TickSeconds ) State();
	}

	void Refresh()
	{
		var page = _data.Page( _query );
		if ( page is null ) return;
		if ( page.Stamp != _stamp && page.State != "pending" )
		{
			_stamp = page.Stamp;
			var head = page.Items.Count > 0 ? page.Items[0] as SuperuserMenuProfile : null;
			if ( head is null ) Failed( page.Problem );
			else Fill( head );
		}
		if ( _head is null ) return;
		var rank = SuperuserPlayerAssignment.Allowed( _data, _head, true );
		var prefix = SuperuserPlayerAssignment.Allowed( _data, _head, false );
		_assignments.SetClass( "hidden", !rank && !prefix );
		_changeRank.SetClass( "hidden", !rank );
		_changePrefix.SetClass( "hidden", !prefix );
		_refusedBar.SetClass( "hidden", rank || prefix || _refusedText.Text == "" );
		var flagged = FlagsShown();
		var hasHist = _head.HistoryCount >= 0;
		_moderation.Refresh( _data, hasHist && (_tab == "overview" || _tab == "moderation"), hasHist && _tab == "moderation" );
		_flags.Refresh( _data, flagged && (_tab == "overview" || _tab == "anticheat") );
		var linkedOpen = _tab == "linked";
		_evidence.Refresh( _data, linkedOpen && _head.EvasionScore >= 0 );
		_linked.Refresh( _data, linkedOpen && _head.LinkedCount >= 0 );
		_addresses.Refresh( _data, _tab == "connection" && _head.AddressCount >= 0 );
	}

	void Failed( string problem )
	{
		_loading.Text = problem != "" ? problem : "The server couldn't send this player.";
	}

	void Fill( SuperuserMenuProfile head )
	{
		_head = head;
		_loading.AddClass( "hidden" );
		_body.RemoveClass( "hidden" );
		_name.Text = head.Name != "" ? head.Name : SuperuserLocale.Text( "Unknown player" );
		_rank.Text = SuperuserPlayersText.Rank( head.Prefix, head.RankTitle, head.RankEndsTicks, System.DateTime.UtcNow.Ticks );
		_rank.Tooltip = SuperuserPlayersText.RankTip( head.RankEndsTicks );
		_rank.TooltipClass = "superuser-tooltip";
		State();
		Family( head );
		_refusedText.Text = _actions.Set( head.SteamId, head.Name, head.Actions, head.Refused, head.Restrictions, head.NotesCount );
		UpdateTabs( head );
		_moderation.Fill( head );
		FillOverview( head );
		FillConnectionFacts( head );
		Title( head.Name != "" ? head.Name : head.SteamId );
	}

	void UpdateTabs( SuperuserMenuProfile head )
	{
		var flagged = FlagsShown();
		var linked = head.LinkedCount >= 0 || head.EvasionScore >= 0;
		var conn = head.AddressCount >= 0;
		_acTabBtn.SetClass( "hidden", !flagged );
		_linkedTabBtn.SetClass( "hidden", !linked );
		_connTabBtn.SetClass( "hidden", !conn );
		if ( (_tab == "anticheat" && !flagged) || (_tab == "linked" && !linked) || (_tab == "connection" && !conn) )
		{
			_tabs.Set( "overview", false );
			SwitchTab( "overview" );
		}
	}

	void FillOverview( SuperuserMenuProfile head )
	{
		var hasActive = head.Restrictions.Count > 0;
		_activeRestrictions.SetClass( "hidden", !hasActive );
		if ( hasActive ) SuperuserPlayerModeration.FillRestrictions( _activeRestrictions, head, head.SteamId, head.Name != "" ? head.Name : head.SteamId );
		var alert = AlertScore( head );
		var scored = head.EvasionScore >= 0;
		_overviewRisk.SetClass( "hidden", !scored );
		_linkedRisk.SetClass( "hidden", !scored );
		if ( scored )
		{
			SuperuserPlayerGraphs.FillRiskMeter( _overviewRisk, head.EvasionScore, alert );
			SuperuserPlayerGraphs.FillRiskMeter( _linkedRisk, head.EvasionScore, alert );
		}
		Activity( _activityCard, head );
		RedrawGraphs();
	}

	void RedrawGraphs()
	{
		if ( _head is null ) return;
		var flagged = FlagsShown();
		SuperuserPlayerGraphs.FillKpis( _kpis, _head, flagged, _flagTotal, AlertScore( _head ) );
		SuperuserPlayerGraphs.FillIncidentCard( _incidentCard, _moderation.RecentHistory, _recentFlags, flagged );
	}

	void FillConnectionFacts( SuperuserMenuProfile head )
	{
		_connFacts.DeleteChildren( true );
		_connFacts.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Session" ) ) ).AddClass( "profile-card-title" );
		var status = head.Online ? SuperuserLocale.Text( "Online" ) + " (" + head.Ping + " ms)" : SuperuserLocale.Text( "Offline" );
		var lbl = Line( _connFacts, SuperuserLocale.Text( "Status" ), status );
		if ( head.Online ) lbl.AddClass( "ok" );
		if ( head.FamilyOwner != "" )
		{
			var lender = head.FamilyOwnerName != "" ? head.FamilyOwnerName + " (" + head.FamilyOwner + ")" : head.FamilyOwner;
			Line( _connFacts, SuperuserLocale.Text( "Family share" ), lender );
		}
	}

	void Title( string text )
	{
		if ( !_windowed ) return;
		var at = Parent;
		for ( int level = 0; at is not null && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( at is SuperuserWindow window )
			{
				window.Title = text != "" ? text : SuperuserLocale.Text( "Player" );
				return;
			}
			at = at.Parent;
		}
	}

	void State()
	{
		_tickedAt = RealTime.Now;
		var head = _head;
		if ( head is null ) return;
		var now = System.DateTime.UtcNow.Ticks;
		var player = new SuperuserMenuPlayer();
		for ( int i = 0; i < head.Restrictions.Count; i++ )
		{
			var record = head.Restrictions[i];
			if ( record.Kind == "ban" )
			{
				player.Banned = true;
				player.BanEndsTicks = record.ExpiresTicks;
				player.BanBy = record.ActorName;
			}
			if ( record.Kind != "gag" ) continue;
			player.Gagged = true;
			player.GagEndsTicks = record.ExpiresTicks;
			player.GagBy = record.ActorName;
		}
		player.Flag = head.EvasionScore >= AlertScore( head ) ? "Ban-evasion score " + head.EvasionScore : "";
		player.LeftTicks = head.LastSeenTicks;
		SuperuserPlayersText.States( _states, player, !head.Online, now );
		_stateIcons.Set( _states[0], _states[1], _states[2] );
		_state.Text = head.Online ? head.Ping + " ms" : head.LastSeenTicks > 0 ? SuperuserLocale.Text( "Last seen" ) + " " + SuperuserMenuTime.Ago( head.LastSeenTicks ) : SuperuserLocale.Text( "Never seen here" );
		_state.Tooltip = head.Online ? SuperuserLocale.Text( "Ping" ) : SuperuserPlayersText.Utc( head.LastSeenTicks );
	}

	void Family( SuperuserMenuProfile head )
	{
		_family.DeleteChildren( true );
		if ( head.FamilyOwner == "" ) return;
		_family.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Game lent by" ) ) ).AddClass( "player-family-words" );
		var lender = _family.AddChild<Sandbox.UI.Panel>( "player-link" );
		lender.AddChild( new SuperuserAvatar() ).Show( head.FamilyOwner );
		var who = head.FamilyOwnerName != "" ? head.FamilyOwnerName : head.FamilyOwner;
		lender.AddChild( new Sandbox.UI.Label( who ) ).AddClass( "player-link-name" );
		lender.Tooltip = "Family sharing: their Steam account lent this player the game\n" + head.FamilyOwner;
		var owner = head.FamilyOwner;
		System.Action open = () => { Other( owner ); };
		lender.AddEventListener( "onclick", open );
	}

	void Other( string steamId )
	{
		var open = OpenOther;
		if ( open is not null ) open.Invoke( steamId );
	}

	int AlertScore( SuperuserMenuProfile head )
	{
		const int DefaultThreshold = 50;
		if ( head.EvasionThreshold > 0 ) return head.EvasionThreshold;
		var settings = _data is null ? null : _data.Settings();
		for ( int i = 0; settings is not null && i < settings.Count; i++ )
		{
			if ( settings[i].Key != SuperuserCoreSettings.EvasionThreshold ) continue;
			var value = 0;
			var text = settings[i].Value ?? "";
			for ( int c = 0; c < text.Length && c < 4 && text[c] >= '0' && text[c] <= '9'; c++ ) value = value * 10 + (text[c] - '0');
			return value > 0 ? value : DefaultThreshold;
		}
		return DefaultThreshold;
	}

	void Evidence( SuperuserMenuPage page )
	{
		var into = _evidence.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var evidence = page.Items[i] as SuperuserMenuEvidence;
			if ( evidence is null ) continue;
			var row = into.AddChild<Sandbox.UI.Panel>( "player-evidence" );
			row.AddChild( new Sandbox.UI.Label( "+" + evidence.Points ) ).AddClass( "player-evidence-points" );
			var words = row.AddChild<Sandbox.UI.Panel>( "player-evidence-words" );
			SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( evidence.Signal ) ) ).AddClass( "player-evidence-signal" );
			SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( evidence.Detail ) ) ).AddClass( "player-evidence-detail" );
		}
	}

	void Linked( SuperuserMenuPage page )
	{
		var into = _linked.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var linked = page.Items[i] as SuperuserMenuLinked;
			if ( linked is not null ) LinkedRow( into, linked );
		}
	}

	void LinkedRow( Sandbox.UI.Panel into, SuperuserMenuLinked linked )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-linked" );
		row.AddChild( new SuperuserAvatar() ).Show( linked.SteamId );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( linked.Name != "" ? linked.Name : linked.SteamId ) ) ).AddClass( "player-linked-name" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( linked.Why ) ) ).AddClass( "player-linked-why" );
		var state = row.AddChild( new SuperuserTableIconCell() );
		state.AddClass( "player-states" );
		state.Set( linked.Banned ? "ban" : "", linked.Banned ? "error" : "", linked.Banned ? SuperuserLocale.Text( "Banned" ) : "" );
		row.Tooltip = SuperuserLocale.Format( "Open {0}", linked.SteamId, null, null );
		var id = linked.SteamId;
		System.Action open = () => { Other( id ); };
		row.AddEventListener( "onclick", open );
	}

	bool FlagsShown()
	{
		if ( _data is null || !_data.Has( FlagsPermission ) ) return false;
		var modules = _data.Modules();
		for ( int i = 0; i < modules.Count; i++ )
			if ( modules[i].Id == "canticheat" ) return modules[i].Running;
		return false;
	}

	void Flags( SuperuserMenuPage page )
	{
		var into = _flags.Rows;
		into.DeleteChildren( true );
		if ( page.Query.Page == 0 )
		{
			_flagTotal = page.Count;
			_recentFlags.Clear();
		}
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var flag = page.Items[i] as JsonObject;
			if ( flag is null ) continue;
			if ( page.Query.Page == 0 ) _recentFlags.Add( flag );
			FlagRow( into, flag );
		}
		if ( page.Query.Page == 0 )
		{
			SuperuserPlayerGraphs.FillCheckBreakdown( _flagsChart, _recentFlags );
			RedrawGraphs();
		}
	}

	void FlagRow( Sandbox.UI.Panel into, JsonObject flag )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-flag" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( Text( flag, "checkTitle" ) ) ) ) ).AddClass( "player-flag-check" );
		SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( Text( flag, "reason" ) ) ) ).AddClass( "player-flag-detail" );
		var ticks = flag["at"] is null ? 0L : 621355968000000000L + flag["at"].GetValue<long>() * 10000000L;
		var when = row.AddChild( new Sandbox.UI.Label( SuperuserMenuTime.Ago( ticks ) ) );
		when.AddClass( "player-flag-when" );
		var action = Text( flag, "action" );
		when.Tooltip = SuperuserPlayersText.Utc( ticks ) + (action != "" ? "\nAction: " + action : "");
		var id = Text( flag, "id" );
		row.Tooltip = "Open this flag's evidence in CAnticheat";
		System.Action open = () => { SuperuserMenuSections.Go( this, "canticheat", "flag:" + id ); };
		row.AddEventListener( "onclick", open );
	}

	static string Text( JsonObject json, string key )
	{
		var node = json[key];
		return node is null ? "" : node.ToString();
	}

	void Addresses( SuperuserMenuPage page )
	{
		var into = _addresses.Rows;
		into.DeleteChildren( true );
		for ( int i = 0; i < page.Items.Count && i < SuperuserMenuPage.PageSize; i++ )
		{
			var item = page.Items[i];
			if ( item is null ) continue;
			Line( into, SuperuserLocale.Text( i == 0 && page.Query.Page == 0 ? "Last known" : "Earlier" ), item.ToString() );
		}
	}

	static void Activity( Sandbox.UI.Panel into, SuperuserMenuProfile head )
	{
		into.DeleteChildren( true );
		into.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Activity" ) ) ).AddClass( "profile-card-title" );
		if ( head.FirstSeenTicks == 0 && head.Sessions == 0 )
		{
			Quiet( into, "Never seen on this server. You can still ban, warn or add a note by Steam ID." );
			return;
		}
		Line( into, SuperuserLocale.Text( "First seen" ), SuperuserMenuTime.Ago( head.FirstSeenTicks ) ).Tooltip = SuperuserPlayersText.Utc( head.FirstSeenTicks );
		Line( into, SuperuserLocale.Text( "Last seen" ), head.Online ? SuperuserLocale.Text( "Now" ) : SuperuserMenuTime.Ago( head.LastSeenTicks ) ).Tooltip = SuperuserPlayersText.Utc( head.LastSeenTicks );
		Line( into, SuperuserLocale.Text( "Sessions" ), head.Sessions.ToString() );
		Line( into, SuperuserLocale.Text( "Playtime" ), SuperuserPlayersText.Span( head.PlaytimeMinutes ) );
		if ( head.Names.Count > 0 ) Line( into, SuperuserLocale.Text( "Earlier names" ), string.Join( ", ", head.Names ) );
	}

	/// <summary>A fact: its name and its value (returned, to colour or give a tooltip).</summary>
	public static Sandbox.UI.Label Line( Sandbox.UI.Panel into, string name, string value )
	{
		var row = into.AddChild<Sandbox.UI.Panel>( "player-fact" );
		row.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "player-fact-name" );
		var label = SuperuserText.Clip( row.AddChild( new Sandbox.UI.Label( value ?? "" ) ) );
		label.AddClass( "player-fact-value" );
		return label;
	}

	/// <summary>A quiet line saying there is nothing (secondary text).</summary>
	public static void Quiet( Sandbox.UI.Panel into, string text )
	{
		into.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "player-quiet" );
	}
}

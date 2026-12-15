/// <summary>
/// Ranks: who may do what. Three tabs: Ranks (each rank with its immunity and members; owners also edit its
/// permissions, inheritance, limits, and create and delete ranks), Players (owners: permissions given to one player
/// directly) and Check access (whether a player has a permission, and why). Admins with admin.ranks.manage see only
/// the ranks and give or take those below their own. Rebuilt only when the data changes.
/// </summary>
public sealed class SuperuserRanksSection : SuperuserMenuSection
{
	const string StyleSheetPath = "/Code/UI/Ranks/SuperuserRanks.scss";

	Sandbox.UI.Panel _body;
	SuperuserSegmented _tabs;
	Sandbox.UI.Panel _ranksTab;
	Sandbox.UI.Panel _playersTab;
	Sandbox.UI.Panel _checkTab;
	SuperuserRanksView _ranks;
	SuperuserRanksPlayers _players;
	SuperuserRanksCheck _check;
	SuperuserRanksContext _context = new SuperuserRanksContext();
	int _shownVersion = -1;

	public override string Id() => "ranks";
	public override string Title() => SuperuserLocale.Text( "Ranks" );
	public override string Icon() => "lock";
	public override int Order() => 45;
	public override string Permission() => SuperuserPermissions.RanksManage + "|" + SuperuserPermissions.PermissionsExplain;
	public override float PopWidth() => 880f;
	public override float PopHeight() => 560f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( StyleSheetPath );
		body.AddClass( "ranks" );
		_tabs = body.AddChild( new SuperuserSegmented() );
		_tabs.AddClass( "ranks-tabs" );
		_ranksTab = _tabs.Add( "ranks", SuperuserLocale.Text( "Ranks" ), "", SuperuserLocale.Text( "Each rank's immunity, members and permissions." ) );
		_playersTab = _tabs.Add( "players", SuperuserLocale.Text( "Players" ), "", SuperuserLocale.Text( "Permissions given to one player directly." ) );
		_checkTab = _tabs.Add( "check", SuperuserLocale.Text( "Check access" ), "", SuperuserLocale.Text( "Whether a player has a permission, and why." ) );
		System.Action<string> picked = value => { ShowTab( value ); };
		_tabs.Changed = picked;
		_ranks = body.AddChild( new SuperuserRanksView( _context ) );
		_players = body.AddChild( new SuperuserRanksPlayers( _context ) );
		_check = body.AddChild( new SuperuserRanksCheck( _context ) );
		_tabs.Set( "ranks", false );
		ShowTab( "ranks" );
	}

	void ShowTab( string tab )
	{
		_ranks.SetClass( "hidden", tab != "ranks" );
		_players.SetClass( "hidden", tab != "players" );
		_check.SetClass( "hidden", tab != "check" );
		if ( tab == "check" ) _check.Arrived();
	}

	public override void Shown()
	{
		_shownVersion = -1;
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		_context.Data = data;
		var version = data.Version();
		if ( version != _shownVersion )
		{
			_shownVersion = version;
			Refresh( data );
		}
		if ( _tabs.Value == "players" ) _players.Pulse();
		else if ( _tabs.Value == "ranks" ) _ranks.Pulse();
	}

	// What this admin may use decides the tabs; each tab takes in the new data
	void Refresh( SuperuserMenuData data )
	{
		var owner = SuperuserRanksRules.MayEdit( data );
		var ranks = owner || data.Has( SuperuserPermissions.RanksManage );
		var check = owner || data.Has( SuperuserPermissions.PermissionsExplain );
		_ranksTab.SetClass( "hidden", !ranks );
		_playersTab.SetClass( "hidden", !owner );
		_checkTab.SetClass( "hidden", !check );
		_tabs.SetClass( "hidden", (ranks ? 1 : 0) + (owner ? 1 : 0) + (check ? 1 : 0) <= 1 );
		var tab = _tabs.Value;
		if ( (tab == "ranks" && !ranks) || (tab == "players" && !owner) || (tab == "check" && !check) )
		{
			var fallback = ranks ? "ranks" : check ? "check" : "ranks";
			_tabs.Set( fallback, false );
			ShowTab( fallback );
		}
	}

	/// <summary>Escape: closes what the tab has open (a search), then goes back to the Ranks tab.</summary>
	public override bool Back()
	{
		if ( _body is null ) return false;
		if ( _tabs.Value == "ranks" ) return _ranks.Back();
		if ( _tabs.Value == "players" && _players.Back() ) return true;
		var data = SuperuserMenuSections.Data( _body );
		if ( !SuperuserRanksRules.MayEdit( data ) && !data.Has( SuperuserPermissions.RanksManage ) ) return false;
		_tabs.Set( "ranks", false );
		ShowTab( "ranks" );
		return true;
	}

	/// <summary>Opens a rank by its id, or a player by Steam id (owners: their own permissions and rank).</summary>
	public override void Open( string key )
	{
		if ( _body is null || (key ?? "") == "" ) return;
		var data = SuperuserMenuSections.Data( _body );
		_context.Data = data;
		var owner = SuperuserRanksRules.MayEdit( data );
		if ( !owner && !data.Has( SuperuserPermissions.RanksManage ) )
		{
			_tabs.Set( "check", false );
			ShowTab( "check" );
			return;
		}
		var player = SuperuserSteamId.IsValid( key ) && owner;
		_tabs.Set( player ? "players" : "ranks", false );
		ShowTab( player ? "players" : "ranks" );
		if ( player ) _players.Pick( key );
		else _ranks.Pick( key );
	}
}

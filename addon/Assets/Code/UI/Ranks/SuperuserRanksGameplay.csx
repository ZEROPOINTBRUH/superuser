/// <summary>Rank-aware rules from the host's permission-filtered settings snapshot. No game-wide Sandbox settings.</summary>
public sealed class SuperuserRanksGameplay : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	SuperuserTextField _search;
	SuperuserSegmented _scope;
	SuperuserTable _table;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<SuperuserTableRow> _matches = new List<SuperuserTableRow>();
	string _rank = "";
	string _typed = "";
	int _version = -1;

	public SuperuserRanksGameplay( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-gameplay" );
		var bar = AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_search = SuperuserRanksUi.Search( bar, SuperuserLocale.Text( "Search tools, items, limits…" ) );
		_scope = bar.AddChild( new SuperuserSegmented() );
		_scope.AddClass( "ranks-scope" );
		_scope.Add( "all", SuperuserLocale.Text( "All" ), "", SuperuserLocale.Text( "All editable gameplay rules." ) );
		_scope.Add( "own", SuperuserLocale.Text( "Overrides" ), "", SuperuserLocale.Text( "Only rules set on this rank." ) );
		_scope.Set( "all", false );
		System.Action<string> filter = value => { _version = -1; };
		_scope.Changed = filter;
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Select a rule to override it. Inherited values follow the server, not parent ranks." ) ) ).AddClass( "ranks-note" );
		_table = AddChild( new SuperuserTable() );
		_table.AddColumn( SuperuserLocale.Text( "Rule" ), 0f, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Group" ), 126f, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Value" ), 0f, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Source" ), 100f, true, false );
		_table.ActivateOnClick = true;
		System.Action<string> edit = Edit;
		_table.RowActivated = edit;
	}

	// These two gameplay settings are read once per world. Prop Protection reads only its lists per player.
	public static bool IsRule( SuperuserMenuSetting setting )
	{
		var key = setting.Key;
		if ( key.StartsWith( "gameplay." ) ) return key != "gameplay.game_speed" && key != "gameplay.equal_rank_may_act";
		return setting.Kind == "list" && SuperuserSettingDefinition.IsBlocklist( key );
	}

	public static bool MayEdit( SuperuserMenuData data, SuperuserMenuRank rank )
	{
		if ( rank is null ) return false;
		if ( data.IsOwner() ) return true;
		return data.Has( SuperuserPermissions.RanksManage ) && rank.Id != SuperuserRanksRules.Owner
			&& Math.Max( rank.Immunity, rank.EffectiveImmunity ) < data.Immunity();
	}

	public bool Available( SuperuserMenuRank rank )
	{
		if ( !MayEdit( _context.Data, rank ) ) return false;
		var settings = _context.Data.Settings();
		for ( int i = 0; i < settings.Count; i++ )
			if ( IsRule( settings[i] ) ) return true;
		return false;
	}

	public void Pulse( SuperuserMenuRank rank )
	{
		var typed = _search.Text ?? "";
		var data = _context.Data;
		var refresh = _rank != rank.Id || _version != data.SettingsVersion;
		if ( !refresh && typed == _typed ) return;
		if ( typed != _typed ) _table.Pager.Set( 0, _table.Pager.Count );
		_typed = typed;
		if ( refresh ) BuildRows( data, rank );
		var query = typed.Trim().ToLowerInvariant();
		if ( query == "" )
		{
			_table.Empty = SuperuserLocale.Text( _scope.Value == "own" ? "This rank inherits every rule from the server." : "No editable gameplay rules." );
			_table.SetRows( _rows );
			return;
		}

		// Also match exact keys and examples such as Inflator, even when a list is empty.
		_matches.Clear();
		foreach ( SuperuserTableRow row in _rows )
			if ( SuperuserTableView.Matches( row, query ) || row.Key.Contains( query )
				|| row.TipAt( 0 ).IndexOf( query, System.StringComparison.OrdinalIgnoreCase ) >= 0 ) _matches.Add( row );
		_table.Empty = SuperuserLocale.Format( "No matches for \"{0}\"", typed, null, null );
		_table.SetRows( _matches );
	}

	void BuildRows( SuperuserMenuData data, SuperuserMenuRank rank )
	{
		_rank = rank.Id;
		_version = data.SettingsVersion;
		var own = _scope.Value == "own";
		_rows.Clear();
		foreach ( SuperuserMenuSetting setting in data.Settings() )
		{
			if ( !IsRule( setting ) ) continue;
			var value = setting.Override( _rank );
			if ( own && value is null ) continue;
			var row = new SuperuserTableRow();
			row.Key = setting.Key;
			row.Cells.Add( SuperuserLocale.Text( setting.Title ) );
			row.Cells.Add( SuperuserLocale.Text( setting.Key.StartsWith( "propprotection." ) ? "Prop Protection" : setting.Group ) );
			row.Cells.Add( Display( value ?? setting.Value ) );
			row.Cells.Add( SuperuserLocale.Text( value is null ? "Inherited" : "Override" ) );
			row.Tones.Add( "" );
			row.Tones.Add( "muted" );
			row.Tones.Add( "" );
			row.Tones.Add( value is null ? "muted" : "ok" );
			row.Tips.Add( SuperuserLocale.Text( setting.Description ) );
			row.Tips.Add( setting.Key );
			row.Tips.Add( row.Cells[2] );
			row.Tips.Add( SuperuserLocale.Text( "Server" ) + ": " + Display( setting.Value ) );
			_rows.Add( row );
		}
	}

	public static string Display( string value )
	{
		if ( value == "" ) return SuperuserLocale.Text( "Empty" );
		if ( value == "true" || value == "false" ) return SuperuserLocale.Text( value == "true" ? "On" : "Off" );
		return value;
	}

	public static SuperuserMenuSetting Find( SuperuserMenuData data, string key )
	{
		foreach ( var setting in data.Settings() )
			if ( setting.Key == key && IsRule( setting ) ) return setting;
		return null;
	}

	void Edit( string key )
	{
		var rank = _context.Find( _rank );
		if ( !MayEdit( _context.Data, rank ) ) return;
		var rule = Find( _context.Data, key );
		if ( rule is not null ) SuperuserRanksRule.Open( this, _context, rank, rule );
	}

	public bool Back()
	{
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}
}

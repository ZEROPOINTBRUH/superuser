/// <summary>
/// Prefixes: the module's section, for staff with prefixes.manage or prefixes.assign while Prefixes runs. Three tabs:
/// Prefixes (a list of 20 a page, each drawn live with its effects, and the editor with its live preview and the
/// effect code editor), Ranks (which rank wears which) and Players (each online player's own prefix). The host sends
/// the state when the section shows and again on every change; every change is a command with Undo. The editor is
/// built the first time the section shows and the Ranks and Players tabs the first time they are picked, so building
/// the section ahead (prewarm) stays light.
/// </summary>
public sealed class SuperuserPrefixesSection : SuperuserMenuSection
{
	public const string StyleSheetPath = "/Modules/Prefixes/UI/SuperuserPrefixes.scss";
	const float FindSeconds = 1f;
	const float AskSeconds = 3f;
	const float WatchSeconds = 20f;

	Sandbox.UI.Panel _body;
	SuperuserSegmented _tabs;
	Sandbox.UI.Panel _prefixesPane;
	Sandbox.UI.Panel _state;
	Sandbox.UI.Label _stateText;
	SuperuserButton _new;
	SuperuserPager _pager;
	SuperuserPrefixesEditor _editor;
	SuperuserPrefixesAssignments _ranks;
	SuperuserPrefixesAssignments _players;
	SuperuserPrefixesCodeWindow _code;
	List<SuperuserPrefixesRow> _rows = new List<SuperuserPrefixesRow>();
	SuperuserPrefixesNet _net;
	float _foundAt = -100f;
	float _askedAt = -100f;
	float _watchedAt;
	bool _askNow;
	string _savedNew = "";
	string _savingId = "";
	string _syncEditor = "";
	int _saveStateVersion = -1;
	int _page;
	int _shownVersion = -1;
	int _shownAnswers;
	string _picked = "";
	bool _loadedOnce;

	public override string Id() => "prefixes";
	public override string Title() => SuperuserLocale.Text( "Prefixes" );
	public override string Icon() => "edit";
	public override int Order() => 110;
	public override string Permission() => SuperuserPrefixesModule.ManagePermission + "|" + SuperuserPrefixesModule.AssignPermission;
	public override string Module() => "prefixes";
	public override float PopWidth() => 900f;
	public override float PopHeight() => 640f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.AddClass( "prefixes" );
		body.StyleSheet.Load( StyleSheetPath );
		_tabs = body.AddChild( new SuperuserSegmented() );
		_tabs.AddClass( "tabs" );
		_tabs.AddClass( "prefixes-tabs" );
		_tabs.Add( "prefixes", SuperuserLocale.Text( "Prefixes" ), "", SuperuserLocale.Text( "Make and edit prefixes" ) );
		_tabs.Add( "ranks", SuperuserLocale.Text( "Ranks" ), "", SuperuserLocale.Text( "Which rank wears which prefix" ) );
		_tabs.Add( "players", SuperuserLocale.Text( "Players" ), "", SuperuserLocale.Text( "Players' own prefixes" ) );
		_tabs.Set( "prefixes", false );
		System.Action<string> tab = Tab;
		_tabs.Changed = tab;
		_state = body.AddChild<Sandbox.UI.Panel>( "prefixes-state" );
		_stateText = _state.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Loading..." ) ) );
		_stateText.AddClass( "prefixes-quiet" );
		BuildPrefixes( body );
		Tab( "prefixes" );
	}

	void BuildPrefixes( Sandbox.UI.Panel body )
	{
		_prefixesPane = body.AddChild<Sandbox.UI.Panel>( "prefixes-columns" );
		var main = _prefixesPane.AddChild<Sandbox.UI.Panel>( "prefixes-main" );
		System.Action create = () => { Pick( null ); };
		_new = main.AddChild( new SuperuserButton( SuperuserLocale.Text( "New prefix" ), "secondary", create ) );
		_new.AddClass( "prefixes-new" );
		var list = main.AddChild<Sandbox.UI.Panel>( "prefixes-list" );
		for ( var i = 0; i < SuperuserMenuPage.PageSize; i++ ) _rows.Add( Row( list.AddChild( new SuperuserPrefixesRow() ) ) );
		_pager = main.AddChild( new SuperuserPager() );
		System.Action<int> turned = Turned;
		_pager.Changed = turned;
	}

	// The editor, the first time the section shows
	void BuildEditor()
	{
		if ( _editor is not null ) return;
		_editor = _prefixesPane.AddChild( new SuperuserPrefixesEditor() );
		System.Action<string> save = Save;
		_editor.SaveAsked = save;
		System.Action<string> delete = Delete;
		_editor.DeleteAsked = delete;
		System.Action<string> code = OpenCode;
		_editor.CodeAsked = code;
		_editor.Load( null, false );
		_loadedOnce = false;
	}

	SuperuserPrefixesRow Row( SuperuserPrefixesRow row )
	{
		System.Action pick = () => { Pick( row.Prefix ); };
		row.AddEventListener( "onclick", pick );
		row.Show( null, null, "", false, false );
		return row;
	}

	void Tab( string value )
	{
		if ( value == "ranks" && _ranks is null ) _ranks = Assignments( false );
		if ( value == "players" && _players is null ) _players = Assignments( true );
		_prefixesPane.SetClass( "hidden", value != "prefixes" );
		if ( _ranks is not null ) _ranks.SetClass( "hidden", value != "ranks" );
		if ( _players is not null ) _players.SetClass( "hidden", value != "players" );
	}

	// A Ranks or Players tab, the first time it is picked; the next update fills it
	SuperuserPrefixesAssignments Assignments( bool players )
	{
		_shownVersion = -1;
		var tab = _body.AddChild( new SuperuserPrefixesAssignments( players ) );
		System.Action<string> run = Run;
		tab.RunAsked = run;
		return tab;
	}

	SuperuserPrefixesNet Net()
	{
		if ( _net is not null && _net.IsValid() && !_net.GameObject.IsDestroyed ) return _net;
		_net = null;
		if ( RealTime.Now - _foundAt < FindSeconds ) return null;
		_foundAt = RealTime.Now;
		_net = SuperuserPrefixesNet.Find( Game.ActiveScene );
		if ( _net is not null )
		{
			_askedAt = -100f;
			_shownVersion = -1;
			_shownAnswers = _net.Seen.Answers;
		}
		return _net;
	}

	SuperuserPrefixesView View()
	{
		var net = Net();
		return net is null ? null : net.View;
	}

	public override void Shown()
	{
		BuildEditor();
		_shownVersion = -1;
		_askedAt = -100f;
		_askNow = true;
		_watchedAt = RealTime.Now;
	}

	public override void Hidden()
	{
		var view = View();
		foreach ( var row in _rows ) row.Release( view );
		if ( _editor is not null ) _editor.Release( view );
		_shownVersion = -1;
		// Off the screen: the host stops sending the state until the page asks again
		var net = Net();
		if ( net is not null && net.Seen.Heard ) net.Watch( false );
	}

	public override void Update()
	{
		BuildEditor();
		var net = Net();
		if ( net is null )
		{
			_stateText.Text = "Prefixes aren't running on this server.";
			_state.SetClass( "hidden", false );
			return;
		}

		var seen = net.Seen;
		if ( (!seen.Heard || _askNow) && RealTime.Now - _askedAt > AskSeconds ) Ask( net );
		if ( seen.Heard && RealTime.Now - _watchedAt > WatchSeconds )
		{
			_watchedAt = RealTime.Now;
			net.Watch( true );
		}

		if ( seen.Answers != _shownAnswers )
		{
			_shownAnswers = seen.Answers;
			Answered( seen );
		}

		if ( seen.Version != _shownVersion )
		{
			_shownVersion = seen.Version;
			Fill( seen );
		}

		_editor.Refresh( net.View );
	}

	void Ask( SuperuserPrefixesNet net )
	{
		_askNow = false;
		_askedAt = RealTime.Now;
		net.AskState( _page );
	}

	void Fill( SuperuserPrefixesSeen seen )
	{
		_state.SetClass( "hidden", seen.Heard && seen.Problem == "" );
		_stateText.Text = seen.Problem != "" ? seen.Problem : SuperuserLocale.Text( "Loading..." );
		_stateText.SetClass( "red", seen.Problem != "" );
		if ( !seen.Heard ) return;
		var view = View();
		var name = Connection.Local is null ? "Player" : Connection.Local.DisplayName;
		for ( var i = 0; i < _rows.Count; i++ )
		{
			var prefix = i < seen.Prefixes.Count ? seen.Prefixes[i] : null;
			_rows[i].Show( prefix, view, name, i % 2 == 1, prefix is not null && prefix.Id == _picked );
		}

		_pager.Set( seen.Page, seen.Pages );
		_new.SetEnabled( seen.Manage, "Making prefixes needs prefixes.manage." );
		if ( _ranks is not null ) _ranks.Show( seen );
		if ( _players is not null ) _players.Show( seen );
		if ( _syncEditor != "" && seen.StateVersion > _saveStateVersion )
		{
			var synced = Find( seen, _syncEditor );
			if ( synced is not null )
			{
				_syncEditor = "";
				_picked = synced.Id;
				foreach ( var row in _rows ) row.Pick( row.Prefix is not null && row.Prefix.Id == _picked );
				if ( _editor is not null ) _editor.SyncLoaded( synced, seen.Manage );
			}
		}
		if ( !_loadedOnce || (_picked != "" && Find( seen, _picked ) is null && !seen.Ids.Contains( _picked )) )
		{
			_loadedOnce = true;
			Pick( seen.Prefixes.Count > 0 ? seen.Prefixes[0] : null );
		}
	}

	static SuperuserPrefix Find( SuperuserPrefixesSeen seen, string id )
	{
		foreach ( var prefix in seen.Prefixes )
			if ( prefix.Id == id ) return prefix;
		return null;
	}

	void Pick( SuperuserPrefix prefix )
	{
		_picked = prefix is null ? "" : prefix.Id;
		_savedNew = "";
		_savingId = "";
		_syncEditor = "";
		foreach ( var row in _rows ) row.Pick( row.Prefix is not null && row.Prefix.Id == _picked );
		var net = Net();
		if ( _editor is not null ) _editor.Load( prefix, net is not null && net.Seen.Manage );
		if ( _code is not null && _code.IsValid() ) _code.Close();
	}

	void Turned( int page )
	{
		_page = page;
		var net = Net();
		if ( net is not null ) Ask( net );
	}

	void Save( string json )
	{
		var net = Net();
		if ( net is null ) return;
		_editor.ShowProblem( "" );
		_savedNew = "";
		_savingId = _editor.LoadedId;
		_saveStateVersion = net.Seen.StateVersion;
		if ( _editor.IsNew )
		{
			try
			{
				_savedNew = _editor.Draft().Id;
				_savingId = _savedNew;
			}
			catch ( Exception )
			{
				_savedNew = "";
				_savingId = "";
			}
		}

		net.AskSave( json, _editor.IsNew );
	}

	// An Undo, or a change from the Ranks and Players tabs: run on the host as this staff member
	void Run( string line )
	{
		var net = Net();
		if ( net is null || line == "" ) return;
		net.AskRun( line );
	}

	void Answered( SuperuserPrefixesSeen seen )
	{
		if ( !seen.AnswerOk )
		{
			_savedNew = "";
			_savingId = "";
			_syncEditor = "";
			_editor.ShowProblem( seen.AnswerText );
			SuperuserToasts.ShowReplacing( _body, "prefixes-save", seen.AnswerText, "error", "", null );
			return;
		}

		_editor.ShowProblem( "" );
		SuperuserToasts.Show( _body, seen.AnswerText, "ok", "", null );
		if ( _savedNew != "" )
		{
			_picked = _savedNew;
			_syncEditor = _savedNew;
		}
		else if ( _savingId != "" )
		{
			_syncEditor = _savingId;
		}
		_savedNew = "";
		_savingId = "";
	}

	void Delete( string id )
	{
		var net = Net();
		if ( net is null ) return;
		net.AskDelete( id );
	}

	// The effect code editor for one part, in its own window over the menu
	void OpenCode( string part )
	{
		if ( _code is not null && _code.IsValid() ) _code.Close();
		_code = new SuperuserPrefixesCodeWindow( _editor, part );
		SuperuserMenuSections.Adopt( _body, _code.Window );
	}

	public override bool Back()
	{
		if ( _code is null || !_code.IsValid() ) return false;
		_code.Close();
		return true;
	}
}

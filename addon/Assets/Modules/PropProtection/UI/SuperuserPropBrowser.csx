/// <summary>List and detail view for one server setting. The host alone applies and acknowledges each edit.</summary>
public sealed class SuperuserPropBrowser : Sandbox.UI.Panel
{
	public const int PageSize = 12;
	SuperuserWindow _window;
	SuperuserMenuData _data;
	string _key;
	string _kind;
	SuperuserPropSearch _search;
	SuperuserPropBlocks _blocks;
	SuperuserTextField _field;
	SuperuserSegmented _tabs;
	SuperuserPager _pager;
	SuperuserButton _retry;
	Sandbox.UI.Label _status;
	Sandbox.UI.Panel _list;
	SuperuserPropDetails _details;
	List<SuperuserPropResult> _rows = new List<SuperuserPropResult>();
	string _text = "";
	string _value;
	int _version = -1;
	int _request;
	int _selected = -1;
	int _shown;
	int _nextThumb;
	Task _firstLoad;
	Task _secondLoad;
	Task _lookup;
	float _lookupDue;
	float _lastScroll = -1;
	float _lastHeight;
	public bool Busy => _request != 0;

	public SuperuserPropBrowser( SuperuserWindow window, SuperuserMenuData data, string key, string kind )
	{
		_window = window;
		_data = data;
		_key = key;
		_kind = kind;
		_blocks = new SuperuserPropBlocks( kind );
		_search = new SuperuserPropSearch( kind, _blocks );
		AddClass( "prop-browser" );
		Toolbar();
		var split = AddChild<Sandbox.UI.Panel>( "prop-split" );
		var left = split.AddChild<Sandbox.UI.Panel>( "prop-results" );
		_list = left.AddChild<Sandbox.UI.Panel>( "prop-list superuser-scroll" );
		for ( int i = 0; i < PageSize; i++ ) _rows.Add( _list.AddChild( new SuperuserPropResult( this, i ) ) );
		var footer = left.AddChild<Sandbox.UI.Panel>( "prop-status" );
		_status = SuperuserText.Clip( footer.AddChild( new Sandbox.UI.Label( "" ) ) );
		System.Action retry = () => { Begin( _search.Page, false ); };
		_retry = footer.AddChild( new SuperuserButton( SuperuserLocale.Text( "Retry" ), "secondary", retry ) );
		_pager = left.AddChild( new SuperuserPager() );
		System.Action<int> turn = page => { Begin( page, false ); };
		_pager.Changed = turn;
		_details = split.AddChild( new SuperuserPropDetails( this ) );
		Begin( 0, false );
	}

	void Toolbar()
	{
		var bar = AddChild<Sandbox.UI.Panel>( "prop-toolbar" );
		var well = bar.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		SuperuserIcons.Add( well, "search" );
		_field = well.AddChild( new SuperuserTextField() );
		_field.AddClass( "superuser-search" );
		_field.Placeholder = SuperuserLocale.Text( "Search " + _kind );
		_field.MaxLength = 96;
		System.Func<string, bool> handle = Key;
		_field.Keys = handle;
		_tabs = bar.AddChild( new SuperuserSegmented() );
		if ( _kind == "models" ) _tabs.Add( "cloud", "sbox.game", "", "Online models" );
		_tabs.Add( "local", SuperuserLocale.Text( "Installed" ), "", "Search installed " + _kind );
		_tabs.Add( "blocked", SuperuserLocale.Text( "Blocked" ), "", "Manage blocked " + _kind );
		_tabs.Set( _kind == "models" ? "cloud" : "local", false );
		System.Action<string> change = mode => { Begin( 0, false ); };
		_tabs.Changed = change;
		System.Action manual = Manual;
		bar.AddChild( new SuperuserIconButton( "add", "Block a specific ID or path", "", manual ) );
	}

	public void FocusSearch() => _field.Focus();

	public override void OnDeleted()
	{
		_search.Cloud.Cancel();
		base.OnDeleted();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _window.IsMinimised || _window.HasClass( "passive" ) ) return;
		if ( _version != _data.Version() && !Sync() ) return;
		var text = _field.Text ?? "";
		if ( text != _text ) Begin( 0, true );
		if ( _search.Update() ) Bind();
		if ( _shown == 0 ) return;
		if ( _lookupDue > 0 && RealTime.Now >= _lookupDue && (_lookup is null || _lookup.IsCompleted) )
		{
			_lookupDue = 0;
			_lookup = Lookup( _rows[_selected].Asset );
		}
		Reveal();
	}

	bool Sync()
	{
		_version = _data.Version();
		var settings = _data.Settings();
		for ( int i = 0; i < settings.Count && i < 512; i++ )
		{
			if ( settings[i].Key != _key ) continue;
			var value = settings[i].Value ?? "";
			var changed = value != _value;
			var wasBusy = Busy;
			if ( wasBusy )
			{
				var result = _data.Result( _request );
				if ( result is null || result.State != "pending" ) _request = 0;
			}
			if ( changed )
			{
				_value = value;
				_blocks.Read( value );
				_window.SetChip( _blocks.Entries.Count + " blocked", false, "Server block-list" );
				if ( _tabs.Value == "blocked" ) Begin( _search.Page, false );
			}
			if ( changed || wasBusy != Busy ) RefreshActions();
			return true;
		}
		// The permission-filtered settings feed no longer includes this key.
		_window.Delete( true );
		return false;
	}

	void Begin( int page, bool typing )
	{
		_text = _field.Text ?? "";
		_search.Begin( _tabs.Value, _text, page, typing );
		if ( _shown > 0 )
		{
			if ( _selected >= 0 ) _rows[_selected].RemoveClass( "selected" );
			for ( int i = 0; i < _shown; i++ ) _rows[i].Show( null );
			_shown = 0;
			_selected = -1;
			_details.Show( null );
		}
		_retry.AddClass( "hidden" );
		_pager.Set( 0, 1 );
		_status.Text = SuperuserLocale.Text( "Searching..." );
	}

	void Bind()
	{
		var items = _search.Results;
		if ( items is null )
		{
			_status.Text = "Couldn't reach sbox.game. Installed models are still available.";
			_retry.RemoveClass( "hidden" );
			return;
		}
		var offset = _search.Mode == "cloud" ? 0 : _search.Page * PageSize;
		var previous = _shown;
		_shown = Math.Min( PageSize, items.Count - offset );
		for ( int i = previous; i < _shown; i++ )
		{
			var item = items[offset + i];
			_rows[i].Show( item );
			if ( _search.Mode != "blocked" && _blocks.Stored( item.Key ) != "" ) _search.Remember( item );
		}
		var noun = _kind == "entities" ? "entity" : _kind == "models" ? "model" : "tool";
		_status.Text = _shown == 0 ? EmptyText() : _search.Total + " " + (_search.Total == 1 ? noun : _kind);
		_lastScroll = -1;
		if ( _search.Searching ) _status.Text = "Indexing installed " + _kind + "...";
		else _pager.Set( _search.Page, (_search.Total + PageSize - 1) / PageSize );
		if ( _shown > 0 && _selected < 0 ) Select( 0 );
	}

	string EmptyText()
	{
		if ( _search.Mode == "blocked" && _blocks.Entries.Count == 0 ) return "No blocked " + _kind + ".";
		return "No matching " + _kind + ".";
	}

	// Start at most one new thumbnail per frame and only for visible rows.
	void Reveal()
	{
		var scroll = _list.ScrollOffset.y;
		var rect = _list.Box.Rect;
		if ( scroll != _lastScroll || rect.Height != _lastHeight )
		{
			_lastScroll = scroll;
			_lastHeight = rect.Height;
			_nextThumb = 0;
		}
		if ( _nextThumb >= _shown || rect.Height <= 0 ) return;
		var firstFree = _firstLoad is null || _firstLoad.IsCompleted;
		if ( !firstFree && _secondLoad is not null && !_secondLoad.IsCompleted ) return;
		while ( _nextThumb < _shown )
		{
			var row = _rows[_nextThumb++];
			if ( row.Box.Rect.Height <= 0 ) { _nextThumb--; return; }
			var task = row.Reveal( rect );
			if ( task is null ) continue;
			if ( firstFree ) _firstLoad = task;
			else _secondLoad = task;
			break;
		}
	}

	public string IconFor( SuperuserPropAsset asset )
	{
		if ( asset.Icon != "" ) return asset.Icon;
		return _kind == "tools" ? "build" : _kind == "entities" ? "category" : "inventory_2";
	}

	bool Key( string key )
	{
		if ( _shown == 0 || (key != "down" && key != "up" && key != "enter" && key != "pad_enter") ) return false;
		if ( key == "down" || key == "up" ) Select( Math.Clamp( _selected + (key == "down" ? 1 : -1), 0, _shown - 1 ) );
		else
		{
			_field.Text = _rows[_selected].Asset.Title;
			_field.Blur();
		}
		return true;
	}

	public void Select( int index )
	{
		if ( index < 0 || index >= _shown ) return;
		if ( _selected >= 0 ) _rows[_selected].RemoveClass( "selected" );
		_selected = index;
		var row = _rows[index];
		row.AddClass( "selected" );
		_details.Show( row.Asset );
		if ( row.Picture is not null ) ShowPicture( row.Picture );
		else _nextThumb = 0;
		_lookupDue = _kind == "models" && row.Asset.Url == "" && row.Asset.IsModelId() ? RealTime.Now + 0.22f : 0f;
		if ( index > 0 ) _list.ScrollIntoView( row.Box.Rect );
		else _list.ScrollOffset = Vector2.Zero;
	}

	// A model already on the server list may never have appeared in this window's search results.
	async Task Lookup( SuperuserPropAsset asset )
	{
		var package = await Package.FetchAsync( asset.Key, true );
		if ( !IsValid || package is null || package.TypeName != "model" || _selected < 0 || _rows[_selected].Asset != asset ) return;
		var result = SuperuserPropAsset.From( package );
		if ( _blocks.Identity( result.Key ) != _blocks.Identity( asset.Key ) ) return;
		_search.Remember( result );
		_rows[_selected].Show( result );
		_details.Show( result );
		_lastScroll = -1;
	}

	public void ShowPicture( Texture texture ) => _details.ShowPicture( texture );

	void RefreshActions()
	{
		for ( int i = 0; i < _shown; i++ ) _rows[i].Refresh();
		_details.Refresh();
	}

	public string ActionFor( SuperuserPropAsset asset )
	{
		if ( _blocks.Stored( asset.Key ) != "" ) return "Unblock";
		return _blocks.Covered( asset.Key ) ? "Blocked by rule" : "Block";
	}

	public void Edit( SuperuserPropAsset asset )
	{
		if ( asset is null || Busy ) return;
		var stored = _blocks.Stored( asset.Key );
		if ( stored == "" && _blocks.Covered( asset.Key ) ) return;
		if ( stored == "" ) _search.Remember( asset );
		Send( stored == "" ? asset.Key : stored, stored == "" );
	}

	void Send( string entry, bool add )
	{
		if ( Busy || !IsValid ) return;
		var command = "set " + _key + " " + SuperuserMenuLines.Quote( entry ) + (add ? " --add" : " --remove");
		_request = SuperuserMenuSections.Change( this, command, "", "" );
		RefreshActions();
	}

	void Manual()
	{
		var hint = _kind == "tools" ? "Tool name, e.g. remover" : _kind == "models" ? "Model path, folder pattern or package ID" : "Entity path, file name or folder pattern";
		var modal = SuperuserModal.Open( this, "m", "Block by ID", hint );
		var field = modal.Body.AddChild( new SuperuserTextField() );
		field.AddClass( "superuser-field" );
		field.MaxLength = SuperuserSettingDefinition.ItemLimit( _key );
		field.Text = _text.Trim();
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action block = () =>
		{
			var entry = (field.Text ?? "").Trim();
			if ( entry == "" || entry.Contains( ',' ) || entry.Contains( ';' ) )
			{
				field.AddClass( "invalid" );
				field.Tooltip = "Enter one item at a time.";
				return;
			}
			modal.Close();
			Send( entry, true );
		};
		modal.AddAction( "Block", "destructive danger", block );
		field.Focus();
	}
}

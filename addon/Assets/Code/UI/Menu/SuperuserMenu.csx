/// <summary>
/// The admin menu on this machine (a client-only object with a <c>ScreenPanel</c>, made by <see cref="Ensure"/>):
/// watches the menu key (Insert unless changed: a tap toggles the menu, holding it peeks and closes on release),
/// Escape (one level back) and Ctrl+K (the palette) while the game has the keyboard, and steers the game while the
/// menu is open: the cursor shows, mouse look stops, WASD still moves (or nothing moves, with "Freeze movement while
/// open"). The frame is built in steps once this player is an admin (<see cref="SuperuserMenuData.IsAdmin"/>); for
/// anyone else nothing is built and the key does nothing.
/// </summary>
public sealed class SuperuserMenu : PanelComponent
{
	const string ObjectName = "Superuser Menu";
	const string FreezeKey = "menu/freeze";
	const string PeekKey = "menu/peek";
	// Held this long, the key peeks: the menu closes when it comes up
	const float PeekSeconds = 0.3f;
	// How often the key and the settings are read again (they change only in the menu's own settings)
	const float RereadSeconds = 0.5f;
	// How often the menu's callbacks are checked for a script reload
	const float ReloadCheckSeconds = 1f;
	// Sections not opened yet are built while the menu is closed: from this long into play, one every PrewarmSeconds
	const float PrewarmAfterSeconds = 15f;
	const float PrewarmSeconds = 0.25f;

	SuperuserMenuRoot _root;
	SuperuserMenuFeed _feed;
	bool _feedFound;
	string _key = SuperuserMenuKey.Default;
	bool _freeze;
	bool _peek = true;
	float _readAt = -100f;
	float _checkedAt;
	float _startedAt = -1f;
	float _prewarmedAt;
	bool _prewarmDone;
	bool _noFeedSaid;
	bool _held;
	// An Escape the game saw (when), backed out on the next frame unless a control kept it meanwhile
	bool _escapeWaiting;
	float _escapeSeenAt;
	bool _openedByPress;
	float _downAt;
	int _localeVersion = -1;
	/// <summary>Makes this machine's menu object when it has none and returns it (null in the editor's scene). Searches the scene: keep what it returns.</summary>
	public static GameObject Ensure( Scene scene )
	{
		if ( SuperuserHost.IsEditing( scene ) ) return null;
		foreach ( var menu in scene.GetAllComponents<SuperuserMenu>() )
			if ( menu.IsValid() ) return menu.GameObject;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 200;
		holder.Components.Create<SuperuserMenu>();
		return holder;
	}

	/// <summary>Opens the admin menu on <paramref name="scene"/> when this player has admin access; false otherwise.</summary>
	public static bool OpenIn( Scene scene )
	{
		if ( scene is null ) return false;
		foreach ( var menu in scene.GetAllComponents<SuperuserMenu>() )
			if ( menu.IsValid() ) return menu.OpenNow();
		return false;
	}

	/// <summary>Re-reads the saved menu key on <paramref name="scene"/> immediately after <c>/menu key</c> changes it.</summary>
	public static void RefreshKeyIn( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var menu in scene.GetAllComponents<SuperuserMenu>() )
			if ( menu.IsValid() ) menu.RefreshKey();
	}

	public bool OpenNow()
	{
		if ( !Data.IsAdmin() ) return false;
		if ( _root is null || !_root.IsValid() )
		{
			if ( Panel is null ) return false;
			MakeRoot();
		}
		_root.SetOpen( true );
		return true;
	}

	public void RefreshKey()
	{
		_key = SuperuserMenuKey.Key();
		_readAt = RealTime.Now;
	}

	/// <summary>The menu's root panel; null on machines without admin access.</summary>
	public SuperuserMenuRoot Root => _root;

	/// <summary>What the menu shows and asks, filled by the best loaded feed every frame (also for non-admins and before the frame is built). Never null.</summary>
	public SuperuserMenuData Data { get; private set; } = new SuperuserMenuData();

	/// <summary>Whether the menu is open.</summary>
	public bool IsOpen => _root is not null && _root.IsValid() && _root.IsOpen;

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.AddClass( "superuser-menu-screen" );
	}

	void MakeRoot()
	{
		_localeVersion = SuperuserLocale.Version();
		_root = Panel.AddChild( new SuperuserMenuRoot() );
		_root.Data = Data;
	}
	// After a script reload every callback in the old tree is stale: the menu is made again (what it remembers is kept
	// on disk, the data here), open again if it was
	void CheckReload( SuperuserMenuRoot root )
	{
		if ( RealTime.Now - _checkedAt < ReloadCheckSeconds ) return;
		_checkedAt = RealTime.Now;
		if ( root.CallbacksCurrent() ) return;
		var open = root.IsOpen;
		root.Delete( true );
		MakeRoot();
		_prewarmDone = false;
		Log.Info( "Superuser menu: made again after a script reload" );
		if ( open && Data.IsAdmin() ) _root.SetOpen( true );
	}

	void CheckLocale( SuperuserMenuRoot root )
	{
		if ( SuperuserLocale.Version() == _localeVersion ) return;
		var open = root.IsOpen;
		var current = root.Current;
		root.Delete( true );
		MakeRoot();
		_prewarmDone = false;
		if ( open && Data.IsAdmin() )
		{
			_root.SetOpen( true );
			if ( current != "" ) _root.Go( current, "" );
		}
	}

	protected override void OnUpdate()
	{
		Feed();
		if ( _startedAt < 0f ) _startedAt = RealTime.Now;
		var root = _root;
		// Only an admin's machine makes the menu at all; losing access takes it down (pinned windows too)
		if ( !Data.IsAdmin() )
		{
			if ( root is not null ) Drop( root );
			return;
		}
		if ( root is null || !root.IsValid() )
		{
			if ( Panel is null ) return;
			MakeRoot();
			root = _root;
		}
		CheckReload( root );
		root = _root;
		CheckLocale( root );
		root = _root;
		Reread();
		Keys( root );
		if ( !root.Built )
		{
			// A part each frame, so no frame takes the whole build (an open shows what is ready)
			root.Prepare();
			return;
		}
		root.Frame();
		Prewarm( root );
	}

	void Drop( SuperuserMenuRoot root )
	{
		if ( root.IsValid() )
		{
			root.SetOpen( false );
			root.Delete( true );
		}
		_root = null;
		_prewarmDone = false;
		Log.Info( "Superuser menu: no admin access here (any more); the menu is gone" );
	}

	// Sections not opened yet, one at a time while the menu is closed and play has settled
	void Prewarm( SuperuserMenuRoot root )
	{
		if ( _prewarmDone || root.IsOpen || RealTime.Now - _startedAt < PrewarmAfterSeconds ) return;
		if ( RealTime.Now - _prewarmedAt < PrewarmSeconds ) return;
		_prewarmedAt = RealTime.Now;
		_prewarmDone = !root.Prewarm();
	}

	// The best loaded feed fills the data (found once; a script reload makes this component's fields fresh anyway)
	void Feed()
	{
		if ( !_feedFound )
		{
			_feedFound = true;
			_feed = SuperuserMenuDiscovery.Feed();
		}
		var feed = _feed;
		if ( feed is null )
		{
			// No data, so nobody is an admin here and nothing is built; never made-up data
			if ( !_noFeedSaid ) Log.Info( "Superuser menu: no data feed is loaded; the menu stays closed." );
			_noFeedSaid = true;
			return;
		}
		try
		{
			feed.Update( Data );
		}
		catch ( System.Exception e )
		{
			_feed = null;
			Log.Error( "Superuser menu: the data feed failed and was stopped: " + e.Message );
		}
	}

	void Reread()
	{
		if ( RealTime.Now - _readAt < RereadSeconds ) return;
		_readAt = RealTime.Now;
		_key = SuperuserMenuKey.Key();
		_freeze = SuperuserUiMemory.GetFlag( FreezeKey, false );
		_peek = SuperuserUiMemory.GetFlag( PeekKey, true );
	}

	// The menu key, Escape and Ctrl+K, as the game sees them (a focused text field keeps its keys)
	void Keys( SuperuserMenuRoot root )
	{
		if ( Input.Keyboard.Pressed( _key ) ) KeyDown( root );
		if ( _held && !Input.Keyboard.Down( _key ) ) KeyUp( root );
		// The press seen last frame backs out one level now, unless a control kept it for itself (SuperuserEscape): the
		// focused control's escape event runs after the game tick, so only the next frame knows
		if ( _escapeWaiting )
		{
			_escapeWaiting = false;
			if ( SuperuserEscape.TakenAt() < _escapeSeenAt ) root.Back();
		}
		if ( !root.IsOpen ) return;
		// Escape while the game has the keyboard: taken from the game at once (no pause menu); the one place it is handled
		if ( Input.EscapePressed )
		{
			Input.EscapePressed = false;
			_escapeSeenAt = RealTime.Now;
			_escapeWaiting = true;
		}
		if ( Input.Keyboard.Pressed( "k" ) && (Input.Keyboard.Down( "ctrl" ) || Input.Keyboard.Down( "lctrl" ) || Input.Keyboard.Down( "rctrl" )) )
			root.TogglePalette();
	}

	void KeyDown( SuperuserMenuRoot root )
	{
		_held = true;
		_downAt = RealTime.Now;
		if ( root.IsOpen )
		{
			_openedByPress = false;
			root.SetOpen( false );
			return;
		}
		// Asked on each press: only an admin ever gets the frame built
		if ( !root.Data.IsAdmin() ) return;
		_openedByPress = true;
		root.SetOpen( true );
	}

	// A held key peeked: the menu closes as the key comes up; a tap leaves it open
	void KeyUp( SuperuserMenuRoot root )
	{
		_held = false;
		var peeked = _openedByPress && RealTime.Now - _downAt >= PeekSeconds;
		_openedByPress = false;
		if ( peeked && _peek && root.IsOpen ) root.SetOpen( false );
	}

	/// <summary>
	/// While open: no mouse look (the cursor is the menu's), and no movement when the admin froze it. Called at the start
	/// of each scene tick (<see cref="SuperuserMenuBoot"/>), before the player's controller reads the input.
	/// </summary>
	public void Steer()
	{
		if ( !IsOpen ) return;
		Input.AnalogLook = Angles.Zero;
		if ( !_freeze ) return;
		Input.AnalogMove = Vector3.Zero;
		Input.Clear( "jump" );
		Input.Clear( "duck" );
		Input.Clear( "run" );
	}
}

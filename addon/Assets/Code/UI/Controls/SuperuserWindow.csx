/// <summary>
/// The admin UI's floating window (the main menu and every popped-out section share it): a 32px title bar to drag it
/// by (its title in mono capitals, a chip, a slot for tools, then Pin, Minimise, Maximise/Restore and Close at its
/// right end), an optional strip under it (tabs left, search right), a padded body its owner fills and an optional
/// footer (actions at the right, the primary last). Resizable windows size by their edges and corners; a double-click
/// on the title bar maximises or restores. Minimised, it folds to its title bar where it stands: a click on the bar
/// (or the Minimise icon again) opens it. Where it stands, its size and its state (pinned too) are
/// <see cref="SuperuserWindowFrame"/>, kept on this machine in its JSON file (<c>FileSystem.Data</c>), saved when a
/// drag ends and on every state change, loaded when it is made, and fitted to the screen whenever the screen changes.
/// A press anywhere on it brings it to the front of its parent. Put it in a parent that covers the screen.
/// Pinned: the host calls <see cref="SetMenuOpen"/>; while the menu is closed a pinned window stays on screen and
/// ignores the mouse (class <c>passive</c>), an unpinned one leaves the panel tree until the menu opens (the owner
/// keeps it; its parent is remembered). It opens with a 150ms fade and 6px rise.
/// </summary>
public sealed class SuperuserWindow : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Controls/SuperuserWindow.scss";
	// The title bar's height with the window's two 1px borders (SuperuserWindow.scss $bar-h): a minimised window's height
	const float MinimisedHeight = 34f;

	SuperuserWindowFrame _frame;
	string _path;
	Sandbox.UI.Panel _bar;
	Sandbox.UI.Label _title;
	// A chip after the title (a state in a word), hidden while it has no words
	Sandbox.UI.Label _chip;
	SuperuserIconButton _pin;
	SuperuserIconButton _minimise;
	SuperuserIconButton _maximise;
	SuperuserIconButton _close;
	System.Action _closeAction;
	float _leastWidth;
	float _leastHeight;
	float _startWidth;
	float _startHeight;
	bool _resizable;
	bool _menuOpen = true;
	// The parent it left while the menu is closed (unpinned); null while it is in the tree
	Sandbox.UI.Panel _home;
	// The screen in the UI's units, as last fitted
	float _screenWidth;
	float _screenHeight;
	// Whether it was placed once on this screen (its remembered place restored, or centred)
	bool _restored;
	// The strip and footer as last shown (shown once they hold something)
	bool _stripShown;
	bool _footerShown;

	/// <summary>The title bar's right side, before the window's own icons: a few tools.</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <summary>The row under the title bar for tabs (left) and a search field (its last child, pushed right); hidden while empty.</summary>
	public Sandbox.UI.Panel Strip { get; private set; }

	/// <summary>What the window holds: a column filling the window, 12px inside its edges (class <c>flush</c>: none).</summary>
	public Sandbox.UI.Panel Body { get; private set; }

	/// <summary>The row along the bottom for the window's actions, at its right (the primary one last); hidden while empty.</summary>
	public Sandbox.UI.Panel Footer { get; private set; }

	/// <summary>Where it stands and how big it is, in the UI's units.</summary>
	public SuperuserWindowFrame Frame => _frame;

	/// <summary>Whether a grip is being dragged.</summary>
	public bool Dragging { get; private set; }

	/// <summary>Told the new state when the Pin icon is pressed (the host may show or hide pinned windows).</summary>
	public System.Action<bool> PinChanged { get; set; }

	/// <param name="title">Its title (shown in capitals).</param>
	/// <param name="path">Its place's file under <c>FileSystem.Data</c>, e.g. <c>superuser/windows/players.json</c>.</param>
	/// <param name="leastWidth">The least it can be sized to (UI units); with <paramref name="leastHeight"/>.</param>
	/// <param name="startWidth">Its size the first time (UI units), kept for good when it isn't <paramref name="resizable"/>.</param>
	public SuperuserWindow( string title, string path, float leastWidth, float leastHeight, float startWidth, float startHeight, bool resizable )
	{
		_path = path;
		_leastWidth = leastWidth;
		_leastHeight = leastHeight;
		_startWidth = startWidth;
		_startHeight = startHeight;
		_resizable = resizable;
		StyleSheet.Load( StyleSheetPath );
		AddClass( "superuser-window" );
		// Unseen and out of the mouse's way until it has a place (the frame after its parent is laid out)
		AddClass( "placing" );
		SetClass( "resizable", resizable );
		_frame = Load();
		BuildTitleBar( title );
		Strip = AddChild<Sandbox.UI.Panel>( "window-strip empty" );
		Body = AddChild<Sandbox.UI.Panel>( "window-body" );
		Footer = AddChild<Sandbox.UI.Panel>( "window-footer empty" );
		if ( resizable ) AddGrips();
		ShowPin();
	}

	// The title bar: the grip under it moves the window; what is on it stays clickable
	void BuildTitleBar( string title )
	{
		_bar = AddChild<Sandbox.UI.Panel>( "window-title" );
		_bar.AddChild( new SuperuserWindowGrip( this, 0, 0 ) );
		_title = _bar.AddChild( new Sandbox.UI.Label( title ) );
		_title.AddClass( "window-name" );
		_chip = _bar.AddChild( new Sandbox.UI.Label( "" ) );
		_chip.AddClass( "window-chip" );
		_bar.AddChild<Sandbox.UI.Panel>( "window-spacer" );
		Tools = _bar.AddChild<Sandbox.UI.Panel>( "window-tools" );
		var controls = _bar.AddChild<Sandbox.UI.Panel>( "window-controls" );
		System.Action pin = TogglePinned;
		_pin = controls.AddChild( new SuperuserIconButton( "window-pin", SuperuserLocale.Text( "Pin" ), "", pin ) );
		_pin.AddClass( "window-pin-button" );
		System.Action minimise = ToggleMinimised;
		_minimise = controls.AddChild( new SuperuserIconButton( "window-minimize", SuperuserLocale.Text( "Minimise" ), "", minimise ) );
		System.Action maximise = ToggleMaximised;
		_maximise = controls.AddChild( new SuperuserIconButton( "window-maximize", SuperuserLocale.Text( "Maximise" ), "", maximise ) );
		_maximise.SetClass( "hidden", !_resizable );
		System.Action close = Close;
		_close = controls.AddChild( new SuperuserIconButton( "close", SuperuserLocale.Text( "Close" ), "Esc", close ) );
		_close.AddClass( "window-close" );
		_close.AddClass( "hidden" );
	}

	void AddGrips()
	{
		AddChild( new SuperuserWindowGrip( this, -1, 0 ) );
		AddChild( new SuperuserWindowGrip( this, 1, 0 ) );
		AddChild( new SuperuserWindowGrip( this, 0, -1 ) );
		AddChild( new SuperuserWindowGrip( this, 0, 1 ) );
		AddChild( new SuperuserWindowGrip( this, -1, -1 ) );
		AddChild( new SuperuserWindowGrip( this, 1, -1 ) );
		AddChild( new SuperuserWindowGrip( this, -1, 1 ) );
		AddChild( new SuperuserWindowGrip( this, 1, 1 ) );
	}

	/// <summary>Shows the standard close icon (the title bar's last) and has it do <paramref name="close"/> (its owner's Escape does the same).</summary>
	public void AddClose( System.Action close )
	{
		_closeAction = close;
		_close.SetClass( "hidden", close is null );
	}

	// The close icon: its owner's close
	void Close()
	{
		var close = _closeAction;
		if ( close is not null ) close();
	}

	/// <summary>Its title.</summary>
	public string Title
	{
		get => _title.Text;
		set => _title.Text = value;
	}

	/// <summary>
	/// The chip after the title: <paramref name="words"/> in mono capitals ("" hides it), amber when
	/// <paramref name="warn"/> (never colour alone: the words say it), <paramref name="tip"/> on hover.
	/// </summary>
	public void SetChip( string words, bool warn, string tip )
	{
		_chip.Text = words ?? "";
		_chip.SetClass( "shown", !string.IsNullOrEmpty( words ) );
		_chip.SetClass( "warn", warn );
		_chip.Tooltip = tip ?? "";
	}

	/// <summary>Whether it stays on screen while the menu is closed.</summary>
	public bool IsPinned => _frame.Pinned;

	/// <summary>Pins it (or not), as the Pin icon does; kept.</summary>
	public void SetPinned( bool pinned )
	{
		if ( _frame.Pinned == pinned ) return;
		_frame.Pinned = pinned;
		ShowPin();
		Save();
	}

	void TogglePinned()
	{
		SetPinned( !_frame.Pinned );
		var changed = PinChanged;
		if ( changed is not null ) changed( _frame.Pinned );
	}

	/// <summary>
	/// The menu opened or closed (its host tells every window): open, the window is itself; closed, a pinned window
	/// stays on screen and ignores the mouse, an unpinned one leaves the panel tree (it costs nothing per frame, keeps
	/// everything it holds) and comes back to the same parent, in front, when the menu opens.
	/// </summary>
	public void SetMenuOpen( bool open )
	{
		_menuOpen = open;
		ShowPin();
	}

	void ShowPin()
	{
		var pinned = _frame.Pinned;
		_pin.Active = pinned;
		_pin.Rename( pinned ? SuperuserLocale.Text( "Unpin" ) : SuperuserLocale.Text( "Pin: keep it on screen while the menu is closed" ) );
		SetClass( "pinned", pinned );
		SetClass( "passive", !_menuOpen && pinned );
		Place( _menuOpen || pinned );
		if ( _restored ) UseFrame();
	}

	// Out of the tree while it isn't shown (display:none would still cost each of its panels every frame), back in when
	// it is; its parent is kept meanwhile
	void Place( bool shown )
	{
		var parent = Parent;
		if ( !shown && parent is not null )
		{
			_home = parent;
			Parent = null;
			return;
		}
		var home = _home;
		if ( !shown || home is null || parent is not null ) return;
		_home = null;
		if ( !home.IsValid() ) return;
		home.AddChild( this );
		// Back in the tree the engine doesn't replay the opening animation by itself
		SuperuserMotion.Reopen( this );
	}

	public override void Tick()
	{
		base.Tick();
		FitToScreen();
		var strip = Strip.HasChildren;
		if ( strip != _stripShown )
		{
			_stripShown = strip;
			Strip.SetClass( "empty", !strip );
		}
		var footer = Footer.HasChildren;
		if ( footer != _footerShown )
		{
			_footerShown = footer;
			Footer.SetClass( "empty", !footer );
		}
	}

	// A press anywhere on it: it comes in front of the other windows of its parent (the last child draws on top)
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		var parent = Parent;
		if ( parent is not null ) parent.SetChildIndex( this, parent.ChildrenCount - 1 );
	}

	/// <summary>Whether it is maximised.</summary>
	public bool IsMaximised => _frame.Maximised;

	/// <summary>Whether it is folded to its title bar.</summary>
	public bool IsMinimised => _frame.Minimised;

	/// <summary>Maximised, or back to where it was (the Maximise icon, a double-click on the title bar); kept. Only a resizable window maximises.</summary>
	public void ToggleMaximised()
	{
		_frame.ToggleMaximised();
		UseFrame();
		Save();
	}

	/// <summary>Folded to its title bar where it stands, or open again (the Minimise icon, a click on a folded title bar); kept.</summary>
	public void ToggleMinimised()
	{
		_frame.ToggleMinimised();
		UseFrame();
		Save();
	}

	/// <summary>Moves its top-left corner to (<paramref name="left"/>, <paramref name="top"/>) in UI units, held whole on screen; kept.</summary>
	public void MoveTo( float left, float top )
	{
		_frame.Grab();
		_frame.MoveBy( left - _frame.Left, top - _frame.Top, _screenWidth, _screenHeight );
		UseFrame();
		Save();
	}

	/// <summary>Sizes it from its bottom-right corner to <paramref name="width"/> × <paramref name="height"/> UI units (held to its least size and the screen); kept.</summary>
	public void SizeTo( float width, float height )
	{
		_frame.Grab();
		_frame.SizeBy( width - _frame.Width, height - _frame.Height, 1, 1, _screenWidth, _screenHeight );
		UseFrame();
		Save();
	}

	/// <summary>A grip's drag starts (<see cref="SuperuserWindowGrip"/>).</summary>
	public void GripStarted()
	{
		_frame.Grab();
		Dragging = true;
		AddClass( "dragging" );
	}

	/// <summary>A grip was dragged (<paramref name="dx"/>, <paramref name="dy"/>) UI units since it started: the title bar moves the window, an edge or corner sizes it.</summary>
	public void GripMoved( int sideways, int upwards, float dx, float dy )
	{
		if ( sideways == 0 && upwards == 0 ) _frame.MoveBy( dx, dy, _screenWidth, _screenHeight );
		else _frame.SizeBy( dx, dy, sideways, upwards, _screenWidth, _screenHeight );
		UseFrame();
	}

	/// <summary>A grip's drag ended: the place is kept.</summary>
	public void GripEnded()
	{
		Dragging = false;
		RemoveClass( "dragging" );
		Save();
	}

	// The screen in the UI's units (the parent covers it); a change (another resolution) fits the window again. Nothing
	// until the parent is laid out: a window is built before it joins the screen, so its own scale is still 1 and the
	// screen's pixels would be taken for UI units. The parent's scale is the one its Style pixels are read in.
	void FitToScreen()
	{
		var parent = Parent;
		if ( parent is null ) return;
		var size = parent.Box.Rect.Size;
		if ( size.x <= 0f || size.y <= 0f ) return;
		var scale = MathF.Max( parent.ScaleToScreen, 0.01f );
		var width = size.x / scale;
		var height = size.y / scale;
		if ( width == _screenWidth && height == _screenHeight ) return;
		_screenWidth = width;
		_screenHeight = height;
		// The first fit opens it where it was left if that is whole on this screen, else centred; later ones hold it
		if ( _restored ) _frame.Fit( width, height );
		else _frame.Restore( width, height );
		_restored = true;
		UseFrame();
	}

	// The frame on screen: its place and size, the screen when maximised, its title bar when minimised; the icons say
	// what they do now. Only style values that changed are set again (the window has no transitions on its place)
	void UseFrame()
	{
		var maximised = _frame.Maximised;
		var minimised = _frame.Minimised;
		SetClass( "maximised", maximised );
		SetClass( "minimised", minimised );
		RemoveClass( "placing" );
		Style.Left = Sandbox.UI.Length.Pixels( maximised ? 0f : _frame.Left );
		Style.Top = Sandbox.UI.Length.Pixels( maximised ? 0f : _frame.Top );
		Style.Width = Sandbox.UI.Length.Pixels( maximised ? _screenWidth : _frame.Width );
		// Pinned while playing, it is only as tall as what it shows (light by design), never taller than its frame
		var compact = !_menuOpen && _frame.Pinned && !maximised && !minimised;
		Style.Height = compact ? null : Sandbox.UI.Length.Pixels( maximised ? _screenHeight : minimised ? MinimisedHeight : _frame.Height );
		Style.MaxHeight = compact ? Sandbox.UI.Length.Pixels( _frame.Height ) : null;
		_minimise.SetIcon( minimised ? "window-restore" : "window-minimize" );
		_minimise.Rename( minimised ? SuperuserLocale.Text( "Open" ) : SuperuserLocale.Text( "Minimise" ) );
		_maximise.SetIcon( maximised ? "window-restore" : "window-maximize" );
		_maximise.Rename( maximised ? SuperuserLocale.Text( "Restore" ) : SuperuserLocale.Text( "Maximise" ) );
	}

	SuperuserWindowFrame Load()
	{
		SuperuserWindowFrame frame = null;
		try
		{
			if ( FileSystem.Data.FileExists( _path ) ) frame = Json.Deserialize<SuperuserWindowFrame>( FileSystem.Data.ReadAllText( _path ) );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Superuser: couldn't read window place " + _path + ": " + e.Message );
		}
		if ( frame is null ) frame = new SuperuserWindowFrame();
		frame.Setup( _leastWidth, _leastHeight, _startWidth, _startHeight, _resizable );
		return frame;
	}

	void Save()
	{
		try
		{
			var folder = _path.LastIndexOf( '/' );
			if ( folder > 0 ) FileSystem.Data.CreateDirectory( _path.Substring( 0, folder ) );
			FileSystem.Data.WriteAllText( _path, Json.Serialize( _frame ) );
		}
		catch ( System.Exception e )
		{
			Log.Warning( "Superuser: couldn't write window place " + _path + ": " + e.Message );
		}
	}
}

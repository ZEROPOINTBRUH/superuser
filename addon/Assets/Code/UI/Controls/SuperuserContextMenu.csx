/// <summary>
/// A right-click menu: rows of actions, each an optional icon on the left (a fixed column, so labels line up) and its
/// name (the /command it runs only in its tooltip), headings, separators and submenus (a chevron; they open beside
/// their row on hover, click or Right, on the other side of the menu when there is no room). Picking an action closes
/// the whole menu, then runs it;
/// a disabled one is dimmed and says why in its tooltip; one with the delete or ban icon is destructive and shows red. The
/// same menu serves rows and players picked in the world.
/// - <see cref="OpenAt"/> opens it at the cursor in its own layer, kept on screen (a press outside or Escape closes).
///   It has the keyboard while open (Up, Down, Enter, Right into a submenu, Left out of it) and gives it back to
///   whatever had it when it closes.
/// </summary>
public sealed class SuperuserContextMenu : Sandbox.UI.Panel
{
	SuperuserPopover _popover;
	SuperuserContextMenu _submenu;
	// Which submenu is open, by number: script objects can't be compared (==, Equals) at run time
	int _submenuId;
	int _nextSubmenuId;
	Sandbox.UI.Panel _submenuRow;
	// Had the keyboard before the menu opened: it gets it back when the menu closes
	Sandbox.UI.Panel _focused;

	// The rows in order and what Enter does on each (null on a disabled row); the row the keys are on
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<System.Action> _runs = new List<System.Action>();
	int _highlight = -1;

	/// <summary>Told when an action runs, before it runs (the menu that opened a submenu closes too).</summary>
	public System.Action Picked { get; set; }

	public SuperuserContextMenu()
	{
		AddClass( "superuser-context" );
	}

	/// <summary>Opens an empty menu at <paramref name="screenPoint"/> (screen pixels) over the menu <paramref name="anyPanel"/> is in.</summary>
	public static SuperuserContextMenu OpenAt( Sandbox.UI.Panel anyPanel, Vector2 screenPoint )
	{
		var focused = FocusedUnder( anyPanel.FindRootPanel() );
		var popover = SuperuserPopover.At( anyPanel, screenPoint );
		var menu = Fill( popover );
		menu._focused = focused;
		System.Action closed = menu.Gone;
		popover.Layer.Closed = closed;
		return menu;
	}

	// A context menu in a new popover, with the keyboard
	static SuperuserContextMenu Fill( SuperuserPopover popover )
	{
		popover.AddClass( "context-popover" );
		popover.Layer.AddClass( "context-layer" );
		var menu = popover.AddChild( new SuperuserContextMenu() );
		menu._popover = popover;
		System.Func<string, bool> keys = menu.Key;
		popover.Keys = keys;
		popover.AcceptsFocus = true;
		popover.Focus();
		return menu;
	}

	// The panel that has the keyboard, if any (searched once, as the menu opens; the deepest one that takes it)
	static Sandbox.UI.Panel FocusedUnder( Sandbox.UI.Panel root )
	{
		if ( root is null ) return null;
		Sandbox.UI.Panel found = null;
		foreach ( var panel in root.Descendants )
		{
			if ( panel.AcceptsFocus && panel.HasFocus ) found = panel;
		}
		return found;
	}

	/// <summary>
	/// Adds an action with an icon ("" for none), the /command it runs ("" for none; shown only in the row's tooltip)
	/// and, when disabled, why (it shows dimmed and can't be picked). One with the delete or ban icon is destructive and
	/// shows red.
	/// </summary>
	public Sandbox.UI.Panel Add( string icon, string label, string command, bool enabled, string reason, System.Action action )
	{
		return Item( icon, label, command, enabled, reason, action );
	}

	Sandbox.UI.Panel Item( string icon, string label, string command, bool enabled, string reason, System.Action action )
	{
		System.Action run = () =>
		{
			Finish();
			if ( action is not null ) action();
		};
		var row = Row( icon, label, enabled ? run : null );
		row.SetClass( "disabled", !enabled );
		row.SetClass( "destructive", icon == "delete" || icon == "ban" );
		var why = !enabled && reason != "" ? reason : "";
		var tip = why != "" && command != "" ? why + "\n" + command : why + command;
		if ( tip != "" )
		{
			row.Tooltip = tip;
			row.TooltipClass = "superuser-tooltip";
		}

		System.Action click = () => { if ( enabled ) run(); };
		row.AddEventListener( "onclick", click );
		return row;
	}

	/// <summary>Adds a row that opens a submenu beside it; <paramref name="fill"/> adds its actions when it opens.</summary>
	public void AddSubmenu( string icon, string label, System.Action<SuperuserContextMenu> fill )
	{
		Sandbox.UI.Panel row = null;
		System.Action keyed = () => OpenSubmenu( row, fill, true );
		row = Row( icon, label, keyed );
		row.AddClass( "has-submenu" );
		SuperuserIcons.Add( row, "chevron-right" ).AddClass( "submenu-mark" );
		System.Action open = () => OpenSubmenu( row, fill, false );
		row.AddEventListener( "onclick", open );
		row.AddEventListener( "onmouseover", open );
	}

	/// <summary>A small caption in mono capitals over the rows after it.</summary>
	public void AddHeading( string text )
	{
		AddChild( new Sandbox.UI.Label( text ) ).AddClass( "context-heading" );
	}

	/// <summary>A heading naming a player: their avatar and name over the rows after it (a menu about that player).</summary>
	public void AddPlayerHeading( string steamId, string name )
	{
		var heading = AddChild<Sandbox.UI.Panel>( "context-player" );
		heading.AddChild( new SuperuserAvatar() ).Show( steamId );
		heading.AddChild( new Sandbox.UI.Label( string.IsNullOrEmpty( name ) ? steamId ?? "" : name ) ).AddClass( "player-name" );
	}

	public void AddSeparator()
	{
		AddChild<Sandbox.UI.Panel>( "context-separator" );
	}

	Sandbox.UI.Panel Row( string icon, string label, System.Action run )
	{
		var row = AddChild<Sandbox.UI.Panel>( "item" );
		var mark = row.AddChild<Sandbox.UI.Panel>( "item-icon-slot" );
		if ( icon != "" )
		{
			SuperuserIcons.Add( mark, icon );
			AddClass( "with-icons" );
		}
		row.AddChild( new Sandbox.UI.Label( label ) ).AddClass( "item-label" );
		_rows.Add( row );
		_runs.Add( run );
		// Moving onto another row closes an open submenu; the keys go on from the row under the mouse
		System.Action hover = () =>
		{
			if ( _submenuRow is not null && !_submenuRow.HasHovered ) CloseSubmenu();
			_highlight = _rows.IndexOf( row );
			Mark( false );
		};
		row.AddEventListener( "onmouseover", hover );
		return row;
	}

	// Up and Down step over the rows that can be picked (round the ends), Enter picks, Right opens a submenu (and
	// Enter on its row), Left closes this submenu; true when it used the key
	bool Key( string button )
	{
		if ( _popover is null || !_popover.IsOpen ) return false;
		if ( button == "down" || button == "up" )
		{
			Step( button == "down" ? 1 : -1 );
			return true;
		}
		var enter = button == "enter" || button == "return" || button == "keypadenter";
		var into = button == "right" && _highlight >= 0 && _highlight < _rows.Count && _rows[_highlight].HasClass( "has-submenu" );
		if ( enter || into )
		{
			if ( _highlight >= 0 && _highlight < _runs.Count && _runs[_highlight] is not null ) _runs[_highlight]();
			return true;
		}
		if ( button == "left" && Picked is not null )
		{
			Close();
			return true;
		}
		return false;
	}

	void Step( int direction )
	{
		for ( int step = 1; step <= _rows.Count; step++ )
		{
			var i = ((_highlight < 0 && direction < 0 ? 0 : _highlight) + step * direction + _rows.Count * 2) % _rows.Count;
			if ( _runs[i] is null ) continue;
			_highlight = i;
			Mark( true );
			return;
		}
	}

	// The row the keys are on shows as hovered; the mouse clears it
	void Mark( bool keyed )
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "highlight", keyed && i == _highlight );
	}

	void OpenSubmenu( Sandbox.UI.Panel row, System.Action<SuperuserContextMenu> fill, bool keyed )
	{
		var open = _submenu is not null && _submenu.IsValid() && _submenuRow == row;
		if ( open && (keyed || row.HasHovered) )
		{
			if ( keyed ) _submenu.TakeKeys();
			return;
		}
		CloseSubmenu();

		// Beside the row, its first row level with it; without room on the right, on the menu's left
		var rect = row.Box.Rect;
		var frame = _popover is not null ? _popover.Box.Rect : Box.Rect;
		var popover = SuperuserPopover.At( this, new Vector2( frame.Right + 2f, rect.Top - 5f ) );
		popover.FlipX = frame.Left - 2f;
		popover.Layer.AddClass( "submenu-layer" );
		var submenu = Fill( popover );
		System.Action picked = Finish;
		submenu.Picked = picked;
		fill( submenu );
		_nextSubmenuId++;
		var id = _nextSubmenuId;
		_submenu = submenu;
		_submenuId = id;
		_submenuRow = row;
		row.AddClass( "open" );
		System.Action closed = () => SubmenuGone( submenu, id );
		popover.Layer.Closed = closed;
		if ( keyed ) submenu.TakeKeys();
		else if ( _popover is not null ) _popover.Focus();
	}

	// Opened from the keys: the submenu has them, on its first row that can be picked
	void TakeKeys()
	{
		if ( _popover is not null ) _popover.Focus();
		_highlight = -1;
		Step( 1 );
	}

	// A submenu closed (Escape, Left, a press outside, or this menu closing it): the keys come back here
	void SubmenuGone( SuperuserContextMenu submenu, int id )
	{
		submenu.CloseSubmenu();
		if ( _submenu is null || _submenuId != id ) return;
		_submenu = null;
		if ( _submenuRow is not null && _submenuRow.IsValid() ) _submenuRow.RemoveClass( "open" );
		_submenuRow = null;
		if ( _popover is not null && _popover.IsOpen ) _popover.Focus();
	}

	void CloseSubmenu()
	{
		if ( _submenu is not null && _submenu.IsValid() ) _submenu.Close();
		_submenu = null;
		if ( _submenuRow is not null && _submenuRow.IsValid() ) _submenuRow.RemoveClass( "open" );
		_submenuRow = null;
	}

	// The menu's layer closed: its submenu goes, and the keyboard goes back to whatever had it (an action that runs
	// next may take it)
	void Gone()
	{
		CloseSubmenu();
		if ( _focused is not null && _focused.IsValid() ) _focused.Focus();
	}

	/// <summary>Closes it (and any submenu) without running anything.</summary>
	public void Close()
	{
		CloseSubmenu();
		if ( _popover is not null ) _popover.Close();
		else Delete( true );
	}

	// An action was picked: the whole menu goes
	void Finish()
	{
		var picked = Picked;
		Close();
		if ( picked is not null ) picked();
	}
}

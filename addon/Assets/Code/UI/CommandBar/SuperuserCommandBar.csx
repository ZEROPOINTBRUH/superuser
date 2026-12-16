/// <summary>
/// The command bar on this machine (a client-only object with its own <c>ScreenPanel</c>, made by <see cref="Ensure"/>):
/// its key (/ unless changed, <see cref="SuperuserCommandBarKey"/>) opens a one-line bar to type a command into, for
/// every player (the host sends each player only the commands they may run, <c>/claim</c> included). Enter sends the
/// line to the host through the menu's data (<see cref="SuperuserMenu.Data"/>) and closes the bar; a quiet status line
/// shows the host's answer. While it is open the mouse is the bar's and mouse look stops; the keyboard is the field's.
/// Closed, the bar is out of the panel tree (nothing costs a frame but the key check). <see cref="Open"/> lets other UI
/// (a chat box module) open it with a line started.
/// </summary>
public sealed class SuperuserCommandBar : PanelComponent
{
	const string ObjectName = "Superuser Command Bar";
	// How often the key is read again (it changes only in the menu)
	const float RereadSeconds = 0.5f;
	// How often a missing menu object is looked for
	const float FindSeconds = 1f;
	const int MostPending = 16;
	// How often a closed bar checks that its panel's callbacks outlived a script reload
	const float ReloadCheckSeconds = 1f;
	const string ReduceMotionKey = "menu/reduce-motion";

	SuperuserCommandBarPanel _bar;
	SuperuserModal _directory;
	SuperuserTooltip _tooltip;
	SuperuserMenu _menu;
	List<int> _pending = new List<int>();
	string _key = SuperuserCommandBarKey.Default;
	float _readAt = -100f;
	float _foundAt = -100f;
	float _checkedAt = -100f;
	int _version = -1;
	bool _open;
	bool _closing;

	/// <summary>Makes this machine's command bar object when it has none and returns it (null in the editor's scene). Searches the scene: keep what it returns.</summary>
	public static GameObject Ensure( Scene scene )
	{
		if ( SuperuserHost.IsEditing( scene ) ) return null;
		foreach ( var bar in scene.GetAllComponents<SuperuserCommandBar>() )
			if ( bar.IsValid() ) return bar.GameObject;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 210;
		holder.Components.Create<SuperuserCommandBar>();
		return holder;
	}

	/// <summary>Opens the bar on <paramref name="scene"/> with <paramref name="text"/> typed ("" for none); false when there is no bar or no menu data yet.</summary>
	public static bool Open( Scene scene, string text )
	{
		if ( scene is null ) return false;
		foreach ( var bar in scene.GetAllComponents<SuperuserCommandBar>() )
			if ( bar.IsValid() ) return bar.OpenBar( text );
		return false;
	}

	/// <summary>Closes the bar on <paramref name="scene"/> if it is open, its line not run (the menu opening under it).</summary>
	public static void CloseIn( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var bar in scene.GetAllComponents<SuperuserCommandBar>() )
			if ( bar.IsValid() ) bar.CloseBar();
	}

	/// <summary>Closes the bar if it is open, its line not run.</summary>
	public void CloseBar()
	{
		if ( _tooltip is not null ) _tooltip.Clear();
		if ( _open && _bar is not null ) _bar.Close();
		if ( _directory is not null && _directory.IsValid() ) _directory.Close();
	}

	/// <summary>Whether the bar is open.</summary>
	public bool IsOpen => _open || (_directory is not null && _directory.IsValid() && !_directory.Layer.IsClosing);

	// Its stylesheet is SuperuserCommandBar.csx.scss beside it, which the engine loads for the component's panel
	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		Panel.AddClass( "superuser-command-bar-screen" );
		_tooltip = SuperuserUiRoot.Prepare( Panel );
		_bar = new SuperuserCommandBarPanel();
	}

	protected override void OnUpdate()
	{
		if ( _bar is null ) return;
		if ( RealTime.Now - _readAt >= RereadSeconds )
		{
			_readAt = RealTime.Now;
			_key = SuperuserCommandBarKey.Key();
		}
		if ( _directory is not null )
		{
			if ( !_directory.IsValid() || _directory.Layer.IsClosing ) _directory = null;
			else
			{
				Input.AnalogLook = Angles.Zero;
				if ( Input.EscapePressed || Input.Keyboard.Pressed( "escape" ) )
				{
					SuperuserEscape.Take();
					_directory.Close();
				}
				Input.EscapePressed = false;
				_tooltip.Follow();
				return;
			}
		}
		if ( !_open ) CheckReload();
		if ( !_open && Input.Keyboard.Pressed( _key ) ) OpenBar( "" );
		if ( _open ) Frame();
		else if ( _closing )
		{
			// The Escape that closed the bar doesn't open the game's menu on its way out
			_closing = false;
			Input.EscapePressed = false;
		}
		if ( _pending.Count > 0 ) Answers();
	}

	// After a script reload the closed bar's callbacks are stale: it gets a new panel (nothing in it outlives a close)
	void CheckReload()
	{
		if ( RealTime.Now - _checkedAt < ReloadCheckSeconds ) return;
		_checkedAt = RealTime.Now;
		if ( _bar.CallbacksCurrent() ) return;
		_bar.Delete( true );
		_bar = new SuperuserCommandBarPanel();
		Log.Info( "Superuser command bar: made again after a script reload" );
	}

	bool OpenBar( string text )
	{
		var data = Data();
		if ( data is null || _bar is null ) return false;
		if ( _directory is not null && _directory.IsValid() ) _directory.Close();
		_directory = null;
		_bar.Data = data;
		if ( !_open )
		{
			_open = true;
			Panel.SetClass( "reduce-motion", SuperuserUiMemory.GetFlag( ReduceMotionKey, false ) );
			Panel.SetClass( "locale-cjk", SuperuserLocale.NeedsCjkFont() );
			_bar.Parent = Panel;
			Panel.SetClass( "open", true );
		}
		_bar.Begin( text );
		return true;
	}

	// While open: the mouse is the bar's (no look), its tooltip follows; a line asked for runs as the bar closes
	void Frame()
	{
		Input.AnalogLook = Angles.Zero;
		Input.EscapePressed = false;
		_tooltip.Follow();
		if ( !_bar.Done ) return;
		var line = _bar.Line;
		_open = false;
		_closing = true;
		_tooltip.Clear();
		_bar.Release();
		_bar.Parent = null;
		Panel.SetClass( "open", false );
		if ( line != "" ) Run( line );
	}

	void Run( string line )
	{
		var data = Data();
		if ( SuperuserMenuCommand.TryRun( line, data, Panel ) ) return;
		if ( SuperuserLocale.IsEnabled() && SuperuserLocalizationCommand.TryRun( line, data, Panel ) ) return;
		var request = data is null ? 0 : data.Run( line );
		if ( request == 0 )
		{
			SuperuserToasts.Show( Panel, "Couldn't send /" + line + ": it is too long or empty.", "error", "", null );
			return;
		}
		if ( _pending.Count >= MostPending ) _pending.RemoveAt( 0 );
		_pending.Add( request );
		_version = -1;
	}

	// Answers that came: show the host's words in the quiet status strip
	void Answers()
	{
		var data = Data();
		if ( data is null ) return;
		var version = data.Version();
		if ( version == _version ) return;
		_version = version;
		for ( int i = _pending.Count - 1; i >= 0; i-- )
		{
			var request = _pending[i];
			var result = data.Result( request );
			if ( result is not null && result.State == "pending" ) continue;
			_pending.RemoveAt( i );
			if ( result is null ) continue;
			Answered( result );
		}
	}

	void Answered( SuperuserMenuResult result )
	{
		var ok = result.State == "ok";
		if ( ok && !_open && _directory is null )
		{
			_directory = SuperuserCommandBrowser.Show( Panel, Data(), result );
			if ( _directory is not null ) return;
		}
		var text = result.Text != "" ? result.Text : ok ? SuperuserLocale.Text( "Done." ) : SuperuserLocale.Text( "Command failed." );
		SuperuserToasts.Show( Panel, text, ok ? "ok" : "error", "", null );
	}

	// The menu's data on this machine (every player has a menu object); looked for again at most once a second
	SuperuserMenuData Data()
	{
		if ( _menu.IsValid() ) return _menu.Data;
		if ( RealTime.Now - _foundAt < FindSeconds ) return null;
		_foundAt = RealTime.Now;
		foreach ( var menu in Scene.GetAllComponents<SuperuserMenu>() )
		{
			if ( !menu.IsValid() ) continue;
			_menu = menu;
			return menu.Data;
		}
		return null;
	}
}

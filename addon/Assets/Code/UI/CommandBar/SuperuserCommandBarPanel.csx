/// <summary>
/// The command bar itself: one line to type a command into, near the top of the screen, with the completions under
/// it (<see cref="SuperuserCommandCompleter"/>) and a hint line: the command's usage with the argument being typed in
/// full text, and that argument's help. Tab (or a click) puts the highlighted completion in, Up and Down move the
/// highlight, Enter runs the line, Escape closes the list and then the bar, a click outside closes it.
/// It reports to its owner by flags read each frame (<see cref="Line"/>, <see cref="Done"/>), holding no callbacks.
/// </summary>
public sealed class SuperuserCommandBarPanel : Sandbox.UI.Panel
{
	const int MostLength = 512;
	const string Keys = "Tab completes   Enter runs   Esc closes";

	Sandbox.UI.Panel _box;
	SuperuserSuggestField _field;
	Sandbox.UI.Panel _usage;
	Sandbox.UI.Label _help;
	List<SuperuserPlayerCandidate> _candidates = new List<SuperuserPlayerCandidate>();
	int _candidatesVersion = -1;
	List<SuperuserCommandDescriptor> _catalog = new List<SuperuserCommandDescriptor>();
	int _catalogVersion = -1;
	int _catalogLocale = -1;
	int _localeVersion = -1;
	string _lastAsked = "";
	string _shownUsage = "-";
	int _shownArgument = -2;
	int _focusRetries;
	bool _stripSlash;
	/// <summary>Where the catalog and the players come from (the menu's data on this machine).</summary>
	public SuperuserMenuData Data { get; set; } = new SuperuserMenuData();

	/// <summary>The line Enter asked to run ("" until then); the owner takes it and closes the bar.</summary>
	public string Line { get; private set; } = "";

	/// <summary>Whether it asked to close (Escape, a click outside, or Enter).</summary>
	public bool Done { get; private set; }

	// A do-nothing callback made with the panel: a script reload makes every callback made before it throw, this one too
	System.Action _canary;

	public SuperuserCommandBarPanel()
	{
		AddClass( "command-bar-layer" );
		_box = AddChild<Sandbox.UI.Panel>( "command-bar" );
		var box = _box;
		_field = box.AddChild( new SuperuserSuggestField( SuperuserLocale.Text( "Type a command" ) ) );
		_field.AddClass( "command-bar-field" );
		// Suggestions open under the whole bar, never over the usage and help lines under the field
		_field.ListAnchor = _box;
		_field.Limit( MostLength );
		_field.EnterPicks = false;
		_field.Empty = SuperuserLocale.Text( "No command starts like that." );
		_localeVersion = SuperuserLocale.Version();
		System.Action<string> asked = Ask;
		_field.Asked = asked;
		System.Action<SuperuserSuggestion> picked = Pick;
		_field.Picked = picked;
		System.Action<string> entered = Enter;
		_field.Entered = entered;
		var hint = box.AddChild<Sandbox.UI.Panel>( "command-bar-hint" );
		_usage = hint.AddChild<Sandbox.UI.Panel>( "command-bar-usage" );
		_help = hint.AddChild( new Sandbox.UI.Label( "" ) );
		_help.AddClass( "command-bar-help" );
		ShowHint( "", -1, "" );
		// The Escape that closes the bar is the bar's: an open menu behind it stays open
		System.Action escape = () => { SuperuserEscape.Take(); Close(); };
		AddEventListener( "onescape", escape );
		_canary = () => { };
	}

	/// <summary>
	/// False once a script reload has made this panel's callbacks stale (typing would throw "The script closure is no
	/// longer current"): the bar then makes a new panel. Cheap; ask about once a second.
	/// </summary>
	public bool CallbacksCurrent()
	{
		try
		{
			var canary = _canary;
			canary();
			return true;
		}
		catch ( System.Exception )
		{
			return false;
		}
	}

	/// <summary>Updates placeholders and hints when the active language changes.</summary>
	public void RefreshLocale()
	{
		var version = SuperuserLocale.Version();
		if ( version == _localeVersion ) return;
		_localeVersion = version;
		_field.Placeholder = SuperuserLocale.Text( "Type a command" );
		_field.Empty = SuperuserLocale.Text( "No command starts like that." );
		_catalogVersion = -1;
		_shownUsage = "-";
		ShowHint( "", -1, "" );
	}

	/// <summary>Empties the line and takes the keyboard.</summary>
	public void Begin( string text )
	{
		RefreshLocale();
		Line = "";
		Done = false;
		var start = text ?? "";
		_field.Text = start;
		_field.Close();
		_field.FocusField();
		// Re-focus across the first few UI ticks after attaching to the root panel, once layout and cursor capture settle
		_focusRetries = 6;
		_stripSlash = start == "";
		ShowHint( "", -1, "" );
		// A started line names its usage at once; its completions come as the player types on
		if ( _field.Text != "" ) Complete( _field.Text.TrimStart() );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _focusRetries <= 0 || Done ) return;
		if ( _stripSlash && _field.Text == "/" )
		{
			_field.Text = "";
			_stripSlash = false;
		}
		if ( !_field.HasFieldFocus ) _field.FocusField();
		_focusRetries--;
	}

	public void Close()
	{
		_focusRetries = 0;
		_field.Close();
		Done = true;
	}

	/// <summary>The bar is leaving the panel tree: its field lets go of the keyboard, so the game (and the bar's key) gets keys again.</summary>
	public void Release()
	{
		_focusRetries = 0;
		_field.Close();
		_field.BlurField();
	}
	// A press on the layer around the bar (not on the bar) closes it
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( !_box.HasHovered ) Close();
	}

	// The field asks for its text (leading spaces gone, a trailing one kept: "kick " asks for the target)
	void Ask( string typed )
	{
		_lastAsked = typed ?? "";
		_field.Show( _lastAsked, Complete( _lastAsked ) );
	}

	List<SuperuserSuggestion> Complete( string line )
	{
		var raw = _field.Text ?? "";
		var caret = _field.Caret - (raw.Length - line.Length);
		if ( caret <= 0 || caret > line.Length ) caret = line.Length;
		var result = SuperuserCompletion.Suggest( line, caret, Catalog(), Candidates() );
		ShowHint( result.Hint, result.ArgumentIndex, result.ArgumentHint );
		return SuperuserCommandCompleter.Rows( line, result, Data );
	}

	// Tab or a click put the value in; the list goes on with the next argument
	void Pick( SuperuserSuggestion row )
	{
		_field.Text = row.Key ?? "";
		_field.FocusField();
		_field.Show( _lastAsked, Complete( _field.Text ) );
	}

	void Enter( string text )
	{
		var line = (text ?? "").Trim();
		if ( line.StartsWith( "/" ) ) line = line.Substring( 1 ).Trim();
		Line = line;
		Close();
	}

	// "/ban <target> <length> [reason...]" with the argument at the caret in full text, then its help
	void ShowHint( string usage, int argument, string help )
	{
		_help.Text = help != "" ? help : SuperuserLocale.Text( Keys );
		if ( usage == _shownUsage && argument == _shownArgument ) return;
		_shownUsage = usage;
		_shownArgument = argument;
		_usage.DeleteChildren( true );
		_usage.SetClass( "hidden", usage == "" );
		var parts = usage.Split( ' ' );
		for ( int i = 0; i < parts.Length && i <= SuperuserCommandDescriptor.MaximumArguments; i++ )
		{
			var label = _usage.AddChild( new Sandbox.UI.Label( i == 0 ? "/" + parts[i] : parts[i] ) );
			label.AddClass( "command-bar-part" );
			label.SetClass( "current", i == argument + 1 );
		}
	}

	// Who completion may name: the players online, remade only when the data changed
	List<SuperuserPlayerCandidate> Candidates()
	{
		var version = Data.Version();
		if ( version != _candidatesVersion )
		{
			_candidatesVersion = version;
			SuperuserCommandCompleter.Candidates( Data, _candidates );
		}
		return _candidates;
	}

	List<SuperuserCommandDescriptor> Catalog()
	{
		var version = Data.Version();
		var locale = SuperuserLocale.Version();
		if ( version != _catalogVersion || locale != _catalogLocale )
		{
			_catalogVersion = version;
			_catalogLocale = locale;
			SuperuserMenuCommand.FillCatalog( Data, _catalog );
			if ( SuperuserLocale.IsEnabled() ) SuperuserLocalizationCommand.FillCatalog( Data, _catalog );
		}
		return _catalog;
	}
}

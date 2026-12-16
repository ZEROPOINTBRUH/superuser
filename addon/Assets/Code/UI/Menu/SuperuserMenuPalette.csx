/// <summary>
/// The command palette (Ctrl+K): one field at the top of the screen that finds sections, players, commands and
/// settings as you type, and runs a command line. Typed "/kick " (or a command's name and a space), it completes the
/// arguments (<see cref="SuperuserCompletion"/>: players, durations, choices) and shows the usage; Enter runs the
/// line on the host (a pending toast, then its answer). Picking a section, player or setting goes there; picking a
/// command starts its line. Escape (or a click outside) closes it.
/// </summary>
public sealed class SuperuserMenuPalette : Sandbox.UI.Panel
{
	const int MostPerKind = 3;
	const int MostSections = 8;

	SuperuserMenuRoot _root;
	SuperuserSuggestField _field;
	Sandbox.UI.Label _hint;
	List<SuperuserPlayerCandidate> _candidates = new List<SuperuserPlayerCandidate>();
	int _candidatesVersion = -1;
	List<SuperuserCommandDescriptor> _catalog = new List<SuperuserCommandDescriptor>();
	int _catalogVersion = -1;
	int _catalogLocale = -1;

	/// <summary>Opens the palette over <paramref name="root"/> with the field focused.</summary>
	public static void Open( SuperuserMenuRoot root )
	{
		var layer = SuperuserLayer.Open( root, true );
		layer.AddClass( "palette-layer" );
		var palette = layer.AddChild( new SuperuserMenuPalette( root ) );
		palette.FocusField();
	}

	/// <summary>Closes the open palette; false when none is open.</summary>
	public static bool CloseOpen( Sandbox.UI.Panel root )
	{
		foreach ( var child in root.Children )
		{
			var layer = child as SuperuserLayer;
			if ( layer is null || layer.IsClosing || !layer.HasClass( "palette-layer" ) ) continue;
			layer.Close();
			return true;
		}
		return false;
	}

	public SuperuserMenuPalette( SuperuserMenuRoot root )
	{
		_root = root;
		AddClass( "menu-palette" );
		// The hint sits above the field: the suggestions open under it
		_hint = AddChild( new Sandbox.UI.Label( "" ) );
		_hint.AddClass( "palette-hint" );
		ShowHint( "" );
		_field = AddChild( new SuperuserSuggestField( SuperuserLocale.Text( "Go to a section, player, command or setting" ) ) );
		// Command text only in tooltips (UI rule)
		_field.Tooltip = SuperuserLocale.Text( "Start with / to run a command: /kick, /ban …" );
		_field.AddClass( "palette-field" );
		_field.Limit( 256 );
		_field.Empty = SuperuserLocale.Text( "Nothing matches" );
		System.Action<string> asked = Ask;
		_field.Asked = asked;
		System.Action<SuperuserSuggestion> picked = Pick;
		_field.Picked = picked;
		System.Action<string> entered = Enter;
		_field.Entered = entered;
	}

	public void FocusField() => _field.FocusField();

	void ShowHint( string text )
	{
		_hint.Text = text != "" ? text : SuperuserLocale.Text( "↑ ↓ to choose, Enter to pick, Esc to close" );
	}

	// The field asks for its text (trimmed); a command line is read untrimmed, so "kick " completes the next argument
	void Ask( string typed )
	{
		var data = _root.Data;
		var items = new List<SuperuserSuggestion>();
		var line = _field.Text ?? "";
		_field.EnterPicks = true;
		if ( IsCommandLine( line, data ) ) CompleteLine( line, data, items );
		else
		{
			ShowHint( "" );
			Find( typed.ToLowerInvariant(), data, items );
		}
		_field.Show( typed, items );
	}

	// "/anything", or a known command's name followed by a space
	bool IsCommandLine( string line, SuperuserMenuData data )
	{
		if ( line.StartsWith( "/" ) ) return true;
		var space = line.IndexOf( ' ' );
		if ( space <= 0 ) return false;
		var name = line.Substring( 0, space ).ToLowerInvariant();
		var commands = Catalog( data );
		for ( int i = 0; i < commands.Count && i < SuperuserCompletion.MaximumCommands; i++ )
			if ( commands[i].Answers( name ) ) return true;
		return false;
	}

	void CompleteLine( string line, SuperuserMenuData data, List<SuperuserSuggestion> items )
	{
		var result = SuperuserCompletion.Suggest( line, line.Length, Catalog( data ), Candidates( data ) );
		var usage = result.Hint != "" ? "/" + result.Hint : SuperuserLocale.Text( "Type a command; Enter runs it" );
		ShowHint( result.ArgumentHint != "" ? usage + "    " + result.ArgumentHint : usage );
		var before = line.Substring( 0, Math.Clamp( result.ReplaceStart, 0, line.Length ) );
		var menuKey = result.ArgumentIndex == 1 && SuperuserMenuCommand.IsMenuLine( line );
		var language = result.ArgumentIndex == 0 && SuperuserLocale.IsEnabled() && SuperuserLocalizationCommand.IsLanguageLine( line );
		if ( result.Hint.StartsWith( "help " ) || (result.ArgumentIndex >= 0 && result.Hint.StartsWith( "propzone " )) )
			_field.EnterPicks = false;
		for ( int i = 0; i < result.Suggestions.Count; i++ )
		{
			var item = new SuperuserSuggestion();
			item.Kind = "complete";
			item.Name = result.Suggestions[i];
			item.Key = before + result.Suggestions[i];
			item.Icon = result.ArgumentIndex < 0 ? "code" : "chevron-right";
			item.Sub = result.ArgumentIndex < 0 ? Description( data, result.Suggestions[i] )
				: menuKey ? SuperuserMenuCommand.KeyHint( result.Suggestions[i] )
				: language ? SuperuserLocalizationCommand.LanguageHint( result.Suggestions[i] ) : "";
			items.Add( item );
		}
	}

	string Description( SuperuserMenuData data, string name )
	{
		var commands = Catalog( data );
		for ( int i = 0; i < commands.Count && i < SuperuserCompletion.MaximumCommands; i++ )
			if ( commands[i].Answers( name ) ) return commands[i].Description;
		return "";
	}

	List<SuperuserCommandDescriptor> Catalog( SuperuserMenuData data )
	{
		var version = data.Version();
		var locale = SuperuserLocale.Version();
		if ( version != _catalogVersion || locale != _catalogLocale )
		{
			_catalogVersion = version;
			_catalogLocale = locale;
			SuperuserMenuCommand.FillCatalog( data, _catalog );
			if ( SuperuserLocale.IsEnabled() ) SuperuserLocalizationCommand.FillCatalog( data, _catalog );
		}
		return _catalog;
	}

	// Who completion may name: the players online, remade only when the data changed
	List<SuperuserPlayerCandidate> Candidates( SuperuserMenuData data )
	{
		var version = data.Version();
		if ( version == _candidatesVersion ) return _candidates;
		_candidatesVersion = version;
		_candidates.Clear();
		var players = data.Players();
		for ( int i = 0; i < players.Count; i++ ) _candidates.Add( new SuperuserPlayerCandidate( players[i].SteamId, players[i].Name ) );
		return _candidates;
	}

	// Sections first, then players, commands and settings, each kind's best few
	void Find( string typed, SuperuserMenuData data, List<SuperuserSuggestion> items )
	{
		var slots = _root.Slots;
		var sections = 0;
		for ( int i = 0; i < slots.Count && sections < (typed == "" ? MostSections : MostPerKind); i++ )
		{
			if ( !slots[i].Allowed ) continue;
			var title = slots[i].Section.Title() ?? slots[i].Id;
			if ( !Matches( title, typed ) ) continue;
			items.Add( Item( "section", slots[i].Id, title, SuperuserLocale.Text( "Section" ), slots[i].Section.Icon() ) );
			sections++;
		}
		if ( typed == "" ) return;
		FindPlayers( typed, data, items );
		FindCommands( typed, data, items );
		FindSettings( typed, data, items );
	}

	void FindPlayers( string typed, SuperuserMenuData data, List<SuperuserSuggestion> items )
	{
		var players = data.Players();
		var found = 0;
		for ( int i = 0; i < players.Count && found < MostPerKind; i++ )
		{
			var player = players[i];
			if ( !Matches( player.Name, typed ) && !player.SteamId.StartsWith( typed ) ) continue;
			var sub = (player.RankTitle != "" ? player.RankTitle + "   " : "") + player.SteamId;
			var item = Item( "player", player.SteamId, player.Name, sub, "person" );
			item.Picture = "avatar:" + player.SteamId;
			items.Add( item );
			found++;
		}
	}

	void FindCommands( string typed, SuperuserMenuData data, List<SuperuserSuggestion> items )
	{
		var commands = Catalog( data );
		var found = 0;
		for ( int i = 0; i < commands.Count && i < SuperuserCompletion.MaximumCommands && found < MostPerKind; i++ )
		{
			var command = commands[i];
			if ( !Matches( command.Name, typed ) ) continue;
			items.Add( Item( "command", command.Name, "/" + command.Name, command.Description, "code" ) );
			found++;
		}
	}

	void FindSettings( string typed, SuperuserMenuData data, List<SuperuserSuggestion> items )
	{
		var settings = data.Settings();
		var found = 0;
		for ( int i = 0; i < settings.Count && found < MostPerKind; i++ )
		{
			var setting = settings[i];
			var title = SuperuserLocale.Text( setting.Title );
			if ( !Matches( title, typed ) && !Matches( setting.Title, typed ) && !Matches( setting.Key, typed ) ) continue;
			items.Add( Item( "setting:" + setting.Section, setting.Key, title, SuperuserLocale.Text( setting.Group ) + "   " + setting.Value, "settings" ) );
			found++;
		}
	}

	static bool Matches( string text, string typed ) => typed == "" || (text ?? "").ToLowerInvariant().Contains( typed );

	static SuperuserSuggestion Item( string kind, string key, string name, string sub, string icon )
	{
		var item = new SuperuserSuggestion();
		item.Kind = kind;
		item.Key = key;
		item.Name = name;
		item.Sub = sub;
		item.Icon = (icon ?? "") != "" ? icon : "frame";
		return item;
	}

	void Pick( SuperuserSuggestion item )
	{
		var kind = item.Kind ?? "";
		if ( kind == "command" ) Continue( "/" + item.Key + " " );
		else if ( kind == "complete" ) Continue( (item.Key.StartsWith( "/" ) ? "" : "/") + item.Key + " " );
		else if ( kind == "section" ) Leave( item.Key, "" );
		else if ( kind == "player" ) Leave( "players", item.Key );
		else if ( kind.StartsWith( "setting:" ) ) Leave( kind.Substring( 8 ), item.Key );
	}

	// The line goes on: the field keeps it and the keyboard, the hint names the next argument
	void Continue( string line )
	{
		_field.Text = line;
		_field.FocusField();
		_field.Lookup( line );
	}

	void Leave( string section, string key )
	{
		var root = _root;
		CloseOpen( root );
		root.Go( section, key );
	}

	// Enter with no row picked: a command line runs; anything else stays for picking
	void Enter( string text )
	{
		if ( !IsCommandLine( (text ?? "") + " ", _root.Data ) ) return;
		var line = text.StartsWith( "/" ) ? text.Substring( 1 ).Trim() : text.Trim();
		if ( line == "" ) return;
		var root = _root;
		CloseOpen( root );
		root.Run( line );
	}
}

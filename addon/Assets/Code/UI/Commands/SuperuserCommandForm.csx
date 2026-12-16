/// <summary>
/// One command's form, made from its argument descriptors: its name and what it does, a row per argument (a player
/// picker, a duration with presets, a number, a toggle, a choice or text; the argument's help in the name's tooltip,
/// optional ones say so), and the button that runs it. The values are checked here as the host will read them
/// (<see cref="SuperuserArgumentParser"/>: the field at fault gets a red ring and the reason shows under the button);
/// a change that can't be undone (kick, a permanent ban) asks first, everything else runs at once and offers Undo
/// when the host says how. The answer shows under the button in its outcome's colour, with the host's rows as a table.
/// </summary>
public sealed class SuperuserCommandForm : Sandbox.UI.Panel
{
	// A listing shows at most this many of the host's rows
	const int MostRows = 200;

	SuperuserCommandDescriptor _command;
	List<SuperuserCommandField> _fields = new List<SuperuserCommandField>();
	List<string> _values = new List<string>();
	SuperuserButton _run;
	Sandbox.UI.Label _outcome;
	Sandbox.UI.Panel _table;
	int _request;

	/// <summary>The command it runs.</summary>
	public string CommandName => _command.Name;

	/// <summary>The request out with the host (0: none, or answered).</summary>
	public int Request => _request;

	public SuperuserCommandForm( SuperuserCommandDescriptor command, string confirm, List<string> kept )
	{
		_command = command;
		AddClass( "command-form" );
		var title = SuperuserCommandLine.Title( command.Name );
		var head = AddChild<Sandbox.UI.Panel>( "command-head" );
		head.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "command-title" );
		SuperuserText.Clamp( head.AddChild( new Sandbox.UI.Label( command.Description ) ), 3, 18f ).AddClass( "command-description" );
		head.Tooltip = "/" + command.Syntax();
		head.TooltipClass = "superuser-tooltip";
		var rows = AddChild<Sandbox.UI.Panel>( "command-rows" );
		var arguments = command.Arguments;
		for ( int i = 0; i < arguments.Count; i++ ) AddRow( rows, arguments[i], kept is not null && i < kept.Count ? kept[i] : null );
		var actions = AddChild<Sandbox.UI.Panel>( "command-actions" );
		System.Action run = Run;
		// Kick and ban (the commands that may ask first) are destructive: red
		var kind = (confirm ?? "") != "" ? "destructive" : "primary";
		_run = actions.AddChild( new SuperuserButton( title, kind, run ) );
		_run.Tooltip = "/" + command.Syntax();
		_run.TooltipClass = "superuser-tooltip";
		_outcome = actions.AddChild( new Sandbox.UI.Label( "" ) );
		_outcome.AddClass( "command-outcome" );
		SuperuserText.Clip( _outcome );
		_table = AddChild<Sandbox.UI.Panel>( "command-table" );
		Confirm = confirm ?? "";
	}

	/// <summary>When it asks first (<see cref="SuperuserMenuCommandInfo.Confirm"/>).</summary>
	public string Confirm { get; set; } = "";

	void AddRow( Sandbox.UI.Panel rows, SuperuserArgumentDescriptor argument, string kept )
	{
		var row = rows.AddChild( new SuperuserPropertyRow( SuperuserCommandLine.Title( argument.Name ), "command" ) );
		row.SetTip( argument.Description + (argument.IsOptional ? " Optional." : "") + "\nTakes " + SuperuserArgumentParser.Expected( argument ) + "." );
		var field = new SuperuserCommandField( argument );
		row.AddControl( field );
		if ( kept is not null ) field.Restore( kept );
		System.Action reset = field.Clear;
		row.ResetWith = reset;
		_fields.Add( field );
	}

	/// <summary>The first field takes the keyboard.</summary>
	public void FocusFirst()
	{
		if ( _fields.Count > 0 ) _fields[0].FocusFirst();
	}

	/// <summary>What each field holds, for <see cref="SuperuserCommandField.Restore"/> when the command is shown again.</summary>
	public List<string> Keep()
	{
		var kept = new List<string>();
		for ( int i = 0; i < _fields.Count; i++ ) kept.Add( _fields[i].Keep() );
		return kept;
	}

	// Checked here first, as the host will read it; then asked about (only what can't be undone) and sent
	void Run()
	{
		var problem = Collect();
		if ( problem != "" )
		{
			Say( problem, "error" );
			return;
		}
		var line = SuperuserCommandLine.Build( _command, _values );
		if ( !SuperuserCommandLine.CantUndo( _command, Confirm, _values ) )
		{
			Send( line );
			return;
		}
		// The last refusal doesn't stay beside the question
		Say( "", "" );
		var title = SuperuserCommandLine.Title( _command.Name );
		System.Action yes = () => { Send( line ); };
		SuperuserModal.Confirm( this, title + "?", Summary() + "\nThis can't be undone.", title, yes );
	}

	// The values in argument order, stopping at the first left-out optional one; "" when they read as the host will
	// read them, else what is wrong (the field at fault ringed)
	string Collect()
	{
		_values.Clear();
		var gap = "";
		for ( int i = 0; i < _fields.Count; i++ )
		{
			var field = _fields[i];
			field.MarkInvalid( false );
			var value = field.Typed();
			var name = SuperuserCommandLine.Title( field.Argument.Name );
			if ( value == "" && field.Argument.IsOptional && gap == "" ) gap = name;
			if ( value == "" && field.Argument.IsOptional ) continue;
			if ( value == "" ) return Fault( field, "Fill in " + name + "." );
			if ( gap != "" ) return Fault( field, "Fill in " + gap + " too: " + name + " comes after it." );
			_values.Add( value );
		}
		return Check();
	}

	string Check()
	{
		var candidates = new List<SuperuserPlayerCandidate>();
		var players = SuperuserMenuSections.Data( this ).Players();
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
			candidates.Add( new SuperuserPlayerCandidate( players[i].SteamId, players[i].Name ) );
		var parsed = SuperuserArgumentParser.Parse( _command, _values, candidates );
		if ( parsed.IsSuccess ) return "";
		for ( int i = 0; i < _fields.Count; i++ )
			if ( parsed.Error.Contains( "'" + _fields[i].Argument.Name + "'" ) ) _fields[i].MarkInvalid( true );
		return parsed.Error;
	}

	string Fault( SuperuserCommandField field, string problem )
	{
		field.MarkInvalid( true );
		return problem;
	}

	// "Target: Moe   Length: perm" for the question before a change that can't be undone
	string Summary()
	{
		var text = "";
		for ( int i = 0; i < _values.Count && i < _fields.Count; i++ )
		{
			var shown = Shown( _fields[i], _values[i] );
			text += (text == "" ? "" : "   ") + SuperuserCommandLine.Title( _fields[i].Argument.Name ) + ": " + shown;
		}
		return text;
	}

	// A Steam id as the player's name when they are online
	string Shown( SuperuserCommandField field, string value )
	{
		if ( field.Argument.Kind != SuperuserArgumentKind.Player ) return value;
		var players = SuperuserMenuSections.Data( this ).Players();
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
			if ( players[i].SteamId == value ) return players[i].Name;
		return value;
	}

	void Send( string line )
	{
		_request = SuperuserMenuSections.Run( this, line );
		ShowTable( null );
		if ( _request == 0 ) Say( "Couldn't send it: the command is too long or empty.", "error" );
		else Say( SuperuserLocale.Text( "Running…" ), "pending" );
	}

	/// <summary>The host's answer to <see cref="Request"/>, once it came: its words in the outcome's colour, its rows as a table, and Undo when the host says how.</summary>
	public void Answered( SuperuserMenuResult result )
	{
		_request = 0;
		if ( result is null ) return;
		var ok = result.State == "ok";
		var root = SuperuserMenuSections.Root( this );
		if ( ok && root is not null && root.IsOpen && SuperuserCommandBrowser.Show( root, root.Data, result ) is not null )
		{
			Say( "", "ok" );
			return;
		}
		Say( result.Text != "" ? result.Text : SuperuserLocale.Text( ok ? "Done." : "Command failed." ), ok ? "ok" : "error" );
		ShowTable( result );
	}

	void Say( string text, string tone )
	{
		_outcome.Text = text;
		_outcome.SetClass( "ok", tone == "ok" );
		_outcome.SetClass( "error", tone == "error" );
		_outcome.SetClass( "pending", tone == "pending" );
	}

	// A listing's rows: a table made for this answer (a player column where the rows name players)
	void ShowTable( SuperuserMenuResult result )
	{
		_table.DeleteChildren( true );
		if ( result is null || result.Columns is null || result.Columns.Count == 0 ) return;
		var table = _table.AddChild( new SuperuserTable() );
		table.Empty = SuperuserLocale.Text( "Nothing to list." );
		for ( int c = 0; c < result.Columns.Count && c < SuperuserUiLimits.MostColumns; c++ )
		{
			if ( NamesPlayers( result.Rows, c ) ) table.AddPlayerColumn( result.Columns[c], c == 0 ? 0f : 160f, true );
			else table.AddColumn( result.Columns[c], c == 0 ? 0f : 120f, true, false );
		}
		var rows = result.Rows ?? new List<SuperuserTableRow>();
		table.SetRows( rows.Count > MostRows ? rows.Take( MostRows ).ToList() : rows );
	}

	static bool NamesPlayers( List<SuperuserTableRow> rows, int column )
	{
		if ( rows is null ) return false;
		for ( int i = 0; i < rows.Count && i < MostRows; i++ )
			if ( rows[i] is not null && rows[i].SteamIdAt( column ) != "" ) return true;
		return false;
	}
}

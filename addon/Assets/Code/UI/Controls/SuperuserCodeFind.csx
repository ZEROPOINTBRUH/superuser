/// <summary>
/// The code editor's find bar (<see cref="SuperuserCodeEditor"/>): Find (Ctrl+F, match case, whole word, the count
/// "3 of 12", Enter / Shift+Enter next and previous), Replace (Ctrl+H: one or all) and Go to line (Ctrl+G). Every
/// match is marked in the code, the current one stronger. Escape closes it and gives the code the keyboard back.
/// </summary>
public sealed class SuperuserCodeFind : Sandbox.UI.Panel
{
	SuperuserCodeEditor _editor;
	Sandbox.UI.Label _label;
	SuperuserCodeEntry _findEntry;
	SuperuserCodeEntry _replaceEntry;
	Sandbox.UI.Panel _replaceRow;
	Sandbox.UI.Label _caseToggle;
	Sandbox.UI.Label _wordToggle;
	Sandbox.UI.Label _count;
	string _mode = "";
	string _query = "";
	List<int> _matches = new List<int>();
	int _match = -1;
	bool _matchCase;
	bool _wholeWord;

	public bool IsOpen => _mode != "";

	public SuperuserCodeFind( SuperuserCodeEditor editor )
	{
		_editor = editor;
		AddClass( "find-bar" );
		var row = AddChild<Sandbox.UI.Panel>( "find-row" );
		_label = row.AddChild( new Sandbox.UI.Label( "Find" ) );
		_label.AddClass( "find-label" );
		_findEntry = row.AddChild( new SuperuserCodeEntry() );
		_findEntry.AddClass( "find-entry" );
		_findEntry.IsCode = false;
		System.Func<string, bool> findKeys = FindKey;
		_findEntry.Keys = findKeys;
		System.Action matchCase = ToggleCase;
		_caseToggle = Tool( row, "Aa", "Match case", matchCase );
		System.Action wholeWord = ToggleWord;
		_wordToggle = Tool( row, "W", "Whole word", wholeWord );
		_count = row.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "find-count" );
		System.Action previous = () => Next( -1 );
		row.AddChild( new SuperuserIconButton( "chevron-up", "Previous match", "Shift+Enter", previous ) );
		System.Action next = () => Next( 1 );
		row.AddChild( new SuperuserIconButton( "chevron-down", "Next match", "Enter", next ) );
		System.Action replace = () => Open( _mode == "replace" ? "find" : "replace" );
		Tool( row, "Replace", "Show replace (Ctrl+H); Esc closes the bar", replace );
		BuildReplaceRow();
		SetClass( "hidden", true );
	}

	void BuildReplaceRow()
	{
		_replaceRow = AddChild<Sandbox.UI.Panel>( "find-row" );
		_replaceRow.AddChild( new Sandbox.UI.Label( "With" ) ).AddClass( "find-label" );
		_replaceEntry = _replaceRow.AddChild( new SuperuserCodeEntry() );
		_replaceEntry.AddClass( "find-entry" );
		_replaceEntry.IsCode = false;
		System.Func<string, bool> replaceKeys = ReplaceKey;
		_replaceEntry.Keys = replaceKeys;
		System.Action one = ReplaceOne;
		Tool( _replaceRow, "Replace", "Replace this match (Enter)", one );
		System.Action all = ReplaceAll;
		Tool( _replaceRow, "All", "Replace every match", all );
	}

	static Sandbox.UI.Label Tool( Sandbox.UI.Panel parent, string text, string tip, System.Action action )
	{
		var tool = parent.AddChild( new Sandbox.UI.Label( text ) );
		tool.AddClass( "find-tool" );
		tool.Tooltip = tip;
		tool.AddEventListener( "onclick", action );
		return tool;
	}

	/// <summary>Opens the bar as "find", "replace" or "line"; a short one-line selection becomes what is looked for.</summary>
	public void Open( string mode )
	{
		_mode = mode;
		SetClass( "hidden", false );
		_replaceRow.SetClass( "hidden", mode != "replace" );
		_label.Text = mode == "line" ? "Line" : "Find";
		_caseToggle.SetClass( "hidden", mode == "line" );
		_wordToggle.SetClass( "hidden", mode == "line" );
		var code = _editor.Code;
		var source = code.Source;
		var from = code.SelectionFrom;
		var to = code.SelectionTo;
		if ( mode == "line" ) _findEntry.LoadText( "" );
		else if ( to > from && to - from < 100 && source.Substring( from, to - from ).IndexOf( '\n' ) < 0 ) _findEntry.LoadText( source.Substring( from, to - from ) );
		_findEntry.Focus();
		Search();
	}

	public void Close()
	{
		if ( _mode == "" ) return;
		_mode = "";
		SetClass( "hidden", true );
		_query = "";
		_matches.Clear();
		_match = -1;
		_editor.Repaint();
		_editor.Code.Focus();
	}

	/// <summary>The code changed: the matches are looked for again.</summary>
	public void TextChanged()
	{
		if ( _mode == "find" || _mode == "replace" ) Search();
	}

	public override void Tick()
	{
		base.Tick();
		if ( (_mode == "find" || _mode == "replace") && _findEntry.Source != _query ) Search();
	}

	/// <summary>Marks every match in <paramref name="keys"/>, the current one stronger.</summary>
	public void MarkMatches( int[] keys )
	{
		if ( _query.Length == 0 ) return;
		for ( int m = 0; m < _matches.Count; m++ )
			SuperuserCodeEditor.Mark( keys, _matches[m], _matches[m] + _query.Length, m == _match ? SuperuserCodeEntry.CurrentBit : SuperuserCodeEntry.MatchBit );
	}

	bool FindKey( string key )
	{
		switch ( key )
		{
			case "enter":
			case "pad_enter":
				if ( _mode == "line" ) GoToTypedLine();
				else Next( 1 );
				return true;
			case "shift+enter":
			case "shift+f3": Next( -1 ); return true;
			case "f3": Next( 1 ); return true;
			case "escape":
			case "onescape": Close(); return true;
			case "ctrl+h": Open( "replace" ); return true;
		}
		return false;
	}

	bool ReplaceKey( string key )
	{
		switch ( key )
		{
			case "enter":
			case "pad_enter": ReplaceOne(); return true;
			case "escape":
			case "onescape": Close(); return true;
		}
		return false;
	}

	void ToggleCase()
	{
		_matchCase = !_matchCase;
		_caseToggle.SetClass( "on", _matchCase );
		Search();
	}

	void ToggleWord()
	{
		_wholeWord = !_wholeWord;
		_wordToggle.SetClass( "on", _wholeWord );
		Search();
	}

	// Every match of what is looked for, the one at or after the caret current
	void Search()
	{
		var source = _editor.Code.Source;
		if ( _mode == "line" || _mode == "" )
		{
			_count.Text = _mode == "line" ? "1 to " + SuperuserCodeText.LineCount( source ) : "";
			return;
		}
		_query = _findEntry.Source;
		_matches = SuperuserCodeText.Find( source, _query, _matchCase, _wholeWord );
		var caret = _editor.Code.SelectionFrom;
		_match = -1;
		for ( int i = 0; i < _matches.Count && _match < 0; i++ ) if ( _matches[i] >= caret ) _match = i;
		if ( _match < 0 && _matches.Count > 0 ) _match = 0;
		ShowCount();
		_editor.Repaint();
	}

	void ShowCount()
	{
		var more = _matches.Count >= SuperuserCodeText.MostMatches ? "+" : "";
		_count.Text = _query.Length == 0 ? "" : _matches.Count == 0 ? "No results" : (_match + 1) + " of " + _matches.Count + more;
	}

	/// <summary>Selects the next (<paramref name="step"/> 1) or previous (-1) match; 0 the current one again.</summary>
	public void Next( int step )
	{
		if ( _matches.Count == 0 ) return;
		_match = (_match + step + _matches.Count) % _matches.Count;
		var at = _matches[_match];
		_editor.Code.SelectRange( at, at + _query.Length );
		ShowCount();
		_editor.Repaint();
	}

	void ReplaceOne()
	{
		if ( _match < 0 || _match >= _matches.Count ) return;
		var at = _matches[_match];
		if ( !_editor.Code.ReplaceRange( at, at + _query.Length, _replaceEntry.Source ) ) return;
		Search();
		Next( 0 );
	}

	void ReplaceAll()
	{
		if ( _matches.Count == 0 ) return;
		var source = _editor.Code.Source;
		var with = _replaceEntry.Source;
		var text = new System.Text.StringBuilder();
		var from = 0;
		for ( int i = 0; i < _matches.Count; i++ )
		{
			var at = _matches[i];
			text.Append( source.Substring( from, at - from ) );
			text.Append( with );
			from = at + _query.Length;
		}
		text.Append( source.Substring( from ) );
		var count = _matches.Count;
		_editor.Code.Rewrite( text.ToString() );
		_editor.Print( count == 1 ? "Replaced 1" : "Replaced " + count );
	}

	void GoToTypedLine()
	{
		var typed = _findEntry.Source.Trim();
		if ( typed.Length == 0 || typed.Length > 6 ) return;
		var line = 0;
		foreach ( var c in typed )
		{
			if ( c < '0' || c > '9' ) return;
			line = line * 10 + (c - '0');
		}
		if ( line <= 0 ) return;
		Close();
		var source = _editor.Code.Source;
		var at = SuperuserCodeText.OffsetOfLine( source, Math.Min( line, SuperuserCodeText.LineCount( source ) ) );
		_editor.JumpTo( at, at );
	}
}

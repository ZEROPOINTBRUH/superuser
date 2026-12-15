/// <summary>
/// The code editor (from Picasso's effect IDE), for any code an admin writes (a prefix's effect): put it in a
/// <see cref="SuperuserWindow"/>'s body (class <c>flush</c>) and <see cref="Load"/> a text. It is language-agnostic:
/// its owner gives the language through <see cref="Highlight"/> (a colour class per character) and
/// <see cref="Check"/> (the first mistake), and hears <see cref="Changed"/> (0.4s after the last edit: a live preview)
/// and <see cref="Saved"/> (Ctrl+S, the Save tool).
/// - A toolbar: Undo, Redo, Find, Comment, and Save (shown only while something isn't saved).
/// - The code (<see cref="SuperuserCodeEntry"/>): line numbers, colours, the bracket matching the one at the caret
///   marked, smart editing and its own undo; Ctrl+= / Ctrl+- / Ctrl+0 size the text (remembered).
/// - Ctrl+F find (match case, whole word, next / previous, every match marked), Ctrl+H replace (one or all), Ctrl+G go
///   to line, Ctrl+/ comment lines, F3 / Shift+F3 next / previous, Escape closes the find bar first.
/// - The footer: Ln and Col, the first mistake (click: go there), the last action's words, the size.
/// </summary>
public sealed class SuperuserCodeEditor : Sandbox.UI.Panel
{
	const string StyleSheetPath = "/Code/UI/Controls/SuperuserCodeEditor.scss";
	const string SizeMemory = "code/size";
	const float CheckDelaySeconds = 0.4f;
	const float HighlightDelaySeconds = 0.25f;
	const int DefaultCodeSize = 13;
	const int LeastCodeSize = 9;
	const int MostCodeSize = 24;

	SuperuserCodeEntry _code;
	Sandbox.UI.Label _numbers;
	SuperuserIconButton _undo;
	SuperuserIconButton _redo;
	SuperuserIconButton _save;
	Sandbox.UI.Label _position;
	Sandbox.UI.Label _status;
	Sandbox.UI.Label _printed;
	Sandbox.UI.Label _size;
	SuperuserCodeFind _find;

	string _source = "";
	string _savedSource = "";
	float _changedAt;
	bool _pending;
	bool _highlightOwed;
	bool _restyle;
	int[] _classes = new int[0];
	int _lines = -1;
	int _lastCaret = -1;
	int _bracketA = -1;
	int _bracketB = -1;
	int _errorOffset = -1;
	int _errorLength;
	string _shownStatus = "";
	bool _dirtyShown;
	bool _canUndo;
	bool _canRedo;
	float _numbersTop = float.NaN;
	int _sizeShown = -1;

	/// <summary>The language's colours: a class per character of a text (0 plain, up to <see cref="SuperuserCodeEntry.ClassCount"/> less one). Null: plain text.</summary>
	public System.Func<string, int[]> Highlight { get; set; }

	/// <summary>The first mistake in a text, or null: underlined and shown in the footer. Null: nothing is checked.</summary>
	public System.Func<string, SuperuserCodeProblem> Check { get; set; }

	/// <summary>Told the text 0.4s after the last change (a live preview).</summary>
	public System.Action<string> Changed { get; set; }

	/// <summary>Told the text on Ctrl+S or the Save tool.</summary>
	public System.Action<string> Saved { get; set; }

	/// <summary>The text now.</summary>
	public string Text => _code.Source;

	/// <summary>Whether the text differs from what was last loaded or saved.</summary>
	public bool HasUnsavedChanges => _source != _savedSource;

	public SuperuserCodeEditor( int mostLength )
	{
		AddClass( "superuser-code-editor" );
		StyleSheet.Load( StyleSheetPath );
		BuildToolbar();
		_find = AddChild( new SuperuserCodeFind( this ) );
		var body = AddChild<Sandbox.UI.Panel>( "code-body" );
		var gutter = body.AddChild<Sandbox.UI.Panel>( "gutter" );
		_numbers = gutter.AddChild( new Sandbox.UI.Label( "1" ) );
		_numbers.AddClass( "numbers" );
		_code = body.AddChild( new SuperuserCodeEntry() );
		_code.AddClass( "code" );
		_code.MakeCode();
		_code.MostLength = mostLength;
		System.Func<string, bool> keys = CodeKey;
		_code.Keys = keys;
		System.Action<string> refused = text => Say( "Too long to paste: at most " + Kilobytes( _code.MostLength > 0 ? _code.MostLength : SuperuserUiLimits.MostCodeLength ) + " KB", true );
		_code.Refused = refused;
		BuildFooter();
		UseTextSize( SuperuserUiMemory.GetNumber( SizeMemory, DefaultCodeSize ) );
	}

	void BuildToolbar()
	{
		var tools = AddChild<Sandbox.UI.Panel>( "code-toolbar" );
		System.Action undo = UndoEdit;
		_undo = tools.AddChild( new SuperuserIconButton( "undo", "Undo", "Ctrl+Z", undo ) );
		System.Action redo = RedoEdit;
		_redo = tools.AddChild( new SuperuserIconButton( "redo", "Redo", "Ctrl+Y", redo ) );
		tools.AddChild<Sandbox.UI.Panel>( "tool-gap" );
		System.Action find = () => _find.Open( "find" );
		tools.AddChild( new SuperuserIconButton( "search", "Find, replace (Ctrl+H), go to line (Ctrl+G)", "Ctrl+F", find ) );
		System.Action comment = ToggleComment;
		tools.AddChild( new SuperuserIconButton( "code", "Comment the lines out, or back in", "Ctrl+/", comment ) );
		System.Action save = Save;
		_save = tools.AddChild( new SuperuserIconButton( "save", "Save", "Ctrl+S", save ) );
		_save.AddClass( "code-save" );
		_save.SetClass( "hidden", true );
		_undo.SetEnabled( false, "Nothing to undo" );
		_redo.SetEnabled( false, "Nothing to redo" );
	}

	void BuildFooter()
	{
		var footer = AddChild<Sandbox.UI.Panel>( "code-footer" );
		_position = footer.AddChild( new Sandbox.UI.Label( "Ln 1, Col 1" ) );
		_position.AddClass( "status-item" );
		_status = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "status" );
		System.Action toError = JumpToError;
		_status.AddEventListener( "onclick", toError );
		_printed = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_printed.AddClass( "printed" );
		_size = footer.AddChild( new Sandbox.UI.Label( "" ) );
		_size.AddClass( "status-item" );
	}

	/// <summary>Opens <paramref name="text"/>: its undo starts over, it counts as saved, it is checked and coloured at once.</summary>
	public void Load( string text )
	{
		_code.LoadText( text ?? "" );
		_code.ScrollOffset = Vector2.Zero;
		_source = _code.Source;
		_savedSource = _source;
		_lines = -1;
		_lastCaret = -1;
		_errorOffset = -1;
		_find.Close();
		Numbers();
		Recolour();
		RunCheck();
		_code.Focus();
	}

	/// <summary>The text counts as saved now (its owner saved it some other way).</summary>
	public void MarkSaved() => _savedSource = _source;

	/// <summary>Hands the text to <see cref="Saved"/> and counts it as saved.</summary>
	public void Save()
	{
		var saved = Saved;
		if ( saved is null ) return;
		CatchUp();
		saved( _source );
		MarkSaved();
		_printed.Text = "Saved";
		_code.Focus();
	}

	public override void Tick()
	{
		base.Tick();
		CatchUp();
		if ( _highlightOwed && RealTime.Now - _changedAt > HighlightDelaySeconds ) Recolour();
		if ( _pending && RealTime.Now - _changedAt > CheckDelaySeconds ) Settle();
		TickCaret();
		TickTools();
		if ( _restyle ) Restyle();
		FollowScroll();
	}

	// Takes in an edit made since the last look: keys and pastes land before this frame's Tick, so a save or a
	// comment toggle in the same frame would work on the text from before it
	void CatchUp()
	{
		var text = _code.Source;
		if ( text != _source ) TextChanged( text );
	}

	void TextChanged( string text )
	{
		_source = text;
		_pending = true;
		_highlightOwed = true;
		_changedAt = RealTime.Now;
		_errorOffset = -1;
		_restyle = true;
		Numbers();
		_find.TextChanged();
	}

	// The edits settled: checked, then the owner hears the text
	void Settle()
	{
		_pending = false;
		RunCheck();
		var changed = Changed;
		if ( changed is not null ) changed( _source );
	}

	void TickTools()
	{
		var dirty = HasUnsavedChanges && Saved is not null;
		if ( dirty != _dirtyShown )
		{
			_dirtyShown = dirty;
			_save.SetClass( "hidden", !dirty );
		}
		if ( _code.HasUndo != _canUndo )
		{
			_canUndo = _code.HasUndo;
			_undo.SetEnabled( _canUndo, "Nothing to undo" );
		}
		if ( _code.HasRedo != _canRedo )
		{
			_canRedo = _code.HasRedo;
			_redo.SetEnabled( _canRedo, "Nothing to redo" );
		}
		if ( _source.Length != _sizeShown )
		{
			_sizeShown = _source.Length;
			_size.Text = Kilobytes( _source.Length ) + " KB";
		}
	}

	// The language's colours for the text now (after typing settles: never a keystroke)
	void Recolour()
	{
		_highlightOwed = false;
		var highlight = Highlight;
		_classes = highlight is null ? new int[0] : (highlight( _source ) ?? new int[0]);
		_restyle = true;
	}

	void RunCheck()
	{
		var check = Check;
		var mistake = check is null ? null : check( _source );
		if ( mistake is null ) ClearError();
		else MarkError( mistake.Line, mistake.Column, mistake.Message );
	}

	// The mistake at line:column, underlined over its word (column 0: the whole line without its indent)
	void MarkError( int line, int column, string message )
	{
		var start = SuperuserCodeText.OffsetOfLine( _source, Math.Max( 1, line ) );
		var at = Math.Clamp( start + Math.Max( 0, column - 1 ), 0, _source.Length );
		var end = SuperuserCodeText.WordEnd( _source, at );
		if ( column <= 0 )
		{
			at = start + SuperuserCodeText.Indentation( _source, start ).Length;
			end = SuperuserCodeText.LineEnd( _source, start );
		}
		if ( at >= _source.Length && _source.Length > 0 ) at = _source.Length - 1;
		_errorOffset = at;
		_errorLength = Math.Max( 1, end - at );
		Say( "Line " + line + (column > 0 ? ":" + column : "") + "  " + (message ?? ""), true );
		_restyle = true;
	}

	void ClearError()
	{
		if ( _errorOffset >= 0 ) _restyle = true;
		_errorOffset = -1;
		Say( "", false );
	}

	void JumpToError()
	{
		if ( _errorOffset >= 0 ) JumpTo( _errorOffset, _errorOffset + _errorLength );
	}

	/// <summary>Selects <paramref name="start"/> to <paramref name="end"/> and gives the code the keyboard.</summary>
	public void JumpTo( int start, int end )
	{
		_code.Focus();
		_code.SelectRange( start, end );
		_lastCaret = -1;
	}

	void Say( string message, bool isError )
	{
		if ( message == _shownStatus ) return;
		_shownStatus = message;
		_status.Text = message;
		_status.SetClass( "error", isError );
	}

	/// <summary>Words for the footer's last-action slot ("Replaced 3").</summary>
	public void Print( string words ) => _printed.Text = words ?? "";

	static string Kilobytes( int characters )
	{
		var tenths = (int)Math.Round( characters / 102.4 );
		return (tenths / 10) + "." + (tenths % 10);
	}

	// One number per line in the gutter, rebuilt only when the line count changes
	void Numbers()
	{
		var count = Math.Min( SuperuserCodeText.LineCount( _source ), SuperuserUiLimits.MostCodeLength );
		if ( count == _lines ) return;
		_lines = count;
		var text = new System.Text.StringBuilder();
		for ( int i = 1; i <= count; i++ )
		{
			if ( i > 1 ) text.Append( '\n' );
			text.Append( i.ToString() );
		}
		_numbers.Text = text.ToString();
	}

	// The numbers follow the code's scroll (set only when it moved; the gutter has no transitions)
	void FollowScroll()
	{
		var scale = MathF.Max( ScaleToScreen, 0.01f );
		var top = -_code.ScrollOffset.y / scale;
		if ( top == _numbersTop ) return;
		_numbersTop = top;
		_numbers.Style.Top = Sandbox.UI.Length.Pixels( top );
	}

	void TickCaret()
	{
		var caret = _code.CaretAt;
		if ( caret == _lastCaret ) return;
		_lastCaret = caret;
		_position.Text = "Ln " + SuperuserCodeText.LineOf( _source, caret ) + ", Col " + SuperuserCodeText.ColumnOf( _source, caret );
		var bracket = SuperuserCodeText.MatchingBracket( _source, caret );
		var at = bracket < 0 ? -1 : caret < _source.Length && "(){}[]".IndexOf( _source[caret] ) >= 0 ? caret : caret - 1;
		if ( bracket == _bracketB && at == _bracketA ) return;
		_bracketA = at;
		_bracketB = bracket;
		_restyle = true;
	}

	// Colours, the mistake, find matches and the matching brackets over the whole text (on a change only)
	void Restyle()
	{
		_restyle = false;
		var length = _source.Length;
		var keys = new int[length];
		var classes = Math.Min( _classes.Length, length );
		for ( int i = 0; i < classes; i++ ) keys[i] = _classes[i] & 15;
		if ( _errorOffset >= 0 ) Mark( keys, _errorOffset, _errorOffset + _errorLength, SuperuserCodeEntry.ErrorBit );
		_find.MarkMatches( keys );
		if ( _bracketA >= 0 ) Mark( keys, _bracketA, _bracketA + 1, SuperuserCodeEntry.CurrentBit );
		if ( _bracketB >= 0 ) Mark( keys, _bracketB, _bracketB + 1, SuperuserCodeEntry.CurrentBit );
		_code.Paint( keys, 0 );
	}

	/// <summary>Places <paramref name="start"/> to <paramref name="end"/> take <paramref name="bit"/> in <paramref name="keys"/>.</summary>
	public static void Mark( int[] keys, int start, int end, int bit )
	{
		var to = Math.Min( end, keys.Length );
		for ( int i = Math.Max( 0, start ); i < to; i++ ) keys[i] |= bit;
	}

	/// <summary>The find bar's matches changed: paint again.</summary>
	public void Repaint() => _restyle = true;

	/// <summary>The code entry (the find bar selects and replaces in it).</summary>
	public SuperuserCodeEntry Code => _code;

	bool CodeKey( string key )
	{
		switch ( key )
		{
			case "ctrl+f": _find.Open( "find" ); return true;
			case "ctrl+h": _find.Open( "replace" ); return true;
			case "ctrl+g": _find.Open( "line" ); return true;
			case "f3": _find.Next( 1 ); return true;
			case "shift+f3": _find.Next( -1 ); return true;
			case "ctrl+/":
			case "ctrl+slash":
			case "ctrl+divide":
				ToggleComment();
				return true;
			case "ctrl+s": Save(); return true;
			case "escape":
			case "onescape":
				if ( !_find.IsOpen ) return false;
				_find.Close();
				return true;
		}
		return ZoomKey( key );
	}

	bool ZoomKey( string key )
	{
		switch ( key )
		{
			case "ctrl+=":
			case "ctrl+equal":
			case "ctrl+equals":
			case "ctrl+plus":
			case "ctrl+pad_plus":
				Zoom( 1 );
				return true;
			case "ctrl+-":
			case "ctrl+minus":
			case "ctrl+pad_minus":
				Zoom( -1 );
				return true;
			case "ctrl+0":
			case "ctrl+pad_0":
				Zoom( 0 );
				return true;
		}
		return false;
	}

	void Zoom( int step )
	{
		var now = SuperuserUiMemory.GetNumber( SizeMemory, DefaultCodeSize );
		var size = step == 0 ? DefaultCodeSize : Math.Clamp( now + step, LeastCodeSize, MostCodeSize );
		SuperuserUiMemory.SetNumber( SizeMemory, size );
		UseTextSize( size );
		_printed.Text = "Text " + size + " px";
	}

	// The code and its line numbers share size and line height (20px lines for 13px text)
	void UseTextSize( int size )
	{
		size = Math.Clamp( size, LeastCodeSize, MostCodeSize );
		var line = MathF.Round( size * 20f / 13f );
		_code.SetTextSize( size, line );
		_numbers.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		_numbers.Style.LineHeight = Sandbox.UI.Length.Pixels( line );
	}

	void UndoEdit()
	{
		_code.UndoStep();
		_code.Focus();
	}

	void RedoEdit()
	{
		_code.RedoStep();
		_code.Focus();
	}

	void ToggleComment()
	{
		CatchUp();
		_code.Rewrite( SuperuserCodeText.ToggleComment( _source, _code.SelectionFrom, _code.SelectionTo ) );
		_code.Focus();
	}
}

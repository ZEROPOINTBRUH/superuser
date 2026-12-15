/// <summary>
/// The code editor's text: a multi-line text entry (selecting, pasting, the caret and scrolling to the caret are the
/// engine's own) that edits the way a code editor does when <see cref="IsCode"/>: Enter keeps the line's indent (one
/// more after a {, and a } typed on an empty line steps back), brackets and quotes close themselves (typing the closer
/// steps over it), Backspace between an empty pair takes both, Tab and Shift+Tab indent the selected lines, and the
/// common IDE keys (<see cref="SuperuserCodeLineEdits"/>): Ctrl+D duplicate, Ctrl+Shift+K delete, Alt+Up/Down move the
/// lines; Ctrl+Enter / Ctrl+Shift+Enter a new line below / above; Ctrl+X / Ctrl+C with nothing selected take the whole
/// line; Home to the first non-blank (again: the line's start), End; Ctrl+Left / Ctrl+Right by word (Shift selects);
/// Ctrl+Backspace / Ctrl+Delete by word; Ctrl+A all; Ctrl+Z undo, Ctrl+Y / Ctrl+Shift+Z redo (its own history,
/// <see cref="SuperuserCodeHistory"/>). Colours what it shows (<see cref="Paint"/>: a class per character, with bits
/// for underlined errors and marked matches). Keys the editor takes first go to <see cref="Keys"/> ("ctrl+f",
/// "escape", ...). Places are character offsets in <see cref="Source"/>.
/// </summary>
public sealed class SuperuserCodeEntry : Sandbox.UI.TextEntry
{
	/// <summary>Bits over a character's class in <see cref="Paint"/>: an error's underline, a find match, the current match or a matching bracket.</summary>
	public const int ErrorBit = 16;
	public const int MatchBit = 32;
	public const int CurrentBit = 64;

	public const string Indent = "\t";

	/// <summary>Code editing (indents, pairs); off for a one-line entry (find, replace) that only wants <see cref="Keys"/>.</summary>
	public bool IsCode { get; set; } = true;

	/// <summary>Gets each key with its modifiers ("ctrl+shift+f"); true when it took the key.</summary>
	public System.Func<string, bool> Keys { get; set; }

	/// <summary>The most characters a paste may make the text (0: <see cref="SuperuserUiLimits.MostCodeLength"/>); a longer paste is refused before the engine's entry gets it.</summary>
	public int MostLength { get; set; }

	/// <summary>Told the text of a refused paste.</summary>
	public System.Action<string> Refused { get; set; }

	Sandbox.UI.Label _label;
	SuperuserCodeHistory _history = new SuperuserCodeHistory();
	bool _swallowSpace;
	// Ctrl+Enter was taken: the line break the same key types next is not typed again
	bool _swallowNewLine;
	// An Escape went on up past it: the panels above blur the focus on the way, so it takes it back next tick
	bool _refocus;
	// The whole line Ctrl+C / Ctrl+X last put on the clipboard with nothing selected ("" for none)
	string _lineCopy = "";
	Dictionary<int, Sandbox.UI.Styles> _styles = new Dictionary<int, Sandbox.UI.Styles>();
	// The text's colour for each class a language's highlighter gives (0 plain; VS Code's Dark+ order)
	List<Color> _colours = new List<Color>();
	Color _error = new Color( 1f, 0.42f, 0.36f, 1f );
	Color _match = new Color( 0.98f, 0.69f, 0.01f, 0.28f );
	Color _current = new Color( 0.98f, 0.69f, 0.01f, 0.55f );

	public SuperuserCodeEntry()
	{
		AddClass( "code-entry" );
		foreach ( var child in Children )
		{
			if ( child is Sandbox.UI.Label label && child.HasClass( "content-label" ) ) _label = label;
		}
		var hexes = new List<string> { "#d4d4d4", "#569cd6", "#c586c0", "#b5cea8", "#ce9178", "#6a9955", "#dcdcaa", "#4ec9b0", "#9cdcfe", "#9cdcfe", "#4fc1ff", "#4fc1ff", "#d4d4d4" };
		foreach ( var hex in hexes ) _colours.Add( SuperuserColours.Parse( hex ) ?? Color.White );
		if ( _label is null ) return;
		_label.Tokenize = false;
		_label.SelectionColor = new Color( 0.16f, 0.37f, 0.77f, 0.55f );
	}

	/// <summary>How many classes <see cref="Paint"/> colours (0 to this less one; higher reads as 0).</summary>
	public int ClassCount => _colours.Count;

	/// <summary>Multi-line code: lines don't wrap.</summary>
	public void MakeCode()
	{
		Multiline = true;
		KeepLines();
	}

	// The entry sets its label to wrap when made multi-line; code scrolls sideways instead
	void KeepLines()
	{
		if ( _label is not null ) _label.Style.WhiteSpace = Sandbox.UI.WhiteSpace.Pre;
	}

	/// <summary>The whole text: what is saved, checked and searched.</summary>
	public string Source => _history.Text;

	/// <summary>Whether there is an edit to undo / redo (the entry's own history).</summary>
	public bool HasUndo => _history.CanUndo;
	public bool HasRedo => _history.CanRedo;

	public int CaretAt => Math.Clamp( CaretPosition, 0, Source.Length );

	/// <summary>The selection's first and last place (both the caret without one).</summary>
	public int SelectionFrom => _label is not null && _label.HasSelection() ? Math.Min( _label.SelectionStart, _label.SelectionEnd ) : CaretAt;
	public int SelectionTo => _label is not null && _label.HasSelection() ? Math.Max( _label.SelectionStart, _label.SelectionEnd ) : CaretAt;

	int Most => MostLength > 0 ? Math.Min( MostLength, SuperuserUiLimits.MostCodeLength ) : SuperuserUiLimits.MostCodeLength;

	/// <summary>Sets the whole text (cut at the most it may hold), the undo starting over.</summary>
	public void LoadText( string text )
	{
		text = Clean( text );
		if ( text.Length > Most ) text = text.Substring( 0, Most );
		_history.Load( text );
		ShowText();
		PutCaret( 0 );
		KeepLines();
	}

	// The entry shows the history's text (the engine's own undo is never used: its history is let go)
	void ShowText()
	{
		if ( (Text ?? "") != _history.Text ) Text = _history.Text;
		ClearUndoHistory();
	}

	/// <summary>Selects <paramref name="start"/> to <paramref name="end"/>, the caret at the end.</summary>
	public void SelectRange( int start, int end )
	{
		if ( _label is null ) return;
		start = Math.Clamp( start, 0, Source.Length );
		end = Math.Clamp( end, 0, Source.Length );
		_label.SetSelection( start, end );
		CaretPosition = end;
	}

	/// <summary>Puts the caret at <paramref name="at"/>, nothing selected.</summary>
	public void PutCaret( int at )
	{
		if ( _label is not null ) _label.SetSelection( 0, 0 );
		CaretPosition = Math.Clamp( at, 0, Source.Length );
	}

	/// <summary>Replaces <paramref name="start"/> to <paramref name="end"/> with <paramref name="text"/>, as one step undo takes back; refused (false) past the most it may hold.</summary>
	public bool ReplaceRange( int start, int end, string text )
	{
		text = Clean( text );
		start = Math.Clamp( start, 0, Source.Length );
		end = Math.Clamp( end, start, Source.Length );
		if ( Source.Length - (end - start) + text.Length > Most ) return false;
		_history.Edit( start, end, text, SuperuserCodeHistory.EditSingle, RealTime.Now );
		ShowText();
		PutCaret( start + text.Length );
		base.OnValueChanged();
		return true;
	}

	public void UndoStep() => Arrive( _history.Undo() );

	public void RedoStep() => Arrive( _history.Redo() );

	void Arrive( int caret )
	{
		if ( caret < 0 ) return;
		ShowText();
		PutCaret( caret );
		base.OnValueChanged();
	}

	/// <summary>The engine changed the shown text (typing, Backspace, Delete, a paste, a drop): the change goes into the history.</summary>
	public override void OnValueChanged()
	{
		_history.Become( Text ?? "", CaretPosition, RealTime.Now );
		base.OnValueChanged();
	}

	// Pasted text (Ctrl+V): line breaks as \n; a whole line copied with nothing selected goes in above the caret's line,
	// as an IDE does. A paste that would make the text longer than the most it may hold never reaches the engine's
	// entry (laying out a huge paste hangs the game)
	public override void OnPaste( string text )
	{
		text = Clean( text );
		if ( Source.Length - (SelectionTo - SelectionFrom) + text.Length > Most )
		{
			var refused = Refused;
			if ( refused is not null ) refused.Invoke( text );
			return;
		}

		if ( IsCode && _lineCopy != "" && text == _lineCopy && SelectionFrom == SelectionTo )
		{
			var at = CaretAt;
			var lineStart = SuperuserCodeText.LineStart( Source, at );
			if ( ReplaceRange( lineStart, lineStart, text ) ) PutCaret( at + text.Length );
			return;
		}

		base.OnPaste( text );
	}

	/// <summary>Makes the text <paramref name="text"/> as one undoable step, changing only what differs and keeping the caret near where it was.</summary>
	public void Rewrite( string text )
	{
		text = Clean( text );
		var now = Source;
		if ( now == text ) return;
		var caret = CaretAt;
		var most = Math.Min( now.Length, text.Length );
		var suffix = SuperuserCodeHistory.CommonSuffix( now, text, most );
		var prefix = SuperuserCodeHistory.CommonPrefix( now, text, most - suffix );
		if ( !ReplaceRange( prefix, now.Length - suffix, text.Substring( prefix, text.Length - suffix - prefix ) ) ) return;
		PutCaret( caret <= prefix ? caret : Math.Clamp( caret + text.Length - now.Length, 0, text.Length ) );
	}

	/// <summary>Where <paramref name="at"/> is drawn now, in screen pixels (a caret's box); empty before the text is laid out.</summary>
	public Rect RectAt( int at )
	{
		if ( _label is null || _label.Box.Rect.Width <= 0f ) return new Rect( 0, 0, 0, 0 );
		return _label.GetCaretRect( Math.Clamp( at, 0, Source.Length ) );
	}

	/// <summary>The place under <paramref name="screen"/> (screen pixels; the nearest on that line), or -1.</summary>
	public int OffsetAt( Vector2 screen ) => _label is null ? -1 : _label.GetCharacterAtScreenPosition( screen );

	/// <summary>
	/// Colours places <paramref name="from"/> on: <paramref name="keys"/> holds a class per character (0 to
	/// <see cref="ClassCount"/> less one) with <see cref="ErrorBit"/>, <see cref="MatchBit"/> and
	/// <see cref="CurrentBit"/> over it; the rest of the text stays plain. One style per look, made once.
	/// </summary>
	public void Paint( int[] keys, int from )
	{
		if ( _label is null ) return;
		_label.ClearStyleSpans();
		var length = Math.Min( keys.Length, Source.Length - from );
		var run = 0;
		for ( int i = 1; i <= length; i++ )
		{
			if ( i < length && keys[i] == keys[run] ) continue;
			_label.SetStyleSpan( from + run, from + i, StyleOf( keys[run] ) );
			run = i;
		}
	}

	/// <summary>How wide the text is laid out (screen pixels; the longest line).</summary>
	public float TextWidth => _label is null ? 0f : _label.Box.Rect.Width;

	Sandbox.UI.Styles StyleOf( int key )
	{
		if ( _styles.ContainsKey( key ) ) return _styles[key];
		var style = new Sandbox.UI.Styles();
		var kind = key & 15;
		style.FontColor = _colours[kind < _colours.Count ? kind : 0];
		if ( (key & ErrorBit) != 0 )
		{
			style.TextDecorationLine = Sandbox.UI.TextDecoration.Underline;
			style.TextDecorationColor = _error;
		}
		if ( (key & CurrentBit) != 0 ) style.BackgroundColor = _current;
		else if ( (key & MatchBit) != 0 ) style.BackgroundColor = _match;
		_styles[key] = style;
		return style;
	}

	/// <summary>
	/// The engine's Escape: offered to <see cref="Keys"/> as "onescape"; what they don't take goes on up (the menu's
	/// Esc backs out one level) with the focus kept, instead of the engine's entry blurring and swallowing it.
	/// </summary>
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		var keys = Keys;
		if ( keys is not null && keys.Invoke( "onescape" ) )
		{
			e.StopPropagation();
			SuperuserEscape.Take();
			return;
		}
		_refocus = true;
	}

	public override void Tick()
	{
		base.Tick();
		if ( !_refocus ) return;
		_refocus = false;
		if ( !HiddenAbove() ) Focus();
	}

	// Whether it or a panel above it is hidden (bounded walk)
	bool HiddenAbove()
	{
		Sandbox.UI.Panel at = this;
		for ( int level = 0; at is not null && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( at.HasClass( "hidden" ) ) return true;
			at = at.Parent;
		}
		return false;
	}

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		_swallowNewLine = false;
		var name = (e.HasCtrl ? "ctrl+" : "") + (e.HasAlt ? "alt+" : "") + (e.HasShift ? "shift+" : "") + e.Button;
		var keys = Keys;
		if ( keys is not null && keys.Invoke( name ) )
		{
			if ( e.Button == "space" ) _swallowSpace = true;
			e.StopPropagation = true;
			return;
		}
		if ( IsCode && !Disabled && !ReadOnly && CodeKey( e, name ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}

	// Tab, Backspace between a pair, the line keys and the moves; true when it took the key
	bool CodeKey( Sandbox.UI.ButtonEvent e, string name )
	{
		if ( e.Button == "tab" && !e.HasCtrl )
		{
			var from = SelectionFrom;
			var to = SelectionTo;
			if ( from == to && !e.HasShift ) ReplaceRange( from, to, Indent );
			else IndentLines( from, to, e.HasShift );
			return true;
		}
		if ( e.Button == "backspace" && !e.HasCtrl && SelectionFrom == SelectionTo && DeletePair() ) return true;
		return LineKey( name ) || MoveKey( name );
	}

	// The line operations, undo and redo
	bool LineKey( string name )
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var caret = CaretAt;
		switch ( name )
		{
			case "ctrl+d": Use( SuperuserCodeLineEdits.Duplicate( text, from, to ) ); return true;
			case "ctrl+shift+k": Use( SuperuserCodeLineEdits.Delete( text, from, to ) ); return true;
			case "alt+up": Use( SuperuserCodeLineEdits.Move( text, from, to, true ) ); return true;
			case "alt+down": Use( SuperuserCodeLineEdits.Move( text, from, to, false ) ); return true;
			case "ctrl+enter":
			case "ctrl+pad_enter":
				Use( SuperuserCodeLineEdits.NewLineBelow( text, caret, Indent ) );
				_swallowNewLine = true;
				return true;
			case "ctrl+shift+enter":
			case "ctrl+shift+pad_enter":
				Use( SuperuserCodeLineEdits.NewLineAbove( text, caret ) );
				_swallowNewLine = true;
				return true;
			case "ctrl+z": UndoStep(); return true;
			case "ctrl+y":
			case "ctrl+shift+z": RedoStep(); return true;
			case "ctrl+backspace": Use( SuperuserCodeLineEdits.DeleteWordLeft( text, from, to ) ); return true;
			case "ctrl+delete": Use( SuperuserCodeLineEdits.DeleteWordRight( text, from, to ) ); return true;
		}
		return false;
	}

	// Caret moves and selections the engine's entry doesn't do the IDE way
	bool MoveKey( string name )
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var caret = CaretAt;
		switch ( name )
		{
			case "ctrl+a": SelectRange( 0, text.Length ); return true;
			case "home": PutCaret( SuperuserCodeLineEdits.SmartHome( text, caret ) ); return true;
			case "shift+home": Extend( SuperuserCodeLineEdits.SmartHome( text, caret ) ); return true;
			case "end": PutCaret( SuperuserCodeText.LineEnd( text, caret ) ); return true;
			case "shift+end": Extend( SuperuserCodeText.LineEnd( text, caret ) ); return true;
			case "ctrl+left": PutCaret( to > from ? from : SuperuserCodeLineEdits.WordLeft( text, caret ) ); return true;
			case "ctrl+right": PutCaret( to > from ? to : SuperuserCodeLineEdits.WordRight( text, caret ) ); return true;
			case "ctrl+shift+left": Extend( SuperuserCodeLineEdits.WordLeft( text, caret ) ); return true;
			case "ctrl+shift+right": Extend( SuperuserCodeLineEdits.WordRight( text, caret ) ); return true;
		}
		return false;
	}

	// A line operation as one undo step, then its selection (or caret)
	void Use( SuperuserCodeLineEdit edit )
	{
		if ( edit is null ) return;
		if ( !ReplaceRange( edit.Start, edit.End, edit.Text ) ) return;
		if ( edit.SelectFrom == edit.SelectTo ) PutCaret( edit.SelectFrom );
		else SelectRange( edit.SelectFrom, edit.SelectTo );
	}

	// Shift with a caret move: the selection from where it was anchored to `at`
	void Extend( int at )
	{
		var from = SelectionFrom;
		var to = SelectionTo;
		var anchor = from == to ? CaretAt : CaretAt == from ? to : from;
		if ( anchor == at ) PutCaret( at );
		else SelectRange( anchor, at );
	}

	// Ctrl+C / Ctrl+X: the selection; with nothing selected, the whole line with its newline; a cut takes it out as one undo step
	public override string GetClipboardValue( bool cut )
	{
		var from = SelectionFrom;
		var to = SelectionTo;
		if ( !IsCode )
		{
			_lineCopy = "";
			return base.GetClipboardValue( cut );
		}

		var text = Source;
		if ( to > from )
		{
			_lineCopy = "";
			var part = text.Substring( from, to - from );
			if ( cut && !Disabled && !ReadOnly ) ReplaceRange( from, to, "" );
			return part;
		}

		var line = SuperuserCodeLineEdits.WholeLines( text, from, to );
		_lineCopy = line;
		if ( cut && !Disabled && !ReadOnly ) Use( SuperuserCodeLineEdits.Cut( text, CaretAt ) );
		return line;
	}

	/// <summary>The code's text size and line height (UI units), for the editor's zoom.</summary>
	public void SetTextSize( float size, float line )
	{
		Style.FontSize = Sandbox.UI.Length.Pixels( size );
		if ( _label is null ) return;
		_label.Style.FontSize = Sandbox.UI.Length.Pixels( size );
		_label.Style.LineHeight = Sandbox.UI.Length.Pixels( line );
	}

	public override void OnKeyTyped( char k )
	{
		var swallowSpace = _swallowSpace;
		_swallowSpace = false;
		if ( swallowSpace && k == ' ' ) return;
		if ( _swallowNewLine && (k == '\n' || k == '\r') )
		{
			_swallowNewLine = false;
			return;
		}

		// Characters a held Ctrl types (Ctrl+Backspace's DEL, Ctrl+D's 0x04, …) are not text
		if ( k == (char)127 || (k < ' ' && k != '\n' && k != '\r' && k != '\t') ) return;
		if ( Source.Length >= Most && SelectionFrom == SelectionTo ) return;
		if ( !IsCode || Disabled || ReadOnly )
		{
			base.OnKeyTyped( k );
			return;
		}

		if ( k == '\r' ) k = '\n';
		if ( k == '\n' )
		{
			NewLine();
			return;
		}
		if ( TypePaired( k ) ) return;
		base.OnKeyTyped( k );
	}

	// Enter: the line's indent, one more after {, and a } right after the caret goes to its own line
	void NewLine()
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var indent = SuperuserCodeText.Indentation( text, from );
		var opens = SuperuserCodeText.Before( text, from ) == '{';
		var after = to < text.Length ? text[to] : '\0';
		if ( opens && after == '}' )
		{
			if ( ReplaceRange( from, to, "\n" + indent + Indent + "\n" + indent ) ) PutCaret( from + 1 + indent.Length + Indent.Length );
			return;
		}
		ReplaceRange( from, to, "\n" + indent + (opens ? Indent : "") );
	}

	// ( [ { " close themselves; a closer typed before the same closer steps over it; a } on an empty line steps back
	bool TypePaired( char k )
	{
		var text = Source;
		var from = SelectionFrom;
		var to = SelectionTo;
		var next = to < text.Length ? text[to] : '\0';
		if ( from == to && (k == ')' || k == ']' || k == '}' || k == '"') && next == k )
		{
			PutCaret( to + 1 );
			return true;
		}
		if ( k == '}' && from == to ) return StepBack( text, from );

		var close = k == '(' ? ")" : k == '[' ? "]" : k == '{' ? "}" : k == '"' ? "\"" : "";
		if ( close == "" ) return false;

		// Only before a space, a closer or the end of the line, and a quote only when it doesn't end a text
		var free = next == '\0' || next == ' ' || next == '\t' || next == '\n' || next == ')' || next == ']' || next == '}' || next == ';' || next == ',';
		if ( !free || from != to ) return false;
		if ( k == '"' && from > 0 && SuperuserCodeText.IsWordCharacter( text[from - 1] ) ) return false;
		if ( ReplaceRange( from, to, k.ToString() + close ) ) PutCaret( from + 1 );
		return true;
	}

	// A } typed on a line of only indentation takes one indent back
	bool StepBack( string text, int at )
	{
		var start = SuperuserCodeText.LineStart( text, at );
		var before = text.Substring( start, at - start );
		if ( before.Length == 0 || before.Trim().Length != 0 || !before.EndsWith( Indent ) ) return false;
		ReplaceRange( at - Indent.Length, at, "}" );
		return true;
	}

	// Backspace between an empty pair takes both
	bool DeletePair()
	{
		var text = Source;
		var at = CaretAt;
		if ( at <= 0 || at >= text.Length ) return false;
		var pair = text.Substring( at - 1, 2 );
		if ( pair != "()" && pair != "[]" && pair != "{}" && pair != "\"\"" ) return false;
		ReplaceRange( at - 1, at + 1, "" );
		return true;
	}

	// Tab / Shift+Tab over a selection: every line in it one indent in or out
	void IndentLines( int from, int to, bool outdent )
	{
		var text = Source;
		var first = SuperuserCodeText.LineStart( text, from );
		var lastEnd = SuperuserCodeText.LineEnd( text, to > from && to > 0 && text[to - 1] == '\n' ? to - 1 : to );
		var lines = text.Substring( first, lastEnd - first ).Split( '\n' );
		var result = new System.Text.StringBuilder();
		for ( int i = 0; i < lines.Length; i++ )
		{
			if ( i > 0 ) result.Append( '\n' );
			var line = lines[i];
			if ( !outdent ) result.Append( line.Length > 0 ? Indent + line : line );
			else if ( line.StartsWith( "\t" ) ) result.Append( line.Substring( 1 ) );
			else if ( line.StartsWith( "    " ) ) result.Append( line.Substring( 4 ) );
			else result.Append( line.TrimStart( ' ' ) );
		}

		var written = result.ToString();
		if ( ReplaceRange( first, lastEnd, written ) ) SelectRange( first, first + written.Length );
	}

	static string Clean( string text ) => (text ?? "").Replace( "\r\n", "\n" ).Replace( '\r', '\n' );
}

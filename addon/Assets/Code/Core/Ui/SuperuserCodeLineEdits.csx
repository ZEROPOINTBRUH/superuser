/// <summary>
/// The code editor's line and word operations, engine-free: each takes the text and the selection (from ≤ to; both the
/// caret without one) and returns a <see cref="SuperuserCodeLineEdit"/> (null when there is nothing to do). The lines of a
/// selection are every line it touches, except a last line it only reaches the start of.
/// - <see cref="Duplicate"/> (Ctrl+D), <see cref="Delete"/> (Ctrl+Shift+K), <see cref="Move"/> (Alt+↑ / Alt+↓),
///   <see cref="NewLineBelow"/> / <see cref="NewLineAbove"/> (Ctrl+Enter / Ctrl+Shift+Enter), <see cref="Cut"/> and
///   <see cref="WholeLines"/> (Ctrl+X / Ctrl+C with nothing selected: the whole line).
/// - Places: <see cref="SmartHome"/> (Home: the line's first non-blank, again: its start), <see cref="WordLeft"/> /
///   <see cref="WordRight"/> (Ctrl+← / Ctrl+→), <see cref="DeleteWordLeft"/> / <see cref="DeleteWordRight"/>
///   (Ctrl+Backspace / Ctrl+Delete).
/// </summary>
public static class SuperuserCodeLineEdits
{
	/// <summary>Where the lines of from..to start and end (the end before its newline).</summary>
	static int BlockStart( string text, int from ) => SuperuserCodeText.LineStart( text, from );

	static int BlockEnd( string text, int from, int to )
	{
		var last = to > from && text[to - 1] == '\n' ? to - 1 : to;
		return SuperuserCodeText.LineEnd( text, last );
	}

	static SuperuserCodeLineEdit Edit( int start, int end, string with, int selectFrom, int selectTo )
	{
		var edit = new SuperuserCodeLineEdit();
		edit.Start = start;
		edit.End = end;
		edit.Text = with;
		edit.SelectFrom = selectFrom;
		edit.SelectTo = selectTo;
		return edit;
	}

	/// <summary>The lines copied under themselves; the selection moves onto the copy.</summary>
	public static SuperuserCodeLineEdit Duplicate( string text, int from, int to )
	{
		var start = BlockStart( text, from );
		var end = BlockEnd( text, from, to );
		var block = text.Substring( start, end - start );
		var shift = block.Length + 1;
		return Edit( end, end, "\n" + block, from + shift, to + shift );
	}

	/// <summary>The lines taken out with their newline; the caret at the start of the line that takes their place.</summary>
	public static SuperuserCodeLineEdit Delete( string text, int from, int to )
	{
		var start = BlockStart( text, from );
		var end = BlockEnd( text, from, to );
		if ( end < text.Length ) return Edit( start, end + 1, "", start, start );
		if ( start > 0 )
		{
			var before = SuperuserCodeText.LineStart( text, start - 1 );
			return Edit( start - 1, end, "", before, before );
		}
		return text.Length == 0 ? null : Edit( 0, end, "", 0, 0 );
	}

	/// <summary>The lines moved one line up (or down) past their neighbour; null at the top (bottom). The selection moves with them.</summary>
	public static SuperuserCodeLineEdit Move( string text, int from, int to, bool up )
	{
		var start = BlockStart( text, from );
		var end = BlockEnd( text, from, to );
		var block = text.Substring( start, end - start );
		if ( up )
		{
			if ( start == 0 ) return null;
			var aboveStart = SuperuserCodeText.LineStart( text, start - 1 );
			var above = text.Substring( aboveStart, start - 1 - aboveStart );
			var shift = start - aboveStart;
			return Edit( aboveStart, end, block + "\n" + above, from - shift, to - shift );
		}

		if ( end >= text.Length ) return null;
		var belowEnd = SuperuserCodeText.LineEnd( text, end + 1 );
		var below = text.Substring( end + 1, belowEnd - end - 1 );
		var down = below.Length + 1;
		return Edit( start, belowEnd, below + "\n" + block, from + down, to + down );
	}

	/// <summary>A new line under the caret's line with its indent (one more after a {), the caret on it.</summary>
	public static SuperuserCodeLineEdit NewLineBelow( string text, int at, string indentUnit )
	{
		var end = SuperuserCodeText.LineEnd( text, at );
		var indent = SuperuserCodeText.Indentation( text, at );
		if ( SuperuserCodeText.Before( text, end ) == '{' && end > SuperuserCodeText.LineStart( text, at ) ) indent += indentUnit;
		var caret = end + 1 + indent.Length;
		return Edit( end, end, "\n" + indent, caret, caret );
	}

	/// <summary>A new line over the caret's line with its indent, the caret on it.</summary>
	public static SuperuserCodeLineEdit NewLineAbove( string text, int at )
	{
		var start = SuperuserCodeText.LineStart( text, at );
		var indent = SuperuserCodeText.Indentation( text, at );
		var caret = start + indent.Length;
		return Edit( start, start, indent + "\n", caret, caret );
	}

	/// <summary>The whole lines of from..to with their newline (what Ctrl+C copies with nothing selected).</summary>
	public static string WholeLines( string text, int from, int to )
	{
		var start = BlockStart( text, from );
		var end = BlockEnd( text, from, to );
		return text.Substring( start, end - start ) + "\n";
	}

	/// <summary>Ctrl+X with nothing selected: the caret's line taken out (as <see cref="Delete"/>).</summary>
	public static SuperuserCodeLineEdit Cut( string text, int at ) => Delete( text, at, at );

	/// <summary>Home: the line's first non-blank character, or its start when the caret is there already (or before it).</summary>
	public static int SmartHome( string text, int at )
	{
		var start = SuperuserCodeText.LineStart( text, at );
		var first = start + SuperuserCodeText.Indentation( text, at ).Length;
		return at == first ? start : first;
	}

	/// <summary>Ctrl+←: the start of the word (or run of signs) before the caret, past blanks; a line's start stops it.</summary>
	public static int WordLeft( string text, int at )
	{
		var i = Math.Clamp( at, 0, text.Length );
		if ( i > 0 && text[i - 1] == '\n' ) return i - 1;
		while ( i > 0 && (text[i - 1] == ' ' || text[i - 1] == '\t') ) i--;
		if ( i == 0 || text[i - 1] == '\n' ) return i;
		var word = SuperuserCodeText.IsWordCharacter( text[i - 1] );
		while ( i > 0 && !IsBlank( text[i - 1] ) && SuperuserCodeText.IsWordCharacter( text[i - 1] ) == word ) i--;
		return i;
	}

	/// <summary>Ctrl+→: the end of the word (or run of signs) after the caret, past blanks; a line's end stops it.</summary>
	public static int WordRight( string text, int at )
	{
		var i = Math.Clamp( at, 0, text.Length );
		if ( i < text.Length && text[i] == '\n' ) return i + 1;
		while ( i < text.Length && (text[i] == ' ' || text[i] == '\t') ) i++;
		if ( i == text.Length || text[i] == '\n' ) return i;
		var word = SuperuserCodeText.IsWordCharacter( text[i] );
		while ( i < text.Length && !IsBlank( text[i] ) && SuperuserCodeText.IsWordCharacter( text[i] ) == word ) i++;
		return i;
	}

	/// <summary>Ctrl+Backspace: the selection, else back to <see cref="WordLeft"/>.</summary>
	public static SuperuserCodeLineEdit DeleteWordLeft( string text, int from, int to )
	{
		if ( to > from ) return Edit( from, to, "", from, from );
		var left = WordLeft( text, from );
		return left == from ? null : Edit( left, from, "", left, left );
	}

	/// <summary>Ctrl+Delete: the selection, else on to <see cref="WordRight"/>.</summary>
	public static SuperuserCodeLineEdit DeleteWordRight( string text, int from, int to )
	{
		if ( to > from ) return Edit( from, to, "", from, from );
		var right = WordRight( text, from );
		return right == from ? null : Edit( from, right, "", from, from );
	}

	static bool IsBlank( char c ) => c == ' ' || c == '\t' || c == '\n';
}

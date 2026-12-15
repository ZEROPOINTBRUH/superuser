/// <summary>
/// The code editor's text and its own undo history, engine-free. Every step keeps the whole text before it (at most
/// <see cref="MostSteps"/>); a run of typed or deleted characters within a second joins into one step. Diffs use
/// native compares (a binary search over <c>string.CompareOrdinal</c>), never a loop a character.
/// </summary>
public sealed class SuperuserCodeHistory
{
	/// <summary>Edit kinds: one step each, or a run of typed / deleted characters joined into one.</summary>
	public const int EditSingle = 0;
	public const int EditTyping = 1;
	public const int EditDeleting = 2;
	public const int MostSteps = 100;
	const float RunSeconds = 1f;

	List<string> _undo = new List<string>();
	List<string> _redo = new List<string>();
	int _runKind = EditSingle;
	int _runAt = -1;
	float _runTime = -100f;

	/// <summary>The text now.</summary>
	public string Text { get; private set; } = "";

	public bool CanUndo => _undo.Count > 0;
	public bool CanRedo => _redo.Count > 0;

	/// <summary>A new text with no history.</summary>
	public void Load( string text )
	{
		Text = text ?? "";
		_undo.Clear();
		_redo.Clear();
		_runKind = EditSingle;
	}

	/// <summary>Replaces <paramref name="start"/> to <paramref name="end"/> with <paramref name="with"/> as an edit of <paramref name="kind"/> at <paramref name="now"/> (seconds).</summary>
	public void Edit( int start, int end, string with, int kind, float now )
	{
		start = Math.Clamp( start, 0, Text.Length );
		end = Math.Clamp( end, start, Text.Length );
		Remember( kind, start, now );
		Text = Text.Substring( 0, start ) + (with ?? "") + Text.Substring( end );
	}

	/// <summary>
	/// The entry now shows <paramref name="shown"/> with the caret at <paramref name="caret"/> (typing, a paste, a drop):
	/// taken in as the one span that differs, a single typed or deleted character joining the run before it.
	/// </summary>
	public void Become( string shown, int caret, float now )
	{
		shown = shown ?? "";
		var old = Text;
		if ( shown == old ) return;
		caret = Math.Clamp( caret, 0, shown.Length );
		var suffix = CommonSuffix( old, shown, Math.Min( old.Length, shown.Length - caret ) );
		var prefix = CommonPrefix( old, shown, Math.Min( old.Length, shown.Length ) - suffix );
		var to = old.Length - suffix;
		var text = shown.Substring( prefix, shown.Length - suffix - prefix );
		var kind = EditSingle;
		if ( to == prefix && text.Length == 1 && text[0] != ' ' && text[0] != '\n' && text[0] != '\t' ) kind = EditTyping;
		else if ( to == prefix + 1 && text.Length == 0 ) kind = EditDeleting;
		Edit( prefix, to, text, kind, now );
	}

	void Remember( int kind, int at, float now )
	{
		_redo.Clear();
		var joins = kind != EditSingle && kind == _runKind && now - _runTime < RunSeconds && Math.Abs( at - _runAt ) <= 1 && _undo.Count > 0;
		_runKind = kind;
		_runAt = kind == EditTyping ? at + 1 : at;
		_runTime = now;
		if ( joins ) return;
		_undo.Add( Text );
		if ( _undo.Count > MostSteps ) _undo.RemoveAt( 0 );
	}

	/// <summary>Undoes the last step; the caret's place after it (the end of what came back), or -1 with nothing to undo.</summary>
	public int Undo()
	{
		if ( _undo.Count == 0 ) return -1;
		var back = _undo[_undo.Count - 1];
		_undo.RemoveAt( _undo.Count - 1 );
		_redo.Add( Text );
		_runKind = EditSingle;
		return Arrive( back );
	}

	/// <summary>Redoes the last undone step; the caret's place after it, or -1 with nothing to redo.</summary>
	public int Redo()
	{
		if ( _redo.Count == 0 ) return -1;
		var again = _redo[_redo.Count - 1];
		_redo.RemoveAt( _redo.Count - 1 );
		_undo.Add( Text );
		_runKind = EditSingle;
		return Arrive( again );
	}

	// The text becomes `text`; the caret goes to the end of the span that differs
	int Arrive( string text )
	{
		var suffix = CommonSuffix( Text, text, Math.Min( Text.Length, text.Length ) );
		Text = text;
		return text.Length - suffix;
	}

	/// <summary>How many characters <paramref name="a"/> and <paramref name="b"/> share from the start, at most <paramref name="most"/>.</summary>
	public static int CommonPrefix( string a, string b, int most )
	{
		var low = 0;
		var high = Math.Max( 0, Math.Min( most, Math.Min( a.Length, b.Length ) ) );
		while ( low < high )
		{
			var mid = (low + high + 1) / 2;
			if ( string.CompareOrdinal( a, 0, b, 0, mid ) == 0 ) low = mid;
			else high = mid - 1;
		}
		return low;
	}

	/// <summary>How many characters <paramref name="a"/> and <paramref name="b"/> share at the end, at most <paramref name="most"/>.</summary>
	public static int CommonSuffix( string a, string b, int most )
	{
		var low = 0;
		var high = Math.Max( 0, Math.Min( most, Math.Min( a.Length, b.Length ) ) );
		while ( low < high )
		{
			var mid = (low + high + 1) / 2;
			if ( string.CompareOrdinal( a, a.Length - mid, b, b.Length - mid, mid ) == 0 ) low = mid;
			else high = mid - 1;
		}
		return low;
	}
}

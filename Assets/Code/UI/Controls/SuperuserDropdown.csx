/// <summary>
/// A dropdown: its value in a filled well (28px, no outline, no underline) with a 12px chevron at the right edge; the
/// well lifts a tone under the mouse and while open, the chevron turned over. A long value ends in an ellipsis, the
/// whole in its tooltip. Its list is a raised surface 4px below the well (above when there's no room), fading in and
/// sliding 4px (100ms), placed so each row's text starts exactly under the closed value, at most 480 by 400, on the
/// root so nothing clips it:
/// - rows 28px; under the mouse or the keys a tone lighter; the picked one in full text at a heavier weight; a
///   choice's secondary text (<see cref="AddWithHint"/>) right-aligned and dimmer; group headings
///   (<see cref="AddGroup"/>) in mono capitals; it scrolls (superuser-scroll) and keeps the highlighted row in view;
/// - eight choices or more: a search well on top that filters as you type, the typed letters in full text, and your
///   recent choices pinned under "Recent"; fewer: typing a letter jumps to the next choice starting with it;
/// - keyboard: Up and Down move, Enter picks, Escape closes (Escape closes the top layer).
/// Gothic by default; <see cref="Mono"/> in a property row (its values are mono). Values are strings. Prefer
/// <see cref="SuperuserSegmented"/> for five choices or fewer.
/// </summary>
public sealed class SuperuserDropdown : Sandbox.UI.Panel
{
	const int SearchFrom = 8;
	const int MostRecent = 3;
	// How far the list stands out past the control on each side: its 1px outline, 4px inside and a row's 8px less the
	// well's own 8px, so a row's text starts where the closed value does (UI pixels; trued once laid out by Align)
	const float Indent = 5f;

	Sandbox.UI.Panel _field;
	Sandbox.UI.Label _text;
	List<string> _values = new List<string>();
	List<string> _labels = new List<string>();
	List<string> _hints = new List<string>();
	// Each choice's group heading ("" when it doesn't start a group), and the heading the next choice added starts
	List<string> _groups = new List<string>();
	string _nextGroup = "";
	List<string> _recent = new List<string>();

	SuperuserPopover _popover;
	Sandbox.UI.Panel _list;
	SuperuserTextField _search;
	string _query = "";
	string _typed = "";
	// The rows shown in the open list and their values, in order
	List<Sandbox.UI.Panel> _rows = new List<Sandbox.UI.Panel>();
	List<string> _rowValues = new List<string>();
	List<string> _rowLabels = new List<string>();
	int _highlight = -1;
	// Whether the open list's indent has been trued against what was drawn (once per opening)
	bool _aligned;

	public string Value { get; private set; } = "";

	/// <summary>The value Reset puts back.</summary>
	public string Default { get; set; } = "";

	/// <summary>Called with the new value when you pick one.</summary>
	public System.Action<string> Changed { get; set; }

	/// <summary>Called when it opens, so the owner can close any other.</summary>
	public System.Action<SuperuserDropdown> Opened { get; set; }

	public bool IsOpen => _popover is not null && _popover.IsOpen;

	/// <summary>Its value and list in mono type (a property row's values are mono); Gothic otherwise.</summary>
	public bool Mono
	{
		get => HasClass( "mono" );
		set => SetClass( "mono", value );
	}

	public SuperuserDropdown()
	{
		AddClass( "superuser-dropdown" );

		_field = AddChild<Sandbox.UI.Panel>( "field" );
		_text = _field.AddChild( new Sandbox.UI.Label( "" ) );
		_text.AddClass( "text" );
		SuperuserIcons.Add( _field, "chevron-down" ).AddClass( "chevron" );
		_field.AddEventListener( "onclick", Toggle );
	}

	public void Add( string value, string label )
	{
		AddWithHint( value, label, "" );
	}

	/// <summary>A choice with secondary text (a hint or a shortcut) shown right-aligned in its row.</summary>
	public void AddWithHint( string value, string label, string hint )
	{
		_values.Add( value );
		_labels.Add( label );
		_hints.Add( hint ?? "" );
		_groups.Add( _nextGroup );
		_nextGroup = "";
		Show();
	}

	/// <summary>Starts a group: the choices added next sit under <paramref name="title"/> (mono capitals) in the list.</summary>
	public void AddGroup( string title )
	{
		_nextGroup = title ?? "";
	}

	/// <summary>Takes every choice away (to list others).</summary>
	public void ClearChoices()
	{
		Close();
		_values.Clear();
		_labels.Clear();
		_hints.Clear();
		_groups.Clear();
		_nextGroup = "";
		_recent.Clear();
		Show();
	}

	/// <summary>Shows a value; <paramref name="notify"/> also tells <see cref="Changed"/>.</summary>
	public void Set( string value, bool notify )
	{
		Value = value;
		Show();
		var changed = Changed;
		if ( notify && changed is not null ) changed( value );
	}

	/// <summary>Opens its list, as a click on it does (nothing when open).</summary>
	public void Open()
	{
		if ( !IsOpen ) Toggle();
	}

	public void Close()
	{
		if ( IsOpen ) _popover.Close();
		_popover = null;
		RemoveClass( "open" );
	}

	void Toggle()
	{
		if ( IsOpen )
		{
			Close();
			return;
		}

		_popover = SuperuserPopover.Below( _field );
		_popover.AddClass( "dropdown-popover" );
		_popover.SetClass( "mono", Mono );
		// Straight under its well (above when there's no room), 4px below it. It reaches Indent past the control on each
		// side, so a row's text starts exactly where the closed value does, and is at least that wide; longer choices
		// widen it up to 480
		_popover.Gap = 4f;
		_popover.Indent = Indent;
		_aligned = false;
		_popover.Style.MinWidth = Sandbox.UI.Length.Pixels( _field.Box.Rect.Width * ScaleFromScreen + Indent * 2f );
		System.Func<string, bool> keys = Key;
		_popover.Keys = keys;
		System.Action closed = () => RemoveClass( "open" );
		_popover.Layer.Closed = closed;
		AddClass( "open" );

		_search = null;
		_query = "";
		_typed = "";
		if ( _values.Count >= SearchFrom )
		{
			var field = _popover.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
			SuperuserIcons.Add( field, "search" );
			_search = field.AddChild( new SuperuserTextField() );
			_search.AddClass( "superuser-search" );
			_search.Placeholder = "Type to filter";
			_search.Keys = keys;
		}
		_list = _popover.AddChild<Sandbox.UI.Panel>( "dropdown-list superuser-scroll" );
		Rebuild();
		if ( _search is not null ) _search.Focus();
		else
		{
			_popover.AcceptsFocus = true;
			_popover.Focus();
		}

		var opened = Opened;
		if ( opened is not null ) opened( this );
	}

	// The list for the current search: recent picks first (when it's long and nothing is typed), then every match
	void Rebuild()
	{
		_list.DeleteChildren( true );
		_rows.Clear();
		_rowValues.Clear();
		_rowLabels.Clear();

		if ( _query == "" && _values.Count >= SearchFrom && _recent.Count > 0 )
		{
			_list.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Recent" ) ) ).AddClass( "list-heading" );
			foreach ( var value in _recent )
			{
				var i = _values.IndexOf( value );
				if ( i >= 0 ) Row( i );
			}
			_list.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "All" ) ) ).AddClass( "list-heading" );
		}

		for ( int i = 0; i < _values.Count; i++ )
		{
			if ( _query != "" && !_labels[i].ToLowerInvariant().Contains( _query ) ) continue;
			// A group's heading before its first choice (while nothing is typed)
			if ( _query == "" && _groups[i] != "" ) _list.AddChild( new Sandbox.UI.Label( _groups[i] ) ).AddClass( "list-heading" );
			Row( i );
		}

		if ( _rows.Count == 0 ) _list.AddChild( new Sandbox.UI.Label( SuperuserLocale.Format( "No matches for \"{0}\"", _query, null, null ) ) ).AddClass( "list-empty" );

		_highlight = _rowValues.IndexOf( Value );
		if ( _highlight < 0 && _rows.Count > 0 && _query != "" ) _highlight = 0;
		Highlight();
	}

	void Row( int index )
	{
		var value = _values[index];
		var label = _labels[index];
		var row = _list.AddChild<Sandbox.UI.Panel>( "option" );
		row.SetClass( "selected", value == Value );
		// Its text in pieces round the typed letters: the whole text is the tooltip when the last piece is cut
		var texts = row.AddChild<Sandbox.UI.Panel>( "option-texts" );
		texts.AddClass( "superuser-clip-joined" );

		// The typed letters in full text
		var cjk = SuperuserLocale.HasCjkCharacters( label );
		var at = _query == "" ? -1 : label.ToLowerInvariant().IndexOf( _query );
		if ( at < 0 ) AddOptionPiece( texts, label, false, cjk );
		else
		{
			if ( at > 0 ) AddOptionPiece( texts, label.Substring( 0, at ), false, cjk );
			AddOptionPiece( texts, label.Substring( at, _query.Length ), true, cjk );
			var end = at + _query.Length;
			if ( end < label.Length ) AddOptionPiece( texts, label.Substring( end ), false, cjk );
		}
		if ( _hints[index] != "" ) row.AddChild( new Sandbox.UI.Label( _hints[index] ) ).AddClass( "option-hint" );

		System.Action pick = () => Pick( value );
		row.AddEventListener( "onclick", pick );
		_rows.Add( row );
		_rowValues.Add( value );
		_rowLabels.Add( label );
	}

	void Highlight()
	{
		for ( int i = 0; i < _rows.Count; i++ ) _rows[i].SetClass( "highlight", i == _highlight );
		if ( _highlight >= 0 && _highlight < _rows.Count ) ScrollToRow( _rows[_highlight] );
	}

	// Keeps a row inside the list's view
	void ScrollToRow( Sandbox.UI.Panel row )
	{
		var view = _list.Box.Rect;
		var rect = row.Box.Rect;
		if ( view.Height <= 0f ) return;
		var offset = _list.ScrollOffset;
		if ( rect.Top < view.Top ) offset.y -= view.Top - rect.Top;
		else if ( rect.Bottom > view.Bottom ) offset.y += rect.Bottom - view.Bottom;
		else return;
		_list.ScrollOffset = offset;
	}

	void Pick( string value )
	{
		Close();
		_recent.Remove( value );
		_recent.Insert( 0, value );
		if ( _recent.Count > MostRecent ) _recent.RemoveRange( MostRecent, _recent.Count - MostRecent );
		if ( value != Value ) Set( value, true );
	}

	static void AddOptionPiece( Sandbox.UI.Panel texts, string piece, bool match, bool cjk )
	{
		var item = texts.AddChild( new Sandbox.UI.Label( piece ) );
		item.AddClass( match ? "option-text match" : "option-text" );
		if ( cjk ) item.AddClass( "superuser-cjk" );
	}

	void Show()
	{
		var picked = _values.IndexOf( Value );
		// Cut with an ellipsis when long: SuperuserTooltip shows the whole on hover
		var shown = picked >= 0 ? _labels[picked] : Value;
		_text.Text = shown;
		_text.SetClass( "superuser-cjk", SuperuserLocale.HasCjkCharacters( shown ) );
	}

	/// <summary>Up, Down, Enter and (without a search field) a letter to jump to, while its list is open; true when it used the key.</summary>
	public bool Key( string button )
	{
		if ( !IsOpen ) return false;
		if ( _search is null && button.Length == 1 && char.IsLetterOrDigit( button[0] ) )
		{
			Jump( button[0] );
			return true;
		}
		if ( button == "down" || button == "up" )
		{
			if ( _rows.Count == 0 ) return true;
			_highlight = button == "down" ? Math.Min( _highlight + 1, _rows.Count - 1 ) : Math.Max( _highlight - 1, 0 );
			Highlight();
			return true;
		}
		if ( button == "enter" || button == "return" || button == "keypadenter" )
		{
			if ( _highlight >= 0 && _highlight < _rowValues.Count ) Pick( _rowValues[_highlight] );
			return true;
		}
		return false;
	}

	// The next row after the highlighted one whose label starts with `letter` (round to the top)
	void Jump( char letter )
	{
		var wanted = char.ToLowerInvariant( letter );
		for ( int step = 1; step <= _rows.Count; step++ )
		{
			var i = (_highlight + step + _rows.Count) % _rows.Count;
			var label = _rowLabels[i];
			if ( label.Length == 0 || char.ToLowerInvariant( label[0] ) != wanted ) continue;
			_highlight = i;
			Highlight();
			return;
		}
	}

	// Once the open list is laid out: sets its indent to exactly how far its first row's text stands in from its own
	// left edge (the engine rounds the frame, padding and row inset to whole screen pixels at each UI scale), less how
	// far the closed value stands in from the control's, so the two line up. Measured within the list (and within the
	// control), never against where the list stands: on the frame it is placed its rows still sit where the last
	// layout put them. The popover places it again with the new indent
	void Align()
	{
		if ( _aligned || _rows.Count == 0 || !_popover.HasClass( "placed" ) ) return;
		var texts = _rows[0].ChildrenCount > 0 ? _rows[0].GetChild( 0, false ) : null;
		var first = texts is not null && texts.ChildrenCount > 0 ? texts.GetChild( 0, false ) : null;
		var list = _popover.Box.Rect;
		if ( first is null || first.Box.Rect.Width <= 0f || list.Width <= 0f || _text.Box.Rect.Width <= 0f ) return;
		var inside = first.Box.Rect.Left - list.Left;
		// Not laid out inside the list yet (its rows still at the layer's corner): next frame
		if ( inside <= 0f || inside > list.Width * 0.5f ) return;
		_aligned = true;
		var indent = (inside - (_text.Box.Rect.Left - _field.Box.Rect.Left)) * ScaleFromScreen;
		if ( indent > 0f && MathF.Abs( indent - _popover.Indent ) >= 0.5f ) _popover.Indent = indent;
	}

	public override void Tick()
	{
		base.Tick();
		if ( !IsOpen )
		{
			if ( HasClass( "open" ) ) RemoveClass( "open" );
			return;
		}

		Align();

		// Keys typed in the open list: the popover (or its search field) has the keyboard
		if ( _search is null ) return;
		var typed = _search.Text ?? "";
		if ( typed == _typed ) return;
		_typed = typed;
		_query = typed.Trim().ToLowerInvariant();
		Rebuild();
	}
}

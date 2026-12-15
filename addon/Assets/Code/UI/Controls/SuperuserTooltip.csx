/// <summary>
/// The admin UI's tooltips (one per Superuser root, ticked by it with <see cref="Follow"/>). The engine still decides when one is due (a panel's <c>Tooltip</c>, its delay, a press calling
/// it off) and builds it on the screen's root, outside the menu's themed panel, where none of the menu's styles reach
/// and its placement can run off the screen. Each frame this hides that one (any panel's in the menu, whatever its
/// <c>TooltipClass</c>) and shows its text here instead, on the menu's panel in the theme's style, placed beside the
/// panel it belongs to and kept
/// whole on the screen: to the right of a narrow button (the left column, icon buttons), else below it or above when
/// there is no room below.
/// Clipped text: a hovered label with <c>text-overflow: ellipsis</c> (<see cref="SuperuserText"/>, or any stylesheet's)
/// that its box cuts short gets its full text as a tooltip while the cursor is on it (before the tooltip its panel
/// already had, if any). Measured once when hovered, again when its text or size changes; nothing is allocated while
/// it stays the same.
/// </summary>
public sealed class SuperuserTooltip : Sandbox.UI.Panel
{
	const float Gap = 8f;
	// Owners up to this wide (screen pixels) take their tip at the side
	const float NarrowOwner = 160f;
	// How much wider or taller (screen pixels) the text must be than its box to count as cut short
	const float ClipSlack = 1f;
	// How deep under the hovered panel a label that takes no pointer (a card's name) is still looked for
	const int ClipDepth = 3;
	// The most characters a clipped text's tooltip shows
	const int LongestTip = 600;
	// The most panels looked at under the cursor for a clipped label, and the most pieces of a joined text
	const int MostClipVisits = 64;
	const int MostPieces = 32;

	// The bounded walk's stack (kept, so a hover allocates nothing)
	List<Sandbox.UI.Panel> _walk = new List<Sandbox.UI.Panel>();
	List<int> _walkDepth = new List<int>();

	Sandbox.UI.Label _text;
	Sandbox.UI.Panel _owner;
	// What the tip stands beside: its owner, or the cut-short label in it whose full text it shows
	Sandbox.UI.Panel _anchor;
	bool _placed;

	// Clipped text: the label looked at, where its tooltip went (itself, or the hovered panel over it), what that
	// panel's tooltip was before and what was put there (null: nothing yet)
	Sandbox.UI.Panel _hovered;
	Sandbox.UI.Label _clip;
	Sandbox.UI.Panel _clipOwner;
	string _clipBefore;
	string _clipTip;
	// The whole text the tooltip shows: the label's, or its row's (superuser-clip-joined: a text in pieces)
	string _clipFull;
	// What the measurement is of: the text and the box's inner size; 0 none, 1 laid out next frame, 2 done
	string _clipText;
	float _clipWidth;
	float _clipHeight;
	int _clipState;
	// The full text at the label's font, unconstrained (one line) or at the label's width (wrapping), on the menu's panel
	Sandbox.UI.Label _measure;

	public SuperuserTooltip()
	{
		AddClass( "superuser-tip" );
		_text = AddChild( new Sandbox.UI.Label( "" ) );
	}

	/// <summary>Once a frame, from the menu: takes over the engine's tooltip, if one is up for a panel in the menu.</summary>
	public void Follow()
	{
		var hovered = DeepestHovered();
		FollowClipped( hovered );

		var engineTip = EngineTip();
		if ( engineTip is null )
		{
			Hide();
			return;
		}

		var text = engineTip.ChildrenCount > 0 && engineTip.GetChild( 0, false ) is Sandbox.UI.Label label ? label.Text : "";
		var owner = OwnerOf( hovered );
		if ( text == "" || owner is null || IsClosing( owner ) )
		{
			Hide();
			return;
		}

		// Any panel's tooltip in the menu, whatever its TooltipClass: the engine's own sits at the cursor, unthemed
		engineTip.Style.Opacity = 0f;
		if ( owner != _owner || _text.Text != text )
		{
			_owner = owner;
			_text.Text = text;
			_anchor = owner == _clipOwner && _clipTip is not null ? _clip : owner;
			_placed = false;
			// Hidden until laid out again at the new text's size, so it never shows a frame at the old spot
			SetClass( "placed", false );
		}

		SetClass( "shown", true );
		Place();
	}

	/// <summary>Hides the tooltip and clears clipped-text state immediately (when the menu or command bar closes).</summary>
	public void Clear()
	{
		Hide();
		ReleaseClip();
		_hovered = null;
		var engineTip = EngineTip();
		if ( engineTip is not null ) engineTip.Style.Opacity = 0f;
	}

	bool IsClosing( Sandbox.UI.Panel panel )
	{
		var at = panel;
		for ( int level = 0; at is not null && at != Parent && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( !at.IsVisible || at.HasClass( "closing" ) ) return true;
			at = at.Parent;
		}
		return false;
	}

	void Hide()
	{
		_owner = null;
		_anchor = null;
		_placed = false;
		SetClass( "shown", false );
		SetClass( "placed", false );
	}

	// Beside its owner, kept on the screen; shown only once laid out at its real size (the frame after its text came)
	void Place()
	{
		var size = Box.Rect.Size;
		var screen = Parent.Box.Rect;
		if ( !_anchor.IsValid() ) _anchor = _owner;
		var anchor = _anchor.Box.Rect;
		if ( size.x <= 1f || screen.Width <= 1f ) return;

		float x;
		float y;
		if ( anchor.Width <= NarrowOwner )
		{
			x = anchor.Right + Gap;
			if ( x + size.x > screen.Right - Gap ) x = anchor.Left - Gap - size.x;
			y = anchor.Top + (anchor.Height - size.y) * 0.5f;
		}
		else
		{
			x = anchor.Left;
			y = anchor.Bottom + Gap;
			if ( y + size.y > screen.Bottom - Gap ) y = anchor.Top - Gap - size.y;
		}
		x = MathF.Max( screen.Left + Gap, MathF.Min( x, screen.Right - Gap - size.x ) );
		y = MathF.Max( screen.Top + Gap, MathF.Min( y, screen.Bottom - Gap - size.y ) );

		var scale = ScaleFromScreen;
		Style.Left = Sandbox.UI.Length.Pixels( (x - screen.Left) * scale );
		Style.Top = Sandbox.UI.Length.Pixels( (y - screen.Top) * scale );
		if ( _placed ) SetClass( "placed", true );
		_placed = true;
	}

	// The engine's tooltip on the screen's root: the newest one
	Sandbox.UI.Panel EngineTip()
	{
		var root = FindRootPanel();
		if ( root is null ) return null;
		for ( int i = root.ChildrenCount - 1; i >= 0; i-- )
		{
			var child = root.GetChild( i, false );
			if ( child is not null && child.HasClass( "tooltip" ) ) return child;
		}
		return null;
	}

	// The deepest hovered panel under the menu (null: none)
	Sandbox.UI.Panel DeepestHovered()
	{
		Sandbox.UI.Panel at = Parent;
		if ( at is null ) return null;
		var deeper = true;
		for ( int level = 0; deeper && level < SuperuserUiLimits.MostDepth; level++ )
		{
			deeper = false;
			for ( int i = 0; i < at.ChildrenCount; i++ )
			{
				var child = at.GetChild( i, false );
				if ( child is null || child.HasClass( "superuser-tip" ) || child.HasClass( "superuser-measure" ) || !child.HasHovered ) continue;
				at = child;
				deeper = true;
				break;
			}
		}
		return at == Parent ? null : at;
	}

	// From the deepest hovered panel up to the first one with a tooltip
	Sandbox.UI.Panel OwnerOf( Sandbox.UI.Panel hovered )
	{
		var at = hovered;
		for ( int level = 0; at is not null && at != Parent && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( !string.IsNullOrWhiteSpace( at.Tooltip ) ) return at;
			at = at.Parent;
		}
		return null;
	}

	// ---------------------------------------------------------------- clipped text

	void FollowClipped( Sandbox.UI.Panel hovered )
	{
		// A hovered label is looked at again only when the hover moves; a label that takes no pointer, as the cursor moves
		Sandbox.UI.Label label;
		if ( hovered is Sandbox.UI.Label own ) label = hovered == _hovered ? _clip : (Ellipsized( own ) ? own : null);
		else label = hovered is null ? null : ClippableBeside( hovered, Mouse.Position );
		_hovered = hovered;
		if ( label != _clip )
		{
			ReleaseClip();
			_clip = label;
			_clipOwner = label is null ? null : (label.HasHovered ? label : hovered);
		}
		if ( _clip is null ) return;
		if ( !_clip.IsValid() || !_clipOwner.IsValid() )
		{
			ReleaseClip();
			return;
		}

		var inner = _clip.Box.RectInner;
		var same = (object)_clip.Text == (object)_clipText && inner.Width == _clipWidth && inner.Height == _clipHeight;
		if ( _clipState == 2 && same ) return;
		if ( _clipState == 1 && same )
		{
			Judge( inner );
			return;
		}
		if ( inner.Width <= 1f ) return;
		Measure( inner );
	}

	// Under the hovered panel, or beside it: a title bar's name under the grip that drags the window
	Sandbox.UI.Label ClippableBeside( Sandbox.UI.Panel hovered, Vector2 mouse )
	{
		var found = ClippableUnder( hovered, mouse, ClipDepth );
		var parent = hovered.Parent;
		if ( found is null && parent is not null && parent != Parent ) found = ClippableUnder( parent, mouse, 1 );
		return found;
	}

	// The label under the cursor inside a hovered panel that ends in an ellipsis and takes no pointer itself (a card's
	// name), at most `depth` levels down: walked with an explicit, bounded stack (no recursion)
	Sandbox.UI.Label ClippableUnder( Sandbox.UI.Panel panel, Vector2 mouse, int depth )
	{
		_walk.Clear();
		_walkDepth.Clear();
		_walk.Add( panel );
		_walkDepth.Add( depth );
		for ( int step = 0; step < MostClipVisits && _walk.Count > 0; step++ )
		{
			var last = _walk.Count - 1;
			var at = _walk[last];
			var left = _walkDepth[last];
			_walk.RemoveAt( last );
			_walkDepth.RemoveAt( last );
			// A label under the cursor among this panel's children wins; other children are looked into next
			for ( int i = at.ChildrenCount - 1; i >= 0; i-- )
			{
				var child = at.GetChild( i, false );
				if ( child is null || !child.IsVisible || !child.IsInside( mouse ) ) continue;
				if ( child is Sandbox.UI.Label label )
				{
					if ( Ellipsized( label ) ) return label;
					continue;
				}
				if ( left > 1 )
				{
					_walk.Add( child );
					_walkDepth.Add( left - 1 );
				}
			}
		}
		return null;
	}

	static bool Ellipsized( Sandbox.UI.Label label )
	{
		var style = label.ComputedStyle;
		return style is not null && style.TextOverflow == Sandbox.UI.TextOverflow.Ellipsis && !string.IsNullOrWhiteSpace( label.Text );
	}

	// Lays the full text out at the label's font: on one line, or at the label's width when it wraps
	void Measure( Rect inner )
	{
		var style = _clip.ComputedStyle;
		if ( style is null ) return;
		if ( _measure is null || !_measure.IsValid() )
		{
			_measure = Parent.AddChild( new Sandbox.UI.Label( "" ) );
			_measure.AddClass( "superuser-measure" );
		}

		var wraps = style.WhiteSpace != Sandbox.UI.WhiteSpace.NoWrap && style.WhiteSpace != Sandbox.UI.WhiteSpace.Pre;
		var m = _measure.Style;
		m.FontFamily = style.FontFamily;
		m.FontSize = style.FontSize;
		m.FontWeight = style.FontWeight;
		m.FontStyle = style.FontStyle;
		m.LetterSpacing = style.LetterSpacing;
		m.WordSpacing = style.WordSpacing;
		m.LineHeight = style.LineHeight;
		m.TextTransform = style.TextTransform;
		m.WhiteSpace = wraps ? Sandbox.UI.WhiteSpace.Normal : Sandbox.UI.WhiteSpace.NoWrap;
		m.WordBreak = style.WordBreak;
		if ( wraps ) m.Width = Sandbox.UI.Length.Pixels( inner.Width * ScaleFromScreen );
		else m.Width = null;
		_measure.Text = _clip.Text;

		_clipText = _clip.Text;
		_clipWidth = inner.Width;
		_clipHeight = inner.Height;
		_clipState = 1;
	}

	// The frame after: cut short when the text needs more room than the box gives it
	void Judge( Rect inner )
	{
		var size = _measure.Box.Rect.Size;
		if ( size.x <= 0f ) return;
		var cut = size.x > inner.Width + ClipSlack || size.y > inner.Height + ClipSlack;
		_clipState = 2;
		if ( cut )
		{
			_clipFull = FullText( _clip );
			ShowFullText();
		}
		else PutBack();
	}

	void ShowFullText()
	{
		if ( _clipTip is null ) _clipBefore = _clipOwner.Tooltip;
		var before = _clipBefore;
		string tip;
		if ( string.IsNullOrWhiteSpace( before ) ) tip = _clipFull;
		else if ( before.Contains( _clipFull ) ) tip = before;
		else tip = _clipFull + "\n" + before;
		if ( (object)_clipOwner.Tooltip != (object)tip ) _clipOwner.Tooltip = tip ?? "";
		_clipTip = tip;
	}

	// A label's text, or the texts of every label in its row when the row holds one text in pieces (superuser-clip-joined)
	static string FullText( Sandbox.UI.Label label )
	{
		var row = label.Parent;
		var whole = label.Text;
		if ( row is not null && row.HasClass( "superuser-clip-joined" ) )
		{
			whole = "";
			for ( int i = 0; i < row.ChildrenCount && i < MostPieces; i++ )
			{
				if ( row.GetChild( i, false ) is Sandbox.UI.Label piece ) whole += piece.Text;
			}
		}
		// A whole script or a long message: the start of it, the tip stays a tip
		return whole.Length > LongestTip ? whole.Substring( 0, LongestTip ) + "…" : whole;
	}

	// Gives the panel its own tooltip back, if this one is still the one it has
	void PutBack()
	{
		if ( _clipTip is not null && _clipOwner.IsValid() && (object)_clipOwner.Tooltip == (object)_clipTip ) _clipOwner.Tooltip = _clipBefore ?? "";
		_clipTip = null;
		_clipBefore = null;
	}

	void ReleaseClip()
	{
		PutBack();
		_clip = null;
		_clipOwner = null;
		_clipText = null;
		_clipFull = null;
		_clipState = 0;
	}
}

/// <summary>
/// Where a floating window (<c>SuperuserWindow</c>) stands, in the UI's units, and the rules that keep it there: at
/// least its least size (the screen, when that is smaller), at most the screen, always whole on screen. Moved by its
/// title bar and, when resizable, sized from its edges and corners, both measured from where the drag started;
/// maximised and restored to where it was; minimised to its title bar where it stands; pinned (it stays on screen
/// while the menu is closed). A window that isn't resizable keeps its start size. The first place is the middle of the
/// screen. Kept on this machine as it is (the window saves it as JSON), so it opens where it was left, fitted to the
/// screen it opens on. Engine-free.
/// </summary>
public sealed class SuperuserWindowFrame
{
	public float Left { get; set; }
	public float Top { get; set; }
	public float Width { get; set; }
	public float Height { get; set; }

	/// <summary>Over the whole screen (the place it restores to is kept).</summary>
	public bool Maximised { get; set; }

	/// <summary>Folded to its title bar where it stands (its place and size are kept).</summary>
	public bool Minimised { get; set; }

	/// <summary>Stays on screen while the menu is closed (and then ignores the mouse).</summary>
	public bool Pinned { get; set; }

	/// <summary>Whether it was ever placed (a new frame is placed the first time it is fitted).</summary>
	public bool Placed { get; set; }

	// What the window allows (set by its owner on every opening, never saved)
	float _leastWidth = 320f;
	float _leastHeight = 240f;
	float _startWidth = 640f;
	float _startHeight = 480f;
	bool _resizable = true;

	// Where it stood when the drag started
	float _grabLeft;
	float _grabTop;
	float _grabWidth;
	float _grabHeight;

	/// <summary>What the window allows: its least size and the size it starts at (and keeps, when it isn't <paramref name="resizable"/>), in UI units.</summary>
	public void Setup( float leastWidth, float leastHeight, float startWidth, float startHeight, bool resizable )
	{
		_leastWidth = leastWidth;
		_leastHeight = leastHeight;
		_startWidth = MathF.Max( startWidth, leastWidth );
		_startHeight = MathF.Max( startHeight, leastHeight );
		_resizable = resizable;
		if ( !resizable ) Maximised = false;
	}

	/// <summary>Whether its edges and corners size it (and it maximises).</summary>
	public bool IsResizable() => _resizable;

	/// <summary>The first placement on a screen this big: its start size, centred.</summary>
	public void PlaceFirst( float screenWidth, float screenHeight )
	{
		Width = MathF.Min( _startWidth, screenWidth );
		Height = MathF.Min( _startHeight, screenHeight );
		Left = (screenWidth - Width) * 0.5f;
		Top = (screenHeight - Height) * 0.5f;
		Maximised = false;
		Minimised = false;
		Placed = true;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>Where it opens on a screen this big: the remembered place when it is whole on the screen, else the first placement.</summary>
	public void Restore( float screenWidth, float screenHeight )
	{
		if ( screenWidth <= 0f || screenHeight <= 0f ) return;
		if ( Placed && !Maximised && !Whole( screenWidth, screenHeight ) ) Placed = false;
		Fit( screenWidth, screenHeight );
	}

	// Whole on the screen at no less than its least size (a unit of slack for rounding)
	bool Whole( float screenWidth, float screenHeight )
	{
		if ( !IsNumber( Left ) || !IsNumber( Top ) || !IsNumber( Width ) || !IsNumber( Height ) ) return false;
		if ( Width < MathF.Min( _leastWidth, screenWidth ) - 1f || Height < MathF.Min( _leastHeight, screenHeight ) - 1f ) return false;
		return Left >= -1f && Top >= -1f && Left + Width <= screenWidth + 1f && Top + Height <= screenHeight + 1f;
	}

	/// <summary>Held to the screen: no smaller than the least (or the screen), no bigger than the screen, whole on it.</summary>
	public void Fit( float screenWidth, float screenHeight )
	{
		if ( screenWidth <= 0f || screenHeight <= 0f ) return;
		if ( !Placed || !IsNumber( Left ) || !IsNumber( Top ) || !IsNumber( Width ) || !IsNumber( Height ) )
		{
			PlaceFirst( screenWidth, screenHeight );
			return;
		}

		if ( !_resizable )
		{
			Width = _startWidth;
			Height = _startHeight;
		}
		Width = Hold( Width, MathF.Min( _leastWidth, screenWidth ), screenWidth );
		Height = Hold( Height, MathF.Min( _leastHeight, screenHeight ), screenHeight );
		Left = Hold( Left, 0f, screenWidth - Width );
		Top = Hold( Top, 0f, screenHeight - Height );
	}

	/// <summary>A drag starts: moves and sizes are measured from here.</summary>
	public void Grab()
	{
		_grabLeft = Left;
		_grabTop = Top;
		_grabWidth = Width;
		_grabHeight = Height;
	}

	/// <summary>Moved by (<paramref name="dx"/>, <paramref name="dy"/>) since the grab, whole on screen; not while maximised.</summary>
	public void MoveBy( float dx, float dy, float screenWidth, float screenHeight )
	{
		if ( Maximised ) return;
		Left = _grabLeft + dx;
		Top = _grabTop + dy;
		Width = _grabWidth;
		Height = _grabHeight;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>
	/// Sized by (<paramref name="dx"/>, <paramref name="dy"/>) since the grab from an edge or corner: <paramref name="sideways"/>
	/// -1 the left edge, 1 the right, 0 neither; <paramref name="upwards"/> -1 the top, 1 the bottom, 0 neither. The other
	/// edges stay; it stops at the least size and at the screen's edges. Not while maximised or minimised, nor when not
	/// resizable.
	/// </summary>
	public void SizeBy( float dx, float dy, int sideways, int upwards, float screenWidth, float screenHeight )
	{
		if ( Maximised || Minimised || !_resizable ) return;
		var leastWidth = MathF.Min( _leastWidth, screenWidth );
		var leastHeight = MathF.Min( _leastHeight, screenHeight );
		var left = _grabLeft;
		var top = _grabTop;
		var right = _grabLeft + _grabWidth;
		var bottom = _grabTop + _grabHeight;
		if ( sideways > 0 ) right = Hold( right + dx, left + leastWidth, screenWidth );
		else if ( sideways < 0 ) left = Hold( left + dx, 0f, right - leastWidth );
		if ( upwards > 0 ) bottom = Hold( bottom + dy, top + leastHeight, screenHeight );
		else if ( upwards < 0 ) top = Hold( top + dy, 0f, bottom - leastHeight );
		Left = left;
		Top = top;
		Width = right - left;
		Height = bottom - top;
		Fit( screenWidth, screenHeight );
	}

	/// <summary>Maximised, or back to where it was; a window that isn't resizable stays as it is. A minimised window opens maximised.</summary>
	public void ToggleMaximised()
	{
		if ( !_resizable ) return;
		if ( Minimised )
		{
			Minimised = false;
			Maximised = true;
			return;
		}
		Maximised = !Maximised;
	}

	/// <summary>Folded to its title bar where it stands (a maximised window folds at its own place), or open again.</summary>
	public void ToggleMinimised()
	{
		Minimised = !Minimised;
		if ( Minimised ) Maximised = false;
	}

	static bool IsNumber( float value ) => !float.IsNaN( value ) && !float.IsInfinity( value );

	// Held between least and most; the least wins when they cross
	static float Hold( float value, float least, float most ) => MathF.Max( least, MathF.Min( value, most ) );
}

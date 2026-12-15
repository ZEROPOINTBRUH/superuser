/// <summary>
/// The colour picker: a saturation/brightness square and a hue strip, old and new swatches side by side
/// (click the old one to go back to it), a hex field with its live swatch, the palette and your recent colours
/// (small swatches). Every move previews live through <see cref="Changed"/>.
/// - As a popover (<see cref="OpenBelow"/>): Escape reverts and closes; Enter in the hex field or a click outside
///   keeps the colour (<see cref="Committed"/>) and remembers it as recent.
/// - Docked in a page (a prefix editor): add it as a child; call <see cref="Commit"/> when the page is done with it.
/// Colours are "#RRGGBB" text.
/// </summary>
public sealed class SuperuserColourPanel : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _square;
	Sandbox.UI.Panel _squareMark;
	Sandbox.UI.Panel _hue;
	Sandbox.UI.Panel _hueMark;
	Sandbox.UI.Panel _old;
	Sandbox.UI.Panel _new;
	Sandbox.UI.TextEntry _hexField;
	SuperuserColourSwatch _hexSwatch;
	Sandbox.UI.Panel _recentRow;

	float _h;
	float _s;
	float _v;
	string _start;
	string _hex = "";
	string _typedShown = "";
	// 0: nothing held, 1: the square, 2: the hue strip
	int _dragging;

	/// <summary>The colour now.</summary>
	public string Hex => _hex;

	/// <summary>Told every change, live.</summary>
	public System.Action<string> Changed { get; set; }

	/// <summary>Told the colour kept when the picker is done.</summary>
	public System.Action<string> Committed { get; set; }

	/// <summary>Opens the picker in a popover beside <paramref name="anchor"/>, starting on <paramref name="hex"/>.</summary>
	public static SuperuserColourPanel OpenBelow( Sandbox.UI.Panel anchor, string hex, System.Action<string> changed, System.Action<string> committed )
	{
		var popover = SuperuserPopover.Below( anchor );
		popover.AddClass( "colour-popover" );
		var panel = popover.AddChild( new SuperuserColourPanel( hex ) );
		panel.Changed = changed;
		panel.Committed = committed;
		var escaped = false;
		System.Action revert = () =>
		{
			escaped = true;
			panel.Revert();
		};
		popover.Layer.Escaped = revert;
		System.Action closed = () => { if ( !escaped ) panel.Commit(); };
		popover.Layer.Closed = closed;
		return panel;
	}

	public SuperuserColourPanel( string hex )
	{
		AddClass( "superuser-colour-panel" );
		var start = SuperuserColours.Parse( hex ) ?? Color.White;
		_start = SuperuserColours.Hex( start );

		var top = AddChild<Sandbox.UI.Panel>( "colour-top" );
		_square = top.AddChild<Sandbox.UI.Panel>( "colour-square" );
		_square.AddChild<Sandbox.UI.Panel>( "square-white" );
		_square.AddChild<Sandbox.UI.Panel>( "square-black" );
		_squareMark = _square.AddChild<Sandbox.UI.Panel>( "square-mark" );
		_hue = top.AddChild<Sandbox.UI.Panel>( "colour-hue" );
		_hueMark = _hue.AddChild<Sandbox.UI.Panel>( "hue-mark" );

		var side = top.AddChild<Sandbox.UI.Panel>( "colour-side" );
		var compare = side.AddChild<Sandbox.UI.Panel>( "colour-compare" );
		_old = compare.AddChild<Sandbox.UI.Panel>( "compare-old" );
		_old.Tooltip = "Before: click to go back to it";
		_old.TooltipClass = "superuser-tooltip";
		_old.Style.BackgroundColor = start;
		System.Action back = () => SetHex( _start, true );
		_old.AddEventListener( "onclick", back );
		_new = compare.AddChild<Sandbox.UI.Panel>( "compare-new" );
		var captions = side.AddChild<Sandbox.UI.Panel>( "compare-captions" );
		captions.AddChild( new Sandbox.UI.Label( "Before" ) ).AddClass( "colour-caption" );
		captions.AddChild( new Sandbox.UI.Label( "Now" ) ).AddClass( "colour-caption" );

		side.AddChild( new Sandbox.UI.Label( "Hex" ) ).AddClass( "colour-heading" );
		var field = side.AddChild<Sandbox.UI.Panel>( "colour-hex-field" );
		_hexSwatch = field.AddChild( new SuperuserColourSwatch() );
		_hexField = field.AddChild( new Sandbox.UI.TextEntry() );
		_hexField.AddClass( "colour-hex" );
		_hexSwatch.Watch( _hexField );
		System.Action submit = () =>
		{
			TakeTyped();
			// In a popover, closing it commits
			var holder = Parent;
			for ( int level = 0; holder is not null && !(holder is SuperuserPopover) && level < SuperuserUiLimits.MostDepth; level++ ) holder = holder.Parent;
			if ( holder is SuperuserPopover popover ) popover.Close();
			else Commit();
		};
		_hexField.AddEventListener( "onsubmit", submit );

		AddChild( new Sandbox.UI.Label( "Palette" ) ).AddClass( "colour-heading" );
		var palette = AddChild<Sandbox.UI.Panel>( "colour-swatches" );
		foreach ( var colour in SuperuserColours.Palette() ) Swatch( palette, colour );

		AddChild( new Sandbox.UI.Label( "Recent" ) ).AddClass( "colour-heading" );
		_recentRow = AddChild<Sandbox.UI.Panel>( "colour-swatches" );
		var recent = SuperuserColours.Recent();
		foreach ( var colour in recent ) Swatch( _recentRow, colour );
		if ( recent.Count == 0 ) _recentRow.AddChild( new Sandbox.UI.Label( "Colours you pick show here" ) ).AddClass( "colour-empty" );

		SetHex( _start, false );
	}

	void Swatch( Sandbox.UI.Panel row, string hex )
	{
		var colour = SuperuserColours.Parse( hex );
		if ( !colour.HasValue ) return;

		var swatch = row.AddChild<Sandbox.UI.Panel>( "colour-swatch" );
		swatch.Style.BackgroundColor = colour.Value;
		swatch.Tooltip = hex;
		swatch.TooltipClass = "superuser-tooltip";
		System.Action pick = () => SetHex( hex, true );
		swatch.AddEventListener( "onclick", pick );
	}

	/// <summary>Shows a colour; <paramref name="notify"/> also previews it.</summary>
	public void SetHex( string hex, bool notify )
	{
		var colour = SuperuserColours.Parse( hex );
		if ( !colour.HasValue ) return;

		var hsv = colour.Value.ToHsv();
		// Grey has no hue of its own: keep the strip where it was
		if ( hsv.Saturation > 0.001f && hsv.Value > 0.001f ) _h = hsv.Hue;
		_s = hsv.Saturation;
		_v = hsv.Value;
		Apply( notify, true );
	}

	void Apply( bool notify, bool writeField )
	{
		var colour = new ColorHsv( _h, _s, _v, 1f ).ToColor();
		_hex = SuperuserColours.Hex( colour );

		_square.Style.BackgroundColor = new ColorHsv( _h, 1f, 1f, 1f ).ToColor();
		_squareMark.Style.Left = Sandbox.UI.Length.Percent( _s * 100f );
		_squareMark.Style.Top = Sandbox.UI.Length.Percent( (1f - _v) * 100f );
		_squareMark.Style.BackgroundColor = colour;
		_hueMark.Style.Top = Sandbox.UI.Length.Percent( _h / 360f * 100f );
		_new.Style.BackgroundColor = colour;

		if ( writeField )
		{
			_typedShown = _hex;
			_hexField.Text = _hex;
		}

		var changed = Changed;
		if ( notify && changed is not null ) changed( _hex );
	}

	/// <summary>Back to the colour it opened with, previewed.</summary>
	public void Revert()
	{
		SetHex( _start, true );
	}

	/// <summary>Keeps the colour: tells <see cref="Committed"/> and remembers it.</summary>
	public void Commit()
	{
		SuperuserColours.Remember( _hex );
		var committed = Committed;
		if ( committed is not null ) committed( _hex );
	}

	// The hex field's text, once it reads as a colour
	void TakeTyped()
	{
		var typed = _hexField.Text ?? "";
		if ( typed == _typedShown ) return;
		_typedShown = typed;
		var colour = SuperuserColours.Parse( typed );
		if ( !colour.HasValue ) return;

		var hsv = colour.Value.ToHsv();
		if ( hsv.Saturation > 0.001f && hsv.Value > 0.001f ) _h = hsv.Hue;
		_s = hsv.Saturation;
		_v = hsv.Value;
		Apply( true, false );
	}

	// Claims pointer drags so scrollable ancestors never drag-scroll while picking a colour
	public override bool WantsDrag => true;
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;

		_dragging = _square.HasHovered ? 1 : _hue.HasHovered ? 2 : 0;
		if ( _dragging != 0 )
		{
			e.StopPropagation();
			Drag();
		}
	}

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( _dragging != 0 ) Drag();
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		_dragging = 0;
	}

	void Drag()
	{
		if ( _dragging == 1 )
		{
			var size = _square.Box.Rect.Size;
			if ( size.x <= 0f ) return;
			var at = _square.MousePosition;
			_s = (at.x / size.x).Clamp( 0f, 1f );
			_v = 1f - (at.y / size.y).Clamp( 0f, 1f );
		}
		else
		{
			var height = _hue.Box.Rect.Height;
			if ( height <= 0f ) return;
			_h = (_hue.MousePosition.y / height).Clamp( 0f, 1f ) * 359.9f;
		}
		Apply( true, true );
	}

	public override void Tick()
	{
		base.Tick();
		TakeTyped();
	}
}

/// <summary>
/// The MOTD editor's preview: the message as players see it (<see cref="SuperuserMotdView"/>, picking blocks), scaled
/// down to the space it has, on a dark well that scrolls, with a handle on its bottom-right corner that sizes the window.
/// The editor docks one and a pop-out window holds another.
/// </summary>
public sealed class SuperuserMotdCanvas : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _frame;
	SuperuserMotdDocument _document;
	float _scale = -1f;
	float _width = -1f;

	public SuperuserMotdView View { get; private set; }

	/// <summary>The corner handle moved the window's size by this much (the message's own units), and whether it was let go.</summary>
	public System.Action<float, float, bool> Sized { get; set; }

	public SuperuserMotdCanvas( System.Action<int> picked )
	{
		Style.FlexGrow = 1;
		Style.Set( "overflow", "scroll" );
		Style.Set( "padding", "16px" );
		Style.Set( "background-color", "rgba( 0, 0, 0, 0.35 )" );
		Style.Set( "border-radius", "6px" );
		Style.JustifyContent = Sandbox.UI.Justify.Center;
		Style.AlignItems = Sandbox.UI.Align.FlexStart;
		_frame = AddChild<Sandbox.UI.Panel>();
		_frame.Style.FlexShrink = 0;
		_frame.Style.Position = Sandbox.UI.PositionMode.Relative;
		View = _frame.AddChild( new SuperuserMotdView() );
		View.Editing = true;
		View.Style.Position = Sandbox.UI.PositionMode.Absolute;
		View.Style.Set( "transform-origin", "0% 0%" );
		View.Picked = picked;
		var grip = _frame.AddChild( new SuperuserMotdGrip() );
		System.Action<float, float, bool> moved = Moved;
		grip.Moved = moved;
	}

	public void Show( SuperuserMotdDocument document, string player, string players, int picked )
	{
		_document = document;
		View.PickQuietly( picked );
		View.Show( document, player, players );
		_scale = -1f;
		Fit();
	}

	void Moved( float dx, float dy, bool done )
	{
		if ( _scale <= 0f || Sized is null ) return;
		Sized.Invoke( dx / _scale, dy / _scale, done );
	}

	public override void Tick()
	{
		base.Tick();
		Fit();
	}

	// The message scaled to the well's width (never larger than players see it)
	void Fit()
	{
		if ( _document is null ) return;
		var width = Box.Rect.Width * ScaleFromScreen;
		if ( width <= 0f ) return;
		var scale = Math.Max( 0.1f, MathF.Round( Math.Min( 1f, (width - 40f) / _document.Width ) * 100f ) / 100f );
		if ( scale == _scale && width == _width ) return;
		_scale = scale;
		_width = width;
		View.Style.Set( "transform", $"scale( {_scale:0.00} )" );
		_frame.Style.Width = Sandbox.UI.Length.Pixels( _document.Width * _scale );
		_frame.Style.Height = Sandbox.UI.Length.Pixels( _document.Height * _scale );
	}
}

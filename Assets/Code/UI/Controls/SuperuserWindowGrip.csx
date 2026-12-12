/// <summary>
/// Something to take a <see cref="SuperuserWindow"/> by: its title bar (moves it; a double-click maximises or restores a
/// resizable one) or one of its edges or corners (sizes it). The engine keeps sending the pressed panel the mouse's
/// moves wherever the mouse goes, so a drag measures from where it started with <c>Mouse.Position</c> (screen pixels)
/// and hands the window the distance in the UI's units.
/// </summary>
public sealed class SuperuserWindowGrip : Sandbox.UI.Panel
{
	// A press on the title bar that moves less than this (UI units) is a click
	const float ClickSlop = 4f;

	SuperuserWindow _window;
	Vector2 _grabbedAt;
	bool _dragging;
	SuperuserDragCursor _cover;

	/// <summary>The edge it sizes: -1 left, 1 right, 0 neither (with <see cref="Upwards"/> 0 too: it moves the window).</summary>
	public int Sideways { get; private set; }

	/// <summary>The edge it sizes: -1 top, 1 bottom, 0 neither.</summary>
	public int Upwards { get; private set; }

	public SuperuserWindowGrip( SuperuserWindow window, int sideways, int upwards )
	{
		_window = window;
		Sideways = sideways;
		Upwards = upwards;
		AddClass( "window-grip" );
		// title-grip; edge-left, edge-top, …; corner-top-left, …
		var vertical = upwards < 0 ? "top" : upwards > 0 ? "bottom" : "";
		var horizontal = sideways < 0 ? "left" : sideways > 0 ? "right" : "";
		if ( vertical == "" && horizontal == "" ) AddClass( "title-grip" );
		else if ( vertical == "" || horizontal == "" ) AddClass( "edge-" + vertical + horizontal );
		else AddClass( "corner-" + vertical + "-" + horizontal );
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;
		_dragging = true;
		_grabbedAt = Mouse.Position;
		System.Func<bool> dragging = () => _dragging;
		_cover = SuperuserDragCursor.Begin( this, dragging );
		_window.GripStarted();
	}

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( !_dragging ) return;
		var moved = (Mouse.Position - _grabbedAt) * ScaleFromScreen;
		_window.GripMoved( Sideways, Upwards, moved.x, moved.y );
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left || !_dragging ) return;
		_dragging = false;
		SuperuserDragCursor.End( _cover );
		_cover = null;
		var moved = (Mouse.Position - _grabbedAt) * ScaleFromScreen;
		_window.GripMoved( Sideways, Upwards, moved.x, moved.y );
		_window.GripEnded();
		// A click (no drag) on a minimised window's title bar opens it again
		if ( Sideways == 0 && Upwards == 0 && _window.IsMinimised && moved.Length < ClickSlop ) _window.ToggleMinimised();
	}

	protected override void OnDoubleClick( Sandbox.UI.MousePanelEvent e )
	{
		base.OnDoubleClick( e );
		if ( e.MouseButton == MouseButtons.Left && Sideways == 0 && Upwards == 0 ) _window.ToggleMaximised();
	}
}

/// <summary>
/// The MOTD editor's corner handle on the message's bottom-right corner: dragging it sizes the window.
/// <see cref="Moved"/> gets how far the mouse went since the press (UI units) and whether it was let go.
/// </summary>
public sealed class SuperuserMotdGrip : Sandbox.UI.Panel
{
	Vector2 _grabbedAt;
	bool _dragging;
	SuperuserDragCursor _cover;

	public System.Action<float, float, bool> Moved { get; set; }

	public SuperuserMotdGrip()
	{
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.Right = Sandbox.UI.Length.Pixels( -7f );
		Style.Bottom = Sandbox.UI.Length.Pixels( -7f );
		Style.Width = Sandbox.UI.Length.Pixels( 14f );
		Style.Height = Sandbox.UI.Length.Pixels( 14f );
		Style.Set( "background-color", "#ffffff" );
		Style.Set( "border", "2px solid #4c8dff" );
		Style.Set( "border-radius", "3px" );
		Style.Cursor = "nwse-resize";
		Tooltip = "Drag to size the window";
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		if ( e.MouseButton != MouseButtons.Left ) return;
		_dragging = true;
		_grabbedAt = Mouse.Position;
		System.Func<bool> dragging = () => _dragging;
		_cover = SuperuserDragCursor.Begin( this, dragging );
		e.StopPropagation();
	}

	protected override void OnMouseMove( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseMove( e );
		if ( _dragging ) Tell( false );
	}

	protected override void OnMouseUp( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseUp( e );
		if ( e.MouseButton != MouseButtons.Left || !_dragging ) return;
		_dragging = false;
		SuperuserDragCursor.End( _cover );
		_cover = null;
		Tell( true );
	}

	void Tell( bool done )
	{
		var moved = (Mouse.Position - _grabbedAt) * ScaleFromScreen;
		if ( Moved is not null ) Moved.Invoke( moved.x, moved.y, done );
	}
}

/// <summary>
/// Keeps a drag's cursor (a resize arrow) while the mouse leaves the thin handle it started on: a clear panel over the
/// whole UI shows that cursor until the drag ends. The pressed handle still gets the mouse's moves and its release (the
/// engine keeps sending them to the panel that was pressed), so the cover only decides what the cursor looks like. It
/// never outlives the drag: it goes when the handle says the drag is over or the handle is gone, and a press on the
/// cover itself (a release the handle never heard) removes it too.
/// </summary>
public sealed class SuperuserDragCursor : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _handle;
	System.Func<bool> _dragging;

	public SuperuserDragCursor( Sandbox.UI.Panel handle, System.Func<bool> dragging, string cursor )
	{
		_handle = handle;
		_dragging = dragging;
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.Left = Sandbox.UI.Length.Pixels( 0f );
		Style.Top = Sandbox.UI.Length.Pixels( 0f );
		Style.Width = Sandbox.UI.Length.Percent( 100f );
		Style.Height = Sandbox.UI.Length.Percent( 100f );
		Style.ZIndex = 100000;
		Style.PointerEvents = Sandbox.UI.PointerEvents.All;
		Style.Cursor = cursor;
	}

	/// <summary>
	/// Covers the UI that holds <paramref name="handle"/> with its cursor while <paramref name="dragging"/> says the drag
	/// goes on; give the result to <see cref="End"/> when it ends.
	/// </summary>
	public static SuperuserDragCursor Begin( Sandbox.UI.Panel handle, System.Func<bool> dragging )
	{
		var cursor = handle.ComputedStyle?.Cursor ?? "";
		if ( cursor == "" || cursor == "default" ) return null;
		var root = handle.FindRootPanel();
		if ( root is null ) return null;
		return root.AddChild( new SuperuserDragCursor( handle, dragging, cursor ) );
	}

	public static void End( SuperuserDragCursor cover )
	{
		if ( cover is not null && cover.IsValid() ) cover.Delete( true );
	}

	public override void Tick()
	{
		base.Tick();
		var dragging = _dragging;
		if ( _handle is null || !_handle.IsValid() || dragging is null || !dragging.Invoke() ) Delete( true );
	}

	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		Delete( true );
	}
}

/// <summary>
/// A full-screen layer over the menu for one popup: a popover, a context menu, a colour picker or a modal. It sits on
/// the menu's root (so no scrolling list clips what it holds) and catches a press outside the popup:
/// - a popover's layer is clear: a press outside closes it (and does nothing else);
/// - a modal's layer is the scrim: a press on it closes the modal only when <see cref="ScrimCloses"/> (nothing would
///   be lost).
/// Escape closes the topmost layer: the menu asks <see cref="CloseTop"/> first. Closing plays the exit (at most 150ms) and then
/// deletes the layer; <see cref="Closed"/> is told at once.
/// </summary>
public sealed class SuperuserLayer : Sandbox.UI.Panel
{
	const float ExitSeconds = 0.15f;

	float _closedAt = -1f;

	/// <summary>Told once when the layer starts closing.</summary>
	public System.Action Closed { get; set; }

	/// <summary>Told before <see cref="Closed"/> when Escape closed it (a colour picker reverts then).</summary>
	public System.Action Escaped { get; set; }

	/// <summary>Whether a press on the scrim (or outside a popover) closes it.</summary>
	public bool ScrimCloses { get; set; } = true;

	/// <summary>Whether it's closing (its exit playing).</summary>
	public bool IsClosing => _closedAt >= 0f;

	/// <summary>Opens a layer on the menu's panel that holds <paramref name="anyPanel"/> (see <see cref="Host"/>).</summary>
	/// <param name="scrim">A modal's dimmed backdrop; false for a clear popover layer.</param>
	public static SuperuserLayer Open( Sandbox.UI.Panel anyPanel, bool scrim )
	{
		var root = Host( anyPanel );
		var layer = root.AddChild( new SuperuserLayer() );
		layer.SetClass( "scrim", scrim );
		return layer;
	}

	/// <summary>
	/// Where layers and toasts go: the Superuser root panel (class <c>superuser-ui</c>: the menu, a HUD) that holds
	/// <paramref name="anyPanel"/>; the tree's root when there is none.
	/// </summary>
	public static Sandbox.UI.Panel Host( Sandbox.UI.Panel anyPanel )
	{
		var at = anyPanel;
		for ( int level = 0; at is not null && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( at.HasClass( "superuser-ui" ) ) return at;
			at = at.Parent;
		}
		return anyPanel.FindRootPanel();
	}

	/// <summary>Closes the topmost open layer under <paramref name="root"/>; false when there is none.</summary>
	public static bool CloseTop( Sandbox.UI.Panel root )
	{
		if ( root is null ) return false;

		SuperuserLayer top = null;
		foreach ( var child in root.Children )
		{
			if ( child is SuperuserLayer layer && !layer.IsClosing ) top = layer;
		}
		if ( top is null ) return false;

		var escaped = top.Escaped;
		if ( escaped is not null ) escaped();
		top.Close();
		return true;
	}

	/// <summary>Whether any layer is open under <paramref name="root"/>.</summary>
	public static bool AnyOpen( Sandbox.UI.Panel root )
	{
		if ( root is null ) return false;
		foreach ( var child in root.Children )
		{
			if ( child is SuperuserLayer layer && !layer.IsClosing ) return true;
		}
		return false;
	}

	public SuperuserLayer()
	{
		AddClass( "superuser-layer" );
	}

	/// <summary>Plays the exit and deletes the layer.</summary>
	public void Close()
	{
		if ( IsClosing ) return;

		_closedAt = RealTime.Now;
		AddClass( "closing" );
		var closed = Closed;
		if ( closed is not null ) closed();
	}

	// A press that lands on the layer itself, not on the popup it holds
	protected override void OnMouseDown( Sandbox.UI.MousePanelEvent e )
	{
		base.OnMouseDown( e );
		e.StopPropagation();
		if ( !ScrimCloses ) return;

		foreach ( var child in Children )
		{
			if ( child.HasHovered ) return;
		}
		Close();
	}

	public override void Tick()
	{
		base.Tick();
		// Deferred: deleting itself immediately here would let the engine's tick go on with a dead panel this frame
		if ( IsClosing && RealTime.Now - _closedAt > ExitSeconds ) Delete( false );
	}

	/// <summary>
	/// Places a popup of <paramref name="size"/> (screen pixels) next to <paramref name="anchor"/> (screen pixels):
	/// below it, or above when there is no room below; shifted to stay on screen; returns its top left corner in this
	/// layer's units.
	/// </summary>
	public Vector2 PlaceBeside( Rect anchor, Vector2 size, float gap )
	{
		var screen = Box.Rect;
		var x = anchor.Left;
		var y = anchor.Bottom + gap;
		if ( y + size.y > screen.Bottom - gap && anchor.Top - gap - size.y >= screen.Top ) y = anchor.Top - gap - size.y;
		x = MathF.Max( screen.Left + gap, MathF.Min( x, screen.Right - gap - size.x ) );
		y = MathF.Max( screen.Top + gap, MathF.Min( y, screen.Bottom - gap - size.y ) );
		return new Vector2( x - screen.Left, y - screen.Top ) * ScaleFromScreen;
	}

	/// <summary>
	/// Places a popup's corner at a point (screen pixels), flipped and shifted to stay on screen: without room to the
	/// right its right edge goes to <paramref name="flipRight"/> (the point itself, or a menu's left edge for its submenu).
	/// </summary>
	public Vector2 PlaceAt( Vector2 point, Vector2 size, float gap, float flipRight )
	{
		var screen = Box.Rect;
		var x = point.x;
		var y = point.y;
		if ( x + size.x > screen.Right - gap ) x = flipRight - size.x;
		if ( y + size.y > screen.Bottom - gap ) y = point.y - size.y;
		x = MathF.Max( screen.Left + gap, MathF.Min( x, screen.Right - gap - size.x ) );
		y = MathF.Max( screen.Top + gap, MathF.Min( y, screen.Bottom - gap - size.y ) );
		return new Vector2( x - screen.Left, y - screen.Top ) * ScaleFromScreen;
	}
}

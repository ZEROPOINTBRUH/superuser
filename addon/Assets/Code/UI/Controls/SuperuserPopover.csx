/// <summary>
/// A popover: a raised panel tied to a control (below it, or above when there is no room) or to a point (a context
/// menu at the cursor), kept on screen as it is measured. It lives in a clear <see cref="SuperuserLayer"/>: a press
/// outside or Escape closes it. Enters from its anchor (opacity and 4px, 100ms), leaves in 100ms. Fill it with
/// <c>AddChild</c>.
/// </summary>
public sealed class SuperuserPopover : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _anchor;
	Vector2 _point;
	Vector2 _placed = new Vector2( -1f, -1f );

	/// <summary>The layer it lives in.</summary>
	public SuperuserLayer Layer { get; private set; }

	/// <summary>The gap to its anchor, in screen pixels.</summary>
	public float Gap { get; set; } = 8f;

	/// <summary>How far (UI pixels) it stands left of its anchor's left edge (a dropdown's list, so its rows' text lines up with the control's); kept on screen.</summary>
	public float Indent { get; set; }

	/// <summary>Opened at a point without room to its right: where its right edge goes instead (screen pixels; below 0, the point). A submenu flips to its menu's left edge.</summary>
	public float FlipX { get; set; } = -1f;

	/// <summary>Offered the keys typed while it has the keyboard (lower case); returns true when it used one.</summary>
	public System.Func<string, bool> Keys { get; set; }

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		var keys = Keys;
		if ( keys is not null && keys.Invoke( e.Button.ToLowerInvariant() ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}

	/// <summary>Opens an empty popover below (or above) <paramref name="anchor"/>.</summary>
	public static SuperuserPopover Below( Sandbox.UI.Panel anchor )
	{
		var layer = SuperuserLayer.Open( anchor, false );
		var popover = layer.AddChild( new SuperuserPopover() );
		popover.Layer = layer;
		popover._anchor = anchor;
		return popover;
	}

	/// <summary>Opens an empty popover with its corner at <paramref name="screenPoint"/> (screen pixels).</summary>
	public static SuperuserPopover At( Sandbox.UI.Panel anyPanel, Vector2 screenPoint )
	{
		var layer = SuperuserLayer.Open( anyPanel, false );
		var popover = layer.AddChild( new SuperuserPopover() );
		popover.Layer = layer;
		popover._point = screenPoint;
		popover.Gap = 4f;
		popover.AddClass( "at-point" );
		return popover;
	}

	public SuperuserPopover()
	{
		AddClass( "superuser-popover" );
	}

	public bool IsOpen => Layer is not null && Layer.IsValid() && !Layer.IsClosing;

	public void Close()
	{
		if ( Layer is not null && Layer.IsValid() ) Layer.Close();
	}

	public override void Tick()
	{
		base.Tick();
		if ( Layer is null || !Layer.IsValid() ) return;

		var size = Box.Rect.Size;
		if ( size.x <= 0f ) return;

		// The anchor went (its page closed): so does the popover
		if ( _anchor is not null && !_anchor.IsValid() )
		{
			Close();
			return;
		}

		var at = _anchor is not null ? Layer.PlaceBeside( _anchor.Box.Rect, size, Gap ) : Layer.PlaceAt( _point, size, Gap, FlipX >= 0f ? FlipX : _point.x );
		if ( Indent > 0f ) at.x = MathF.Max( at.x - Indent, Gap * Layer.ScaleFromScreen );
		if ( MathF.Abs( at.x - _placed.x ) < 0.5f && MathF.Abs( at.y - _placed.y ) < 0.5f ) return;

		_placed = at;
		Style.Left = Sandbox.UI.Length.Pixels( at.x );
		Style.Top = Sandbox.UI.Length.Pixels( at.y );
		AddClass( "placed" );
	}
}

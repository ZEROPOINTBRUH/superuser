/// <summary>
/// Text that could run past its box: one line cut with an ellipsis (<c>superuser-clip</c>), or a wrapping block clamped
/// to a number of lines with an ellipsis on the last (<c>superuser-clamp</c>). Either way, while the cursor is on text
/// that is actually cut short, <see cref="SuperuserTooltip"/> shows the whole of it. A stylesheet rule with
/// <c>text-overflow: ellipsis</c> (plus <c>white-space: nowrap; overflow: hidden;</c>, and a width or
/// <c>flex-shrink</c> with <c>min-width: 0</c> so the box can be narrower than the text) does the same. A text in
/// pieces (a search match in bold between plain parts) sits in a row with <c>superuser-clip-joined</c>; its last piece
/// takes the ellipsis and the whole row's text is the tooltip.
/// </summary>
public static class SuperuserText
{
	/// <summary>One line, cut with an ellipsis where its box ends; the full text on hover when cut. Returns the label.</summary>
	public static Sandbox.UI.Label Clip( Sandbox.UI.Label label )
	{
		label.AddClass( "superuser-clip" );
		return label;
	}

	/// <summary>
	/// Wraps up to <paramref name="lines"/> lines of <paramref name="lineHeight"/> pixels, then an ellipsis; the full
	/// text on hover when cut. Returns the label.
	/// </summary>
	public static Sandbox.UI.Label Clamp( Sandbox.UI.Label label, int lines, float lineHeight )
	{
		label.AddClass( "superuser-clamp" );
		label.Style.LineHeight = Sandbox.UI.Length.Pixels( lineHeight );
		label.Style.MaxHeight = Sandbox.UI.Length.Pixels( lineHeight * lines );
		return label;
	}

	/// <summary>
	/// A drawn separator between inline items of a row (a small square in the secondary text colour): UI text never
	/// joins items with a dot character. Returns the mark; the row's gap spaces it.
	/// </summary>
	public static Sandbox.UI.Panel Separator( Sandbox.UI.Panel parent )
	{
		return parent.AddChild<Sandbox.UI.Panel>( "superuser-sep" );
	}
}

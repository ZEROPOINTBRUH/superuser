/// <summary>
/// Motion the stylesheet can't start by itself (SuperuserMotion.scss). Each call sets a class once; the stylesheet
/// animates it, so nothing runs per frame and nothing is rebuilt. The root's "reduce-motion" class turns motion into
/// short fades or off.
/// - <see cref="Glow"/>: a changed row's brief glow (600ms), restarted by each change.
/// - <see cref="FadeIn"/>: a section switching in (120ms fade).
/// - <see cref="Reopen"/>: a window coming back on screen (150ms fade and rise, SuperuserWindow.scss).
/// </summary>
public static class SuperuserMotion
{
	/// <summary>
	/// A brief glow over <paramref name="row"/> (600ms): its data just changed. A second call restarts it. The glow is a
	/// clear overlay child (class <c>row-glow</c>, made on the first call), so the row's own tone is untouched.
	/// </summary>
	public static void Glow( Sandbox.UI.Panel row )
	{
		if ( !HasOverlay( row ) ) row.AddChild<Sandbox.UI.Panel>( "row-glow" );
		Restart( row, "glow-a", "glow-b" );
	}

	static bool HasOverlay( Sandbox.UI.Panel row )
	{
		var count = row.ChildrenCount;
		for ( int i = 0; i < count; i++ )
		{
			var child = row.GetChild( i, false );
			if ( child is not null && child.HasClass( "row-glow" ) ) return true;
		}
		return false;
	}

	/// <summary><paramref name="section"/> fades in (120ms), as a section switch does. A second call restarts it.</summary>
	public static void FadeIn( Sandbox.UI.Panel section ) => Restart( section, "fade-in-a", "fade-in-b" );

	/// <summary>A window coming back on screen opens again (150ms fade and rise, as when it was made).</summary>
	public static void Reopen( Sandbox.UI.Panel window ) => Restart( window, "reopen-a", "reopen-b" );

	/// <summary>Whether the root holding <paramref name="panel"/> asks for reduced motion (no counting, no glides).</summary>
	public static bool Calm( Sandbox.UI.Panel panel )
	{
		// Walks parents only, so it allocates nothing and can run every frame
		var at = panel;
		for ( int level = 0; at is not null && level < SuperuserUiLimits.MostDepth; level++ )
		{
			if ( at.HasClass( "reduce-motion" ) ) return true;
			at = at.Parent;
		}
		return false;
	}

	// Two class names for the same animation, so a second call restarts it
	static void Restart( Sandbox.UI.Panel panel, string a, string b )
	{
		var first = panel.HasClass( a );
		panel.SetClass( a, !first );
		panel.SetClass( b, first );
	}
}

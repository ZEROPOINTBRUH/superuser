/// <summary>
/// The UI's motion curve and tween progress, engine-free: every animation eases out (fast start, soft landing) and
/// lasts at most 300ms.
/// </summary>
public static class SuperuserEase
{
	/// <summary><paramref name="t"/> kept in 0..1.</summary>
	public static float Clamp01( float t ) => t < 0f ? 0f : (t > 1f ? 1f : t);

	/// <summary>Cubic ease-out of <paramref name="t"/> (0..1, clamped): 0 → 0, 1 → 1, quick at first.</summary>
	public static float Out( float t )
	{
		var u = 1f - Clamp01( t );
		return 1f - u * u * u;
	}

	/// <summary>How far (0..1) a tween started at <paramref name="start"/> and lasting <paramref name="seconds"/> is at <paramref name="now"/>.</summary>
	public static float Progress( float start, float now, float seconds ) => seconds <= 0f ? 1f : Clamp01( (now - start) / seconds );
}

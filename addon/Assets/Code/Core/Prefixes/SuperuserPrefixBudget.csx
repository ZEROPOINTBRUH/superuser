/// <summary>
/// Work units prefix drawing may spend this frame, shared by preparing keyframes and by parts that run live. A work
/// unit is at most about 150 instructions (see <see cref="SuperuserPrefixEffectProgram"/>). One part's render may need a
/// whole <see cref="Frame"/>, so give each frame that much (<see cref="SuperuserPrefixFrame"/> does).
/// </summary>
public sealed class SuperuserPrefixBudget
{
	/// <summary>The budget for one frame: at most about 1.1M instructions.</summary>
	public const int Frame = 8192;

	public int Remaining { get; private set; }

	public SuperuserPrefixBudget( int units )
	{
		Reset( units );
	}

	/// <summary>Starts a new frame with this many units.</summary>
	public void Reset( int units ) => Remaining = Math.Max( 0, units );

	public void Spend( int units ) => Remaining = Math.Max( 0, Remaining - Math.Max( 0, units ) );
}

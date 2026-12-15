/// <summary>
/// One owner for Escape: the menu backs out one level when the game sees Escape. A control that keeps an Escape for
/// itself (a field closing its suggestions, a key field giving up, find closing) calls <see cref="Take"/>; its escape
/// event runs after the game tick that saw the press, so the menu waits a frame and backs out only when nothing took
/// it since (<see cref="TakenAt"/>). Kept on <see cref="SuperuserUiSystem"/> (no mutable statics in scripts).
/// </summary>
public static class SuperuserEscape
{
	/// <summary>This Escape was used here: the menu doesn't back out for it.</summary>
	public static void Take()
	{
		var system = SuperuserUiSystem.Current();
		if ( system is not null ) system.EscapeTakenAt = RealTime.Now;
	}

	/// <summary>When a control last kept an Escape (<see cref="RealTime.Now"/>; long ago when none did).</summary>
	public static float TakenAt()
	{
		var system = SuperuserUiSystem.Current();
		return system is null ? -100f : system.EscapeTakenAt;
	}
}

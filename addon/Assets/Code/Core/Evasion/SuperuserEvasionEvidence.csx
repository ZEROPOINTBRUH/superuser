/// <summary>One row of evidence behind a score: the signal, the points it added, and what was seen, in plain words.</summary>
public sealed class SuperuserEvasionEvidence
{
	public SuperuserEvasionSignal Signal { get; private set; }
	public int Points { get; private set; }
	public string Text { get; private set; }

	public SuperuserEvasionEvidence( SuperuserEvasionSignal signal, int points, string text )
	{
		Signal = signal;
		Points = points;
		Text = text;
	}
}

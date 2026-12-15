/// <summary>
/// On the host only (never networked, so players' machines don't see it): removes the bait player when the bait
/// check stops moving it (the check was turned off, or CAnticheat stopped), since a check that is off isn't ticked.
/// </summary>
public sealed class CAnticheatBaitKeeper : Component
{
	const double IdleSeconds = 1.5;

	double _idle;

	/// <summary>Tells the keeper the bait check moved it on this tick.</summary>
	public void Keep()
	{
		_idle = 0.0;
	}

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;
		_idle += Math.Min( (double)Time.Delta, 0.1 );
		if ( _idle >= IdleSeconds ) GameObject.Destroy();
	}
}

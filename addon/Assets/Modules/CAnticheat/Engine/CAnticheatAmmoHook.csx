/// <summary>
/// Looks at the magazines of the guns <see cref="CAnticheatAmmoCheck"/> follows once a frame, so every round taken out
/// and every reload is seen between shots. A component on CAnticheat's host-only object, made by the check and gone
/// when CAnticheat stops.
/// </summary>
public sealed class CAnticheatAmmoHook : Component
{
	const double FaultSeconds = 10;

	double _faultedAt = -100;

	public CAnticheatAmmoCheck Check { get; set; }

	protected override void OnUpdate()
	{
		var check = Check;
		if ( check is null ) return;
		try
		{
			check.Poll();
		}
		catch ( Exception e )
		{
			if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
			_faultedAt = RealTime.Now;
			Log.Warning( "CAnticheat: the check ammo failed on a magazine: " + e.Message );
		}
	}
}

/// <summary>
/// Sandbox's explosion events and physics-step thrown-prop watch for CAnticheat's movement checks
/// (<see cref="CAnticheatMotionCheck.Blast"/> and <see cref="CAnticheatMotionCheck.StepProps"/>): a component on
/// CAnticheat's host-only object, put there by the first movement check and gone when CAnticheat stops. Hears every
/// blast Sandbox sets off, also those whose damage god mode drops before any damage event, and watches held or
/// recently thrown props each physics step so players launched by a prop are excused even without impact damage.
/// </summary>
public sealed class CAnticheatBlastHook : Component, Global.IExplosionEvents
{
	const double FaultSeconds = 10;

	double _faultedAt = -100;

	public CAnticheatMotionCheck Check { get; set; }

	public void OnExploded( ExplosionEvent e, GameObject explosion )
	{
		var check = Check;
		if ( check is null || e is null || e.Cancelled ) return;
		try
		{
			check.Blast( e.Position, e.Radius );
		}
		catch ( Exception ex )
		{
			if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
			_faultedAt = RealTime.Now;
			Log.Warning( "CAnticheat: an explosion couldn't be looked at: " + ex.Message );
		}
	}

	protected override void OnFixedUpdate()
	{
		if ( !Networking.IsHost ) return;
		var check = Check;
		if ( check is null ) return;
		try
		{
			check.StepProps();
		}
		catch ( Exception ex )
		{
			if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
			_faultedAt = RealTime.Now;
			Log.Warning( "CAnticheat: a thrown prop couldn't be looked at: " + ex.Message );
		}
	}
}

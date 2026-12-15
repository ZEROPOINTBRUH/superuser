/// <summary>
/// Sandbox's spawn events for one CAnticheat check (<see cref="CAnticheatSandboxSpawnCheck"/>): a component on
/// CAnticheat's host-only object, made by the check and gone when CAnticheat stops. A check that throws is logged once
/// in a while and the event goes on.
/// </summary>
public sealed class CAnticheatSpawnHook : Component, Global.ISpawnEvents
{
	const double FaultSeconds = 10;

	double _faultedAt = -100;

	public CAnticheatSandboxSpawnCheck Check { get; set; }

	public void OnSpawn( Global.ISpawnEvents.SpawnData e )
	{
		var check = Check;
		if ( check is null || e.Cancelled ) return;
		try
		{
			check.Spawning( e );
		}
		catch ( Exception ex )
		{
			Fault( check, ex );
		}
	}

	public void OnPostSpawn( Global.ISpawnEvents.PostSpawnData e )
	{
		var check = Check;
		if ( check is null || e.Objects is null ) return;
		try
		{
			check.Spawned( e );
		}
		catch ( Exception ex )
		{
			Fault( check, ex );
		}
	}

	void Fault( CAnticheatCheck check, Exception e )
	{
		if ( RealTime.Now - _faultedAt < FaultSeconds ) return;
		_faultedAt = RealTime.Now;
		Log.Warning( $"CAnticheat: the check {check.Id()} failed on a spawn: {e.Message}" );
	}
}

/// <summary>
/// Drives CAnticheat on the host: a component on a host-only object that CAnticheat makes when it starts and destroys
/// when it stops; its update is CAnticheat's tick, and it hears the scene's damage events for the checks.
/// </summary>
public sealed class CAnticheatTicker : Component, Component.IDamageable.IEvents
{
	public CAnticheatModule Module { get; set; }

	protected override void OnFixedUpdate()
	{
		var module = Module;
		if ( module is not null && module.Config.On ) module.AimHealth.Tick( RealTime.NowDouble );
	}

	protected override void OnUpdate()
	{
		var module = Module;
		if ( module is not null ) module.Tick();
	}

	public void OnDamaging( Component.IDamageable.DamageEvent e )
	{
		var module = Module;
		if ( module is not null && e is not null ) module.Damaging( e );
	}
}

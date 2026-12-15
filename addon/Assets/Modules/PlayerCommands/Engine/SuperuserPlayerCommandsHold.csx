/// <summary>
/// At the start of each scene tick, on every machine, before the player's controller reads the input: a player the
/// host holds (frozen or jailed) or an admin spectating loses the movement and actions they may not use this tick
/// (<see cref="SuperuserPlayerCommandsLocal.HoldInput"/>). An interface the engine calls, not a frame listener: a
/// script reload breaks the delegates the engine holds, never an interface call.
/// </summary>
public sealed class SuperuserPlayerCommandsHold : GameObjectSystem, Component.ISceneStage
{
	const float FindSeconds = 1f;

	SuperuserPlayerCommandsNet _net;
	float _lookedAt = -100f;

	public SuperuserPlayerCommandsHold( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( Scene.IsEditor ) return;
		if ( (_net is null || !_net.IsValid()) && RealTime.Now - _lookedAt >= FindSeconds )
		{
			_lookedAt = RealTime.Now;
			_net = SuperuserPlayerCommandsNet.Find( Scene );
		}

		if ( _net is not null && _net.IsValid() ) _net.Machine.HoldInput( _net );
	}

	public void End()
	{
	}
}

/// <summary>
/// At the start of each scene tick, before the player's controller reads the input: on a vanished player's own
/// machine the game's adapter takes away the actions that would show them or touch the world
/// (<see cref="SuperuserGameAdapter.Quiet"/>). The host refuses those actions as well; this keeps an honest game from
/// even trying (no gunfire sound from nowhere). An interface the engine calls, not a frame listener, so a script
/// reload doesn't break it.
/// </summary>
public sealed class SuperuserVanishInput : GameObjectSystem, Component.ISceneStage
{
	const float FindSeconds = 1f;

	SuperuserHost _host;
	float _lookedAt = -100f;

	public SuperuserVanishInput( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( Scene.IsEditor ) return;
		if ( (_host is null || !_host.IsValid()) && RealTime.Now - _lookedAt >= FindSeconds )
		{
			_lookedAt = RealTime.Now;
			_host = SuperuserHost.Find( Scene );
		}

		if ( _host is null || !_host.IsValid() || !_host.Vanish.IsLocalVanished ) return;
		var adapter = _host.Adapter;
		if ( adapter is not null ) adapter.Quiet();
	}

	public void End()
	{
	}
}

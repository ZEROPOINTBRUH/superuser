/// <summary>
/// At the start of each scene tick, on every machine, before the player's controller reads input: stops noclip when
/// this player's rank denies <see cref="SuperuserGameplaySettings.AllowNoclip"/>.
/// </summary>
public sealed class SuperuserGameplayHold : GameObjectSystem, Component.ISceneStage
{
	const float FindSeconds = 1f;

	SuperuserGameplayNet _net;
	float _lookedAt = -100f;

	public SuperuserGameplayHold( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( Scene.IsEditor ) return;
		if ( (_net is null || !_net.IsValid()) && RealTime.Now - _lookedAt >= FindSeconds )
		{
			_lookedAt = RealTime.Now;
			_net = SuperuserGameplayNet.Find( Scene );
		}

		if ( _net is null || !_net.IsValid() ) return;
		_net.HoldNoclip();
		_net.ZoneEditor.Capture( _net );
	}

	public void End()
	{
	}
}

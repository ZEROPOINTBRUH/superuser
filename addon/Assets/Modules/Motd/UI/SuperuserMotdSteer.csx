/// <summary>
/// While the message of the day is on screen the cursor is its own: at the start of each scene tick, before the
/// player's controller reads the input, mouse look stops (as the admin menu does). The screen is looked for again at
/// most once a second while there is none. An interface the engine calls, so a script reload can't break it.
/// </summary>
public sealed class SuperuserMotdSteer : GameObjectSystem, Component.ISceneStage
{
	const float FindSeconds = 1f;

	SuperuserMotdScreen _screen;
	float _foundAt = -100f;

	public SuperuserMotdSteer( Scene scene ) : base( scene )
	{
	}

	public void Start()
	{
		if ( Scene.IsEditor ) return;
		if ( (_screen is null || !_screen.IsValid()) && RealTime.Now - _foundAt > FindSeconds )
		{
			_foundAt = RealTime.Now;
			_screen = Scene.GetAllComponents<SuperuserMotdScreen>().FirstOrDefault();
		}

		if ( _screen is not null && _screen.IsValid() && _screen.IsOpen ) Input.AnalogLook = Angles.Zero;
	}

	public void End()
	{
	}
}

/// <summary>
/// Gives every machine playing a game scene its admin menu object (<see cref="SuperuserMenu.Ensure"/>), checked at the
/// start of each scene tick until it exists, and lets the open menu steer the input there, before the player's
/// controller reads it (<see cref="SuperuserMenu.Steer"/>). An interface the engine calls, not a frame listener: a
/// script reload breaks the delegates the engine holds (Listen callbacks), never an interface call.
/// </summary>
public sealed class SuperuserMenuBoot : GameObjectSystem, Component.ISceneStage
{
	public const float SettleSeconds = 3f;

	GameObject _holder;
	SuperuserMenu _menu;

	public SuperuserMenuBoot( Scene scene ) : base( scene )
	{
		Warm( scene );
	}

	// Under the loading screen (scene systems are made there) the menu's heaviest types compile, on machines that had
	// the menu before, so the first build in play is short; players who never had it pay nothing. A throwaway menu, the
	// frame and every section built once: a type's methods compile on their first call, not with the type, so only
	// running them moves the cost here (measured: a constructor alone left 360 ms steps in play). Once a process: scenes
	// made later (a dupe's icon render, a 3D skybox, the next map) skip it; the first game scene decides, with or
	// without ui.json. Nothing here may stop the scene being made, so it catches everything. (No top-level static for
	// "once": scene systems are made before those are set.)
	static void Warm( Scene scene )
	{
		var started = System.DateTime.UtcNow.Ticks;
		SuperuserMenuRoot root = null;
		try
		{
			if ( scene.IsEditor || AlreadyWarmed() || !FileSystem.Data.FileExists( "superuser/ui.json" ) ) return;
			var data = new SuperuserMenuData();
			data.SetAccess( true, true, null );
			root = new SuperuserMenuRoot();
			root.Data = data;
			root.Warm();
			root.Delete( true );
			Log.Info( "Superuser menu: prewarmed while loading in " + ((System.DateTime.UtcNow.Ticks - started) / 10000.0).ToString( "0" ) + " ms" );
		}
		catch ( System.Exception e )
		{
			if ( root is not null ) root.Delete( true );
			Log.Warning( "Superuser menu: the loading-screen prewarm failed and was skipped: " + e.Message );
		}
	}

	// Whether this process already prewarmed (a script reload starts it over, which only costs one more prewarm). A
	// readonly holder, as scripts can't keep a mutable static and top-level statics aren't set yet when systems are made
	static readonly List<string> Warmed = new List<string>();

	static bool AlreadyWarmed()
	{
		if ( Warmed.Count > 0 ) return true;
		Warmed.Add( "warmed" );
		return false;
	}

	public void Start()
	{
		// Scenes made for a moment (a dupe's icon render ticks 0.9 s, a 3D skybox) never get a menu: it boots 3 s in
		if ( SuperuserHost.IsEditing( Scene ) || Time.Now < SettleSeconds ) return;
		if ( !_holder.IsValid() )
		{
			_holder = SuperuserMenu.Ensure( Scene );
			_menu = null;
		}
		if ( _menu is null && _holder.IsValid() ) _menu = _holder.GetComponent<SuperuserMenu>();
		// Before any component's update: the open menu takes the look (and the movement when frozen) from the player
		if ( _menu is not null && _menu.IsValid() ) _menu.Steer();
	}

	public void End()
	{
	}
}

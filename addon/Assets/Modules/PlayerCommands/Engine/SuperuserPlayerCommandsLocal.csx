/// <summary>
/// What every machine does for its own player: while the host holds them, no movement or actions (frozen: they stay
/// on their spot; jailed: no weapons, tools, noclip or suicide); moves and pushes the host asks for; an admin's
/// spectating camera; announcements in the chat box and the middle of the screen.
/// </summary>
public sealed class SuperuserPlayerCommandsLocal
{
	const float SnapDistance = 2f;
	const float SpectateDistance = 120f;
	const float BannerSeconds = 8f;

	string _held = "";
	string _mode = "";
	Vector3 _anchor;
	string _watching = "";
	SuperuserPlayerCommandsIds _ids = new SuperuserPlayerCommandsIds();
	Angles _watchAngles;
	SuperuserPlayerCommandsBanner _banner;
	List<string> _frozenActions = new List<string> { "jump", "duck", "run", "walk", "attack1", "attack2", "reload", "use", "noclip", "die", "drop", "undo", "flashlight" };
	List<string> _jailedActions = new List<string> { "attack1", "attack2", "reload", "noclip", "die", "drop", "undo" };

	/// <summary>Whether this machine's player is held now ("f" frozen, "j" jailed, "b" both, "" free).</summary>
	public string Mode => _mode;

	/// <summary>The Steam ID this admin is spectating, or "".</summary>
	public string Watching => _watching;

	public void Update( SuperuserPlayerCommandsNet net )
	{
		if ( net.Held != _held ) Read( net.Held );
	}

	/// <summary>
	/// At the start of each tick, before the player's controller reads the input (from <see cref="SuperuserPlayerCommandsHold"/>):
	/// a held player's movement and actions are taken away, and a frozen one stays on their spot with no velocity.
	/// </summary>
	public void HoldInput( SuperuserPlayerCommandsNet net )
	{
		if ( net.Held != _held ) Read( net.Held );
		if ( _watching != "" )
		{
			_watchAngles = _watchAngles + Input.AnalogLook;
			_watchAngles = new Angles( _watchAngles.pitch.Clamp( -89f, 89f ), _watchAngles.yaw, 0f );
			Input.AnalogLook = Angles.Zero;
		}

		var frozen = _mode == "f" || _mode == "b";
		if ( !frozen && _mode != "j" && _watching == "" ) return;
		var actions = frozen || _watching != "" ? _frozenActions : _jailedActions;
		foreach ( var action in actions ) Input.Clear( action );
		if ( !frozen && _watching == "" ) return;
		Input.AnalogMove = Vector3.Zero;
		if ( frozen ) Pin();
	}

	// A frozen player: no velocity, no wish to move, and back on the spot if anything moved them
	void Pin()
	{
		var player = Player.FindLocalPlayer();
		if ( player is null || !player.IsValid() || player.Controller is null ) return;
		player.Controller.WishVelocity = Vector3.Zero;
		if ( player.Controller.Body is not null ) player.Controller.Body.Velocity = Vector3.Zero;
		if ( player.WorldPosition.Distance( _anchor ) <= SnapDistance ) return;
		player.WorldPosition = _anchor;
		player.Transform.ClearInterpolation();
	}

	// This machine's entry in the host's list of held players
	void Read( string held )
	{
		_held = held ?? "";
		_mode = "";
		var local = Connection.Local is null ? "" : Connection.Local.SteamId.ToString();
		if ( local == "" || _held == "" ) return;
		var entries = _held.Split( ';' );
		for ( var i = 0; i < entries.Length && i < SuperuserPlayerCommandsWorld.MaximumHeld; i++ )
		{
			var parts = entries[i].Split( ' ' );
			if ( parts.Length != 5 || parts[0] != local ) continue;
			_mode = parts[1];
			_anchor = new Vector3( Tenths( parts[2] ), Tenths( parts[3] ), Tenths( parts[4] ) );
			return;
		}
	}

	static float Tenths( string text )
	{
		var negative = text.StartsWith( "-" );
		var digits = negative ? text.Substring( 1 ) : text;
		if ( !SuperuserSteamId.IsDigits( digits ) || digits.Length > 9 ) return 0f;
		long value = 0;
		foreach ( var character in digits ) value = value * 10 + (character - '0');
		return (negative ? -value : value) / 10f;
	}

	/// <summary>Moves this machine's own player (the host asked).</summary>
	public static void MoveOwn( Vector3 position, float yaw, bool turn )
	{
		var player = Player.FindLocalPlayer();
		if ( player is null || !player.IsValid() ) return;
		player.WorldPosition = position;
		player.Transform.ClearInterpolation();
		if ( player.Controller is null ) return;
		if ( player.Controller.Body is not null ) player.Controller.Body.Velocity = Vector3.Zero;
		if ( turn ) player.Controller.EyeAngles = new Angles( 0f, yaw, 0f );
	}

	/// <summary>Throws this machine's own player (the host asked).</summary>
	public static void PushOwn( Vector3 velocity )
	{
		var player = Player.FindLocalPlayer();
		if ( player is null || !player.IsValid() || player.Controller is null || player.Controller.Body is null ) return;
		player.Controller.PreventGrounding( 0.3f );
		player.Controller.Body.Velocity = player.Controller.Body.Velocity + velocity;
	}

	// ---- Spectating (an admin's machine)

	public void Watch( string steamId )
	{
		_watching = steamId;
		var camera = Game.ActiveScene is null ? null : Game.ActiveScene.Camera;
		_watchAngles = camera is null ? Angles.Zero : camera.WorldRotation.Angles();
	}

	/// <summary>After the game placed the camera: an orbit around the watched player (the camera stays where it was while they are dead).</summary>
	public void Spectate( SuperuserPlayerCommandsNet net )
	{
		if ( _watching == "" ) return;
		var connection = _ids.Find( _watching );
		if ( connection is null )
		{
			_watching = "";
			Sandbox.Platform.Chat.AddText( "The player you were spectating left; spectating ended." );
			return;
		}

		var target = Player.FindForConnection( connection );
		var camera = net.Scene.Camera;
		if ( target is null || !target.IsValid() || camera is null ) return;
		var centre = target.EyeTransform.Position;
		var wanted = centre - _watchAngles.Forward * SpectateDistance;
		var trace = net.Scene.Trace.Ray( centre, wanted ).Radius( 4f ).IgnoreGameObjectHierarchy( target.GameObject ).WithoutTags( "trigger", "ragdoll" ).Run();
		camera.WorldPosition = trace.Hit ? trace.EndPosition : wanted;
		camera.WorldRotation = _watchAngles.ToRotation();
	}

	// ---- Announcements

	public void Announce( SuperuserPlayerCommandsNet net, string text )
	{
		Sandbox.Platform.Chat.AddText( "Announcement: " + text );
		if ( _banner is null || !_banner.IsValid() ) _banner = SuperuserPlayerCommandsBanner.Create( net.Scene );
		if ( _banner is not null ) _banner.Show( text, BannerSeconds );
	}

	public void Clear()
	{
		_watching = "";
		_mode = "";
		if ( _banner is not null && _banner.IsValid() ) _banner.GameObject.Destroy();
		_banner = null;
	}
}

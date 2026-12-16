/// <summary>One local edit session. No world objects, synced outlines or persistent draw calls.</summary>
public sealed class SuperuserGameplayZoneEditor
{
	static readonly string[] Colours = new[] { "#39DCAC", "#50BFFF", "#AC83FF", "#FF6483", "#FFAB48", "#F3E55C", "#FFFFFF" };
	SuperuserGameplayZone _zone;
	Color _colour;
	SuperuserGameplayZoneHud _hud;
	bool _changed;
	Vector3 _aim;
	bool _hit;
	bool _close;

	public static string NextColour( string current )
	{
		for ( int i = 0; i < Colours.Length; i++ ) if ( current == Colours[i] ) return Colours[(i + 1) % Colours.Length];
		return Colours[0];
	}

	public void Show( string json )
	{
		_zone = string.IsNullOrEmpty( json ) ? null : SuperuserGameplayZone.Read( SuperuserJson.Parse( json ) );
		_hit = false;
		_close = false;
		if ( _zone is null )
		{
			if ( _hud is not null && _hud.IsValid ) _hud.Delete( true );
			_hud = null;
			return;
		}
		_colour = Color.Parse( _zone.Colour ) ?? Color.White;
		_changed = true;
	}

	void UpdateHud( Scene scene, CameraComponent camera )
	{
		if ( _hud is null || !_hud.IsValid )
		{
			var layer = scene.Get<HudLayer>();
			if ( !layer.IsValid() || layer.Canvas is null || !layer.Canvas.IsValid ) return;
			_hud = layer.Canvas.Parent.AddChild( new SuperuserGameplayZoneHud() );
			_changed = true;
		}
		if ( _changed )
		{
			_hud.Present( _zone, _colour );
			_changed = false;
		}
		_hud.Aim( camera, _zone.Points, _close, _hit );
	}

	public void Capture( SuperuserGameplayNet net )
	{
		if ( _zone is null || Mouse.Visible ) return;
		var place = Input.Pressed( "attack1" );
		var undo = Input.Pressed( "attack2" );
		var save = Input.Pressed( "reload" );
		var colour = Input.Pressed( "use" );
		Input.Clear( "attack1" );
		Input.Clear( "attack2" );
		Input.Clear( "reload" );
		Input.Clear( "use" );
		if ( Input.EscapePressed || Input.Keyboard.Pressed( "escape" ) )
		{
			Input.EscapePressed = false;
			net.ZoneAction( "cancel", Vector3.Zero );
		}
		else if ( save || (place && _close) ) net.ZoneAction( "save", Vector3.Zero );
		else if ( undo ) net.ZoneAction( "undo", Vector3.Zero );
		else if ( colour ) net.ZoneAction( "color", Vector3.Zero );
		else if ( place && _hit ) net.ZoneAction( "point", _aim );
	}

	public void Draw( Scene scene )
	{
		if ( _zone is null ) return;
		var camera = scene.Camera;
		var player = Player.FindLocalPlayer();
		_hit = false;
		_close = false;
		if ( !camera.IsValid() || !player.IsValid() ) return;
		var start = camera.WorldPosition;
		var trace = scene.Trace.Ray( start, start + camera.WorldRotation.Forward * 16384f ).IgnoreGameObjectHierarchy( player.GameObject ).WithoutTags( "trigger" ).Run();
		_hit = trace.Hit && !trace.StartedSolid;
		_aim = trace.EndPosition;
		var points = _zone.Points;
		var draw = scene.DebugOverlay;
		var n = points.Count;
		_close = _hit && n >= 3 && _aim.Distance( points[0] ) <= 12f;
		UpdateHud( scene, camera );
		for ( int i = 0; i < n; i++ )
		{
			var a = points[i];
			var b = points[(i + 1) % n];
			var bottom = a.WithZ( _zone.Low.z );
			var top = a.WithZ( _zone.High.z );
			draw.Line( bottom, top, _colour.WithAlpha( 0.5f ), overlay: true );
			if ( i == n - 1 && n < 3 ) continue;
			draw.Line( a, b, _colour, overlay: true );
			draw.Line( bottom, b.WithZ( _zone.Low.z ), _colour.WithAlpha( 0.45f ), overlay: true );
			draw.Line( top, b.WithZ( _zone.High.z ), _colour.WithAlpha( 0.7f ), overlay: true );
		}
		if ( !_hit || _close || n == SuperuserGameplayZone.MaxPoints ) return;
		if ( n > 0 ) draw.Line( points[n - 1], _aim, Color.White, overlay: true );
		if ( n > 1 ) draw.Line( points[0], _aim, _colour.WithAlpha( 0.5f ), overlay: true );
	}
}

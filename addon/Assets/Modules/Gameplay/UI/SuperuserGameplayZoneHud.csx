/// <summary>Local to the editing player. Keep the controls and corner labels on Sandbox's HUD scale.</summary>
public sealed class SuperuserGameplayZoneHud : Sandbox.UI.Panel
{
	// Editor-hosted clients don't receive loose stylesheets. Parse once per edit, never per point.
	const string Sheet = ".zone-card { position: absolute; width: 334px; top: 9vh; left: 2vw; padding: 16px; gap: 12px; flex-direction: column; background-color: #121316; color: #ececee; font-family: Gothic A1; font-size: 16px; font-weight: 600; border: 1px solid rgba(255,255,255,0.12); }"
		+ ".zone-row { align-items: center; gap: 8px; }"
		+ ".zone-icon { font-family: Superuser Icons; font-size: 17px; font-weight: 400; }"
		+ ".zone-kind { font-family: Roboto Mono; font-size: 13px; letter-spacing: 1px; color: #bfc1c8; flex-grow: 1; }"
		+ ".zone-private { align-items: center; gap: 5px; font-size: 14px; color: #bfc1c8; }"
		+ ".zone-title { font-size: 23px; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }"
		+ ".zone-stats { background-color: #1c1d21; padding: 10px 12px; justify-content: space-between; }"
		+ ".zone-stat { flex-direction: column; gap: 3px; }"
		+ ".zone-label { color: #b1b4bd; font-size: 14px; }"
		+ ".zone-value { font-family: Roboto Mono; font-size: 16px; }"
		+ ".zone-chip { width: 13px; height: 13px; border: 1px solid rgba(255,255,255,0.28); }"
		+ ".zone-controls { flex-direction: column; gap: 7px; }"
		+ ".zone-action { flex-basis: 0; flex-grow: 1; align-items: center; gap: 8px; }"
		+ ".zone-key { font-family: Roboto Mono; font-size: 14px; min-width: 42px; max-width: 70px; text-align: center; padding: 3px 6px; background-color: #303239; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }"
		+ ".zone-hint { color: #c7cad2; font-size: 15px; }"
		+ ".zone-aim { position: absolute; top: 50%; left: 50%; margin: -5px; width: 10px; height: 10px; border: 2px solid #121316; border-radius: 50%; background-color: white; }"
		+ ".zone-pin { position: absolute; width: 24px; height: 24px; border-radius: 50%; background-color: #121316; border: 2px solid white; align-items: center; justify-content: center; }"
		+ ".zone-number { font-family: Roboto Mono; font-size: 14px; font-weight: 700; color: white; }";

	Sandbox.UI.Label _title;
	Sandbox.UI.Label _points;
	Sandbox.UI.Label _height;
	Sandbox.UI.Label _hex;
	Sandbox.UI.Label _hint;
	Sandbox.UI.Label _first;
	Sandbox.UI.Panel _aim;
	bool _valid;
	Sandbox.UI.Panel _chip;
	Sandbox.UI.Panel _save;
	Sandbox.UI.Panel _undo;
	Sandbox.UI.Panel _markers;
	List<Sandbox.UI.Panel> _pins = new List<Sandbox.UI.Panel>();
	string _instruction;
	bool _closing;

	public SuperuserGameplayZoneHud()
	{
		Style.Position = Sandbox.UI.PositionMode.Absolute;
		Style.Width = Sandbox.UI.Length.Percent( 100f );
		Style.Height = Sandbox.UI.Length.Percent( 100f );
		Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		StyleSheet.Parse( Sheet, false );
		_aim = AddChild<Sandbox.UI.Panel>( "zone-aim" );
		_markers = AddChild<Sandbox.UI.Panel>();
		var card = AddChild<Sandbox.UI.Panel>( "zone-card" );
		var header = card.AddChild<Sandbox.UI.Panel>( "zone-row" );
		header.AddChild( new Sandbox.UI.Label( SuperuserIcons.Glyph( "frame" ), "zone-icon" ) );
		header.AddChild( new Sandbox.UI.Label( "PROP-FREE AREA", "zone-kind" ) );
		var privacy = header.AddChild<Sandbox.UI.Panel>( "zone-private" );
		privacy.AddChild( new Sandbox.UI.Label( SuperuserIcons.Glyph( "eye-off" ), "zone-icon" ) );
		privacy.AddChild( new Sandbox.UI.Label( "Only you" ) );
		_title = card.AddChild( new Sandbox.UI.Label( "", "zone-title" ) );
		var stats = card.AddChild<Sandbox.UI.Panel>( "zone-stats" );
		_points = Metric( stats, "Points" );
		_height = Metric( stats, "Height" );
		_hex = Metric( stats, "Color" );
		var controls = card.AddChild<Sandbox.UI.Panel>( "zone-controls" );
		var row = controls.AddChild<Sandbox.UI.Panel>( "zone-row" );
		Binding( row, "attack1", "Add point" );
		_undo = Binding( row, "attack2", "Undo" );
		row = controls.AddChild<Sandbox.UI.Panel>( "zone-row" );
		Binding( row, "use", "Color" );
		_save = Binding( row, "reload", "Save" );
		_hint = card.AddChild( new Sandbox.UI.Label( "", "zone-hint" ) );
	}

	Sandbox.UI.Label Metric( Sandbox.UI.Panel parent, string title )
	{
		var cell = parent.AddChild<Sandbox.UI.Panel>( "zone-stat" );
		cell.AddChild( new Sandbox.UI.Label( title, "zone-label" ) );
		var row = cell.AddChild<Sandbox.UI.Panel>( "zone-row" );
		if ( title == "Color" ) _chip = row.AddChild<Sandbox.UI.Panel>( "zone-chip" );
		return row.AddChild( new Sandbox.UI.Label( "", "zone-value" ) );
	}

	static Sandbox.UI.Panel Binding( Sandbox.UI.Panel parent, string action, string caption )
	{
		var key = Input.GetButtonOrigin( action, false );
		if ( key == "MOUSE1" ) key = "LMB";
		if ( key == "MOUSE2" ) key = "RMB";
		var row = parent.AddChild<Sandbox.UI.Panel>( "zone-action" );
		row.AddChild( new Sandbox.UI.Label( key, "zone-key" ) );
		row.AddChild( new Sandbox.UI.Label( caption ) );
		return row;
	}

	public void Present( SuperuserGameplayZone zone, Color colour )
	{
		var count = zone.Points.Count;
		_title.Text = zone.Name;
		_points.Text = count + " / " + SuperuserGameplayZone.MaxPoints;
		_height.Text = zone.Height + " u";
		_hex.Text = zone.Colour.Substring( 1 );
		_chip.Style.BackgroundColor = colour;
		_undo.Style.Opacity = count == 0 ? 0.4f : 1f;
		_valid = zone.Problem() is null;
		_save.Style.Opacity = _valid ? 1f : 0.4f;
		_instruction = count < 3 ? "Place at least 3 points" : _valid ? "Click point 1 to finish" : "Fix the outline or undo";
		_closing = false;
		_hint.Text = _instruction + "   ·   Esc to cancel";
		for ( int i = 0; i < count; i++ )
		{
			if ( i == _pins.Count )
			{
				var pin = _markers.AddChild<Sandbox.UI.Panel>( "zone-pin" );
				var label = pin.AddChild( new Sandbox.UI.Label( (i + 1).ToString(), "zone-number" ) );
				if ( i == 0 ) _first = label;
				_pins.Add( pin );
			}
			_pins[i].Style.Set( "border-color", i == 0 ? "white" : zone.Colour );
			if ( i == 0 )
			{
				_pins[i].Style.BackgroundColor = colour;
				_first.Style.FontColor = colour.r * 0.299f + colour.g * 0.587f + colour.b * 0.114f > 0.55f ? Color.Black : Color.White;
			}
		}
		for ( int i = count; i < _pins.Count; i++ ) _pins[i].Style.Display = Sandbox.UI.DisplayMode.None;
	}

	public void Aim( CameraComponent camera, List<Vector3> points, bool close, bool hit )
	{
		_aim.Style.Display = hit && !close && points.Count < SuperuserGameplayZone.MaxPoints ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		close = close && _valid;
		if ( _closing != close )
		{
			_closing = close;
			_hint.Text = (close ? "Click to save" : _instruction) + "   ·   Esc to cancel";
		}
		var forward = camera.WorldRotation.Forward;
		var origin = camera.WorldPosition;
		var scale = ScaleFromScreen;
		for ( int i = 0; i < points.Count; i++ )
		{
			var ahead = Vector3.Dot( forward, points[i] - origin ) > 0f;
			var pin = _pins[i];
			pin.Style.Display = ahead ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
			if ( !ahead ) continue;
			var pos = camera.PointToScreenPixels( points[i] ) * scale;
			pin.Style.Left = Sandbox.UI.Length.Pixels( pos.x - 12f );
			pin.Style.Top = Sandbox.UI.Length.Pixels( pos.y - 12f );
		}
	}
}

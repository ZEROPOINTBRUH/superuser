/// <summary>
/// Vanish on the HUD (this machine only, never networked), while anyone is vanished: the vanished player's own
/// reminder at the top of the screen, and for staff a marker over each vanished player (the vanished icon and their
/// name, also through walls: only staff see it). Styled in code, because joins of an editor-hosted game receive no
/// stylesheets; ignores the mouse. Made and removed by <see cref="SuperuserVanishView"/>.
/// </summary>
public sealed class SuperuserVanishHud : PanelComponent
{
	public const int MaximumMarkers = 32;
	// Above the head and Sandbox's nameplate
	const float HeadHeight = 100f;

	Sandbox.UI.Panel _self;
	Label _selfLabel;
	int _localeVersion = -1;
	List<Sandbox.UI.Panel> _markers;
	List<Label> _names = new List<Label>();
	public static SuperuserVanishHud Create( Scene scene )
	{
		if ( scene is null ) return null;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser vanish";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 850;
		return holder.Components.Create<SuperuserVanishHud>();
	}

	protected override void OnTreeFirstBuilt()
	{
		var root = Panel;
		root.Style.Position = PositionMode.Absolute;
		root.Style.Left = Length.Percent( 0f );
		root.Style.Top = Length.Percent( 0f );
		root.Style.Width = Length.Percent( 100f );
		root.Style.Height = Length.Percent( 100f );
		root.Style.PointerEvents = PointerEvents.None;

		_self = Chip( root );
		_self.Style.Position = PositionMode.Absolute;
		_self.Style.Top = Length.Pixels( 16f );
		_self.Style.Left = Length.Percent( 50f );
		_self.Style.Display = DisplayMode.None;
		_selfLabel = AddText( _self, SuperuserLocale.Text( "VANISHED" ), SuperuserLocale.NeedsCjkFont() ? "Superuser CJK" : "Roboto Mono", 12f, new Color( 0.88f, 0.66f, 0.29f ) );
		_localeVersion = SuperuserLocale.Version();

		_markers = new List<Sandbox.UI.Panel>();
		for ( var i = 0; i < MaximumMarkers; i++ )
		{
			var marker = Chip( root );
			marker.Style.Position = PositionMode.Absolute;
			marker.Style.Display = DisplayMode.None;
			_markers.Add( marker );
			_names.Add( AddText( marker, "", "Gothic A1", 13f, new Color( 0.93f, 0.93f, 0.93f ) ) );
		}
	}

	// A small dark well with the vanished icon in amber
	static Sandbox.UI.Panel Chip( Sandbox.UI.Panel parent )
	{
		var chip = parent.AddChild<Sandbox.UI.Panel>();
		chip.Style.FlexDirection = FlexDirection.Row;
		chip.Style.AlignItems = Align.Center;
		chip.Style.BackgroundColor = new Color( 0.07f, 0.075f, 0.086f, 0.85f );
		chip.Style.PaddingLeft = Length.Pixels( 8f );
		chip.Style.PaddingRight = Length.Pixels( 8f );
		chip.Style.PaddingTop = Length.Pixels( 4f );
		chip.Style.PaddingBottom = Length.Pixels( 4f );
		chip.Style.Set( "transform", "translateX( -50% )" );
		var icon = chip.AddChild( new Label( SuperuserIcons.Glyph( "eye-off" ) ) );
		icon.Style.FontFamily = "Superuser Icons";
		icon.Style.FontSize = Length.Pixels( 16f );
		icon.Style.Width = Length.Pixels( 16f );
		icon.Style.Height = Length.Pixels( 16f );
		icon.Style.FontColor = new Color( 0.88f, 0.66f, 0.29f );
		icon.Style.MarginRight = Length.Pixels( 6f );
		return chip;
	}

	static Label AddText( Sandbox.UI.Panel parent, string text, string font, float size, Color colour )
	{
		var label = parent.AddChild( new Label( text ) );
		label.Style.FontFamily = font;
		label.Style.FontSize = Length.Pixels( size );
		label.Style.FontColor = colour;
		return label;
	}

	protected override void OnUpdate()
	{
		if ( _self is null ) return;
		var locale = SuperuserLocale.Version();
		if ( locale != _localeVersion && _selfLabel is not null )
		{
			_localeVersion = locale;
			_selfLabel.Text = SuperuserLocale.Text( "VANISHED" );
			_selfLabel.Style.FontFamily = SuperuserLocale.NeedsCjkFont() ? "Superuser CJK" : "Roboto Mono";
		}
		var host = SuperuserHost.Find( Scene );
		if ( host is null ) return;
		var view = host.Vanish;
		var display = view.IsLocalVanished ? DisplayMode.Flex : DisplayMode.None;
		if ( _self.Style.Display != display ) _self.Style.Display = display;
		Place( host, view );
	}

	// One marker over each vanished player this machine can see, other than its own player
	void Place( SuperuserHost host, SuperuserVanishView view )
	{
		var camera = Scene.Camera;
		var adapter = host.Adapter;
		var used = 0;
		if ( camera is not null && adapter is not null && view.CanSee )
		{
			foreach ( var connection in Connection.All )
			{
				if ( used >= MaximumMarkers ) break;
				if ( connection == Connection.Local || !view.IsOnlineVanished( connection ) ) continue;
				var body = adapter.Body( connection );
				if ( body is null || !body.IsValid() ) continue;
				var head = body.WorldPosition + Vector3.Up * HeadHeight;
				if ( (head - camera.WorldPosition).Dot( camera.WorldRotation.Forward ) <= 0f ) continue;
				var screen = camera.PointToScreenPixels( head ) * Panel.ScaleFromScreen;
				var marker = _markers[used];
				marker.Style.Left = Length.Pixels( screen.x );
				marker.Style.Top = Length.Pixels( screen.y );
				marker.Style.Display = DisplayMode.Flex;
				var name = connection.DisplayName;
				if ( _names[used].Text != name ) _names[used].Text = name;
				used++;
			}
		}

		for ( var i = used; i < _markers.Count; i++ )
			if ( _markers[i].Style.Display != DisplayMode.None ) _markers[i].Style.Display = DisplayMode.None;
	}
}

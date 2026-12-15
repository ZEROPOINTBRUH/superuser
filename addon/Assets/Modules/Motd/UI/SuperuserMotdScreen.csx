/// <summary>
/// The message of the day on a player's screen: a client-only object with its own <c>ScreenPanel</c>, made the first
/// time the message shows. Open, a backdrop over the whole screen dims it and takes the mouse (the cursor shows and
/// mouse look stops, <see cref="SuperuserMotdSteer"/>); the window sits in the middle (smaller screens shrink it to
/// fit). Only its close button puts it away, and only once the wait is over: Escape doesn't.
/// </summary>
public sealed class SuperuserMotdScreen : PanelComponent
{
	const string ObjectName = "Superuser MOTD Screen";
	const float Margin = 40f;

	Sandbox.UI.Panel _backdrop;
	SuperuserMotdView _view;
	SuperuserMotdDocument _document;
	bool _open;
	float _scale = -1f;

	public static void OpenIn( Scene scene, SuperuserMotdDocument document )
	{
		var screen = Ensure( scene );
		if ( screen is not null ) screen.Open( document );
	}

	public static void CloseIn( Scene scene )
	{
		if ( scene is null ) return;
		foreach ( var screen in scene.GetAllComponents<SuperuserMotdScreen>() )
			if ( screen.IsValid() ) screen.Close();
	}

	static SuperuserMotdScreen Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return null;
		foreach ( var existing in scene.GetAllComponents<SuperuserMotdScreen>() )
			if ( existing.IsValid() ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		var panel = holder.Components.Create<ScreenPanel>();
		panel.ZIndex = 230;
		return holder.Components.Create<SuperuserMotdScreen>();
	}

	public void Open( SuperuserMotdDocument document )
	{
		_document = document;
		if ( Panel is null ) return;
		Close();
		_open = true;
		// The backdrop takes the mouse (as the menu's root does): set in code, so the cursor never waits on a stylesheet
		_backdrop = Panel.AddChild<Sandbox.UI.Panel>();
		_backdrop.Style.Position = Sandbox.UI.PositionMode.Absolute;
		_backdrop.Style.Left = Sandbox.UI.Length.Pixels( 0f );
		_backdrop.Style.Top = Sandbox.UI.Length.Pixels( 0f );
		_backdrop.Style.Width = Sandbox.UI.Length.Percent( 100f );
		_backdrop.Style.Height = Sandbox.UI.Length.Percent( 100f );
		_backdrop.Style.Set( "background-color", document.Background );
		_backdrop.Style.PointerEvents = Sandbox.UI.PointerEvents.All;
		_backdrop.Style.JustifyContent = Sandbox.UI.Justify.Center;
		_backdrop.Style.AlignItems = Sandbox.UI.Align.Center;
		_view = _backdrop.AddChild( new SuperuserMotdView() );
		_scale = -1f;
		System.Action closed = Close;
		_view.Closed = closed;
		var local = Connection.Local;
		_view.Show( document, local is null ? "" : local.DisplayName, Connection.All.Count.ToString() );
		Fit();
	}

	/// <summary>Whether the message is on screen (the cursor is its own then).</summary>
	public bool IsOpen => _open;

	public void Close()
	{
		_open = false;
		if ( _backdrop is not null && _backdrop.IsValid() ) _backdrop.Delete( true );
		_backdrop = null;
		_view = null;
	}

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		if ( Panel is not null ) Panel.Style.PointerEvents = Sandbox.UI.PointerEvents.None;
		if ( _document is not null && !_open ) Open( _document );
	}

	protected override void OnUpdate()
	{
		if ( !_open || _view is null ) return;
		Fit();
	}

	// Smaller screens shrink the window to fit, keeping its shape
	void Fit()
	{
		var size = Panel.Box.Rect.Size * Panel.ScaleFromScreen;
		if ( size.x <= 0f || size.y <= 0f ) return;
		var scale = Math.Min( 1f, Math.Min( (size.x - Margin) / _document.Width, (size.y - Margin) / _document.Height ) );
		scale = MathF.Round( scale * 100f ) / 100f;
		if ( scale == _scale ) return;
		_scale = scale;
		_view.Style.Set( "transform", scale < 1f ? $"scale( {scale:0.00} )" : "none" );
	}
}

/// <summary>
/// Where the screenshot viewer opens on a staff machine: a client-only object with a full-screen Superuser root, made
/// on first use by <see cref="Show"/> (a screenshot this machine asked for arrived, or /screenshots). The root takes no
/// input itself; the viewer's window does, and the cursor shows while it is open. Sized in code: joins of an
/// editor-hosted game receive no stylesheets for it.
/// </summary>
public sealed class SuperuserScreenshotScreen : PanelComponent
{
	const string ObjectName = "Superuser Screenshots";

	SuperuserTooltip _tooltip;
	// What to open once the root exists (a new object builds its panel on its first frame)
	string _steamId;
	string _id = "";

	/// <summary>Opens the viewer on <c>steamId</c>'s screenshot <c>id</c> ("" for their newest); makes this machine's screen first.</summary>
	public static void Show( Scene scene, string steamId, string id )
	{
		var screen = Ensure( scene );
		if ( screen is not null ) screen.Want( steamId, id );
	}

	static SuperuserScreenshotScreen Ensure( Scene scene )
	{
		if ( scene is null || scene.IsEditor ) return null;
		foreach ( var found in scene.GetAllComponents<SuperuserScreenshotScreen>() )
			if ( found.IsValid() ) return found;
		var holder = scene.CreateObject( true );
		holder.Name = ObjectName;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked;
		holder.NetworkMode = NetworkMode.Never;
		// Sandbox's map cleanup on a listen host would remove it (and an open viewer) otherwise
		Superuser.Own( holder );
		var panel = holder.Components.Create<ScreenPanel>();
		panel.ZIndex = 210;
		return holder.Components.Create<SuperuserScreenshotScreen>();
	}

	void Want( string steamId, string id )
	{
		_steamId = steamId ?? "";
		_id = id ?? "";
	}

	protected override void OnTreeFirstBuilt()
	{
		base.OnTreeFirstBuilt();
		_tooltip = SuperuserUiRoot.Prepare( Panel );
		Panel.Style.Position = Sandbox.UI.PositionMode.Absolute;
		Panel.Style.Left = Length.Pixels( 0 );
		Panel.Style.Top = Length.Pixels( 0 );
		Panel.Style.Width = Length.Percent( 100 );
		Panel.Style.Height = Length.Percent( 100 );
		Panel.Style.PointerEvents = Sandbox.UI.PointerEvents.None;
	}

	protected override void OnUpdate()
	{
		if ( Panel is null ) return;
		if ( _tooltip is not null ) _tooltip.Follow();
		if ( _steamId is null ) return;
		var steamId = _steamId;
		_steamId = null;
		SuperuserScreenshotViewer.Open( Panel, steamId, _id );
	}
}

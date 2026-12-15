/// <summary>
/// Makes a panel a Superuser root (the menu, a HUD): it loads the kit's stylesheet, takes the <c>superuser-ui</c>
/// class (layers and toasts go there, <see cref="SuperuserLayer.Host"/>) and holds the tooltip that takes over the
/// engine's. The root calls <see cref="SuperuserTooltip.Follow"/> on the returned tooltip once a frame, and sets its
/// <c>reduce-motion</c> class from the Reduce motion setting.
/// </summary>
public static class SuperuserUiRoot
{
	const string StyleSheetPath = "/Code/UI/Controls/SuperuserControls.scss";

	/// <summary>Prepares <paramref name="root"/> once, as it is built; returns its tooltip.</summary>
	public static SuperuserTooltip Prepare( Sandbox.UI.Panel root )
	{
		root.StyleSheet.Load( StyleSheetPath );
		root.AddClass( "superuser-ui" );
		root.SetClass( "locale-cjk", SuperuserLocale.NeedsCjkFont() );
		return root.AddChild( new SuperuserTooltip() );
	}
}

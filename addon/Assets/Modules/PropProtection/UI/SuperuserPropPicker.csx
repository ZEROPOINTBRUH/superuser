/// <summary>One independent, resizable window per block-list, even after returning to the module page.</summary>
public sealed class SuperuserPropPicker : SuperuserListPicker
{
	public override bool Handles( string key ) => SuperuserSettingDefinition.IsBlocklist( key );

	public override void Open( Sandbox.UI.Panel owner, string key )
	{
		var root = SuperuserMenuSections.Root( owner );
		if ( root is null ) return;
		var kind = key == SuperuserPropProtectionSettings.BlockedModels ? "models" : key == SuperuserPropProtectionSettings.BlockedEntities ? "entities" : "tools";
		var tag = "prop-browser-" + kind;
		var count = 0;
		foreach ( var child in root.Children )
		{
			if ( child is not SuperuserWindow existing || !existing.HasClass( "prop-picker" ) ) continue;
			count++;
			if ( !existing.HasClass( tag ) ) continue;
			if ( existing.IsMinimised ) existing.ToggleMinimised();
			root.SetChildIndex( existing, root.ChildrenCount - 1 );
			return;
		}

		var title = SuperuserLocale.Text( "Blocked " + kind );
		var window = new SuperuserWindow( title, "superuser/windows/" + tag + ".json", 570, 350, 780, 530, true );
		window.AddClass( "prop-picker" );
		window.AddClass( tag );
		if ( count > 0 && !window.Frame.Placed )
		{
			var size = root.Box.Rect.Size / MathF.Max( root.ScaleToScreen, 0.01f );
			window.Frame.PlaceFirst( size.x, size.y );
			window.Frame.Left += 36f * count;
			window.Frame.Top += 36f * count;
			window.Frame.Fit( size.x, size.y );
		}
		window.StyleSheet.Load( "/Modules/PropProtection/UI/SuperuserPropBrowser.scss" );
		var browser = window.Body.AddChild( new SuperuserPropBrowser( window, root.Data, key, kind ) );
		System.Action close = () => { window.Delete( true ); };
		window.AddClose( close );
		root.Adopt( window );
		browser.FocusSearch();
	}
}

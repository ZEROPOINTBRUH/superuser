/// <summary>One independent, resizable window per block-list, even after returning to the module page.</summary>
public sealed class SuperuserPropPicker : SuperuserListPicker
{
	public override bool Handles( string key ) => SuperuserSettingDefinition.IsBlocklist( key );

	// The rank editor only needs identifiers and titles. It never opens the server-wide block-list window.
	SuperuserPropCatalog _catalog;
	string _query;
	int _scanned;

	public override bool RankChoices( string key, string query, List<string> values, List<string> titles )
	{
		if ( _catalog is null ) _catalog = new SuperuserPropCatalog( Kind( key ) );
		if ( query != _query )
		{
			_query = query;
			_scanned = 0;
		}
		if ( !_catalog.Ready ) _catalog.Update();
		var items = _catalog.Items;
		var end = Math.Min( items.Count, _scanned + 512 );
		while ( _scanned < end && values.Count < 8 )
		{
			var asset = items[_scanned++];
			if ( query != "" && !asset.Search.Contains( query ) ) continue;
			values.Add( asset.Key );
			titles.Add( asset.Title );
		}
		if ( values.Count < 8 && (!_catalog.Ready || _scanned < items.Count) ) return false;
		_query = null;
		return true;
	}

	static string Kind( string key ) => key == SuperuserPropProtectionSettings.BlockedModels ? "models"
		: key == SuperuserPropProtectionSettings.BlockedEntities ? "entities" : "tools";

	public override void Open( Sandbox.UI.Panel owner, string key )
	{
		var root = SuperuserMenuSections.Root( owner );
		if ( root is null ) return;
		var kind = Kind( key );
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

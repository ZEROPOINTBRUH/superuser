/// <summary>Fixed above the settings scroll on both pages. Search reveals matches without changing saved folds.</summary>
public sealed class SuperuserSettingsBar : Sandbox.UI.Panel
{
	const int MostDescendants = 8192;
	SuperuserTextField _search;
	SuperuserIconButton _expand;
	SuperuserIconButton _collapse;
	Sandbox.UI.Panel _scroll;
	Sandbox.UI.Label _empty;
	string _query = "";

	public SuperuserSettingsBar()
	{
		AddClass( "settings-bar" );
		var well = AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		SuperuserIcons.Add( well, "search" );
		_search = well.AddChild( new SuperuserTextField() );
		_search.AddClass( "superuser-search" );
		_search.Placeholder = SuperuserLocale.Text( "Search settings" );
		_search.MaxLength = 64;
		System.Action expand = () => { Fold( true ); };
		System.Action collapse = () => { Fold( false ); };
		_expand = AddChild( new SuperuserIconButton( "chevron-down", SuperuserLocale.Text( "Expand all" ), "", expand ) );
		_collapse = AddChild( new SuperuserIconButton( "chevron-up", SuperuserLocale.Text( "Collapse all" ), "", collapse ) );
	}

	public void Bind( Sandbox.UI.Panel scroll )
	{
		// Load on the shared parent so the fixed bar and its scrolling sibling get the same rules.
		Parent.StyleSheet.Load( "/Code/UI/Settings/SuperuserSettings.scss" );
		_scroll = scroll;
		_scroll.CanDragScroll = false;
		_scroll.AddClass( "settings-groups" );
		_empty = scroll.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "No results" ) ) );
		_empty.AddClass( "settings-empty" );
		Refresh();
	}

	public bool Clear()
	{
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		Refresh();
		return true;
	}

	public override void Tick()
	{
		base.Tick();
		if ( _scroll is not null && (_search.Text ?? "") != _query ) Refresh();
	}

	// Include property sections supplied by a module's own panels, not just registered settings.
	public void Refresh()
	{
		_query = _search.Text ?? "";
		var filter = _query.Trim().ToLowerInvariant();
		var count = 0;
		var matches = 0;
		var seen = 0;
		foreach ( var child in _scroll.Descendants )
		{
			if ( ++seen > MostDescendants ) break;
			if ( child is not SuperuserPropertySection group ) continue;
			count++;
			matches += group.Filter( filter );
		}
		SetClass( "hidden", count == 0 );
		_expand.SetClass( "hidden", count < 2 || filter != "" );
		_collapse.SetClass( "hidden", count < 2 || filter != "" );
		_empty.SetClass( "hidden", matches > 0 || filter == "" || count == 0 );
		_scroll.ScrollOffset = Vector2.Zero;
	}

	void Fold( bool open )
	{
		var seen = 0;
		foreach ( var child in _scroll.Descendants )
		{
			if ( ++seen > MostDescendants ) break;
			if ( child is SuperuserPropertySection group ) group.RememberOpen( open );
		}
		_scroll.ScrollOffset = Vector2.Zero;
	}
}

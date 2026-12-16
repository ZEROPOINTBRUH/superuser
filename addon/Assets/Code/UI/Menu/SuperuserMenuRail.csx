/// <summary>
/// The menu's left rail: one 28px entry per section the admin may see (icon and name in mono capitals), the current
/// one on a lighter tone and full white, a hover lifting the whole entry; an entry whose section is in its own window
/// carries a small window mark (a click brings that window to the front). Below them, the palette's way in.
/// </summary>
public sealed class SuperuserMenuRail : Sandbox.UI.Panel
{
	System.Action<string> _pick;
	Sandbox.UI.Panel _entries;
	List<Sandbox.UI.Panel> _bands = new List<Sandbox.UI.Panel>();
	List<int> _bandStart = new List<int>();

	public SuperuserMenuRail( System.Action<string> pick )
	{
		_pick = pick;
		AddClass( "menu-rail" );
		_entries = AddChild<Sandbox.UI.Panel>( "rail-entries" );
		AddChild<Sandbox.UI.Panel>( "rail-spacer" );
		if ( SuperuserLocale.IsEnabled() ) AddChild( new SuperuserLocaleSwitcher() );
		var search = AddChild<Sandbox.UI.Panel>( "rail-entry rail-search" );
		SuperuserIcons.Add( search, "search" ).AddClass( "rail-icon" );
		SuperuserText.Clip( search.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Search" ) ) ) ).AddClass( "rail-name" );
		search.AddChild( new Sandbox.UI.Label( "Ctrl+K" ) ).AddClass( "rail-key" );
		System.Action palette = () =>
		{
			var root = SuperuserMenuSections.Root( this );
			if ( root is not null ) root.TogglePalette();
		};
		search.AddEventListener( "onclick", palette );
	}

	/// <summary>Makes an entry for each section, in order.</summary>
	public void Fill( List<SuperuserMenuSlot> slots )
	{
		_entries.DeleteChildren( true );
		_bands.Clear();
		_bandStart.Clear();
		var group = "";
		for ( int i = 0; i < slots.Count; i++ )
		{
			var next = slots[i].Section.RailGroup() ?? "";
			if ( next != "" && next != group )
			{
				group = next;
				var label = _entries.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( group ) ) );
				label.AddClass( "rail-group" );
				_bands.Add( label );
				_bandStart.Add( i );
			}
			slots[i].RailEntry = AddEntry( slots[i] );
		}
	}

	Sandbox.UI.Panel AddEntry( SuperuserMenuSlot slot )
	{
		var entry = _entries.AddChild<Sandbox.UI.Panel>( "rail-entry hidden" );
		var icon = slot.Section.Icon() ?? "";
		SuperuserIcons.Add( entry, icon != "" ? icon : "frame" ).AddClass( "rail-icon" );
		SuperuserText.Clip( entry.AddChild( new Sandbox.UI.Label( slot.Section.Title() ?? slot.Id ) ) ).AddClass( "rail-name" );
		SuperuserIcons.Add( entry, "window-restore" ).AddClass( "rail-popped" );
		var id = slot.Id;
		System.Action click = () => { Pick( id ); };
		entry.AddEventListener( "onclick", click );
		return entry;
	}

	void Pick( string id )
	{
		var pick = _pick;
		if ( pick is not null ) pick( id );
	}

	/// <summary>Shows which entry is current, which sections may be seen and which are in their own windows.</summary>
	public void Mark( string current, List<SuperuserMenuSlot> slots )
	{
		for ( int i = 0; i < slots.Count; i++ )
		{
			var entry = slots[i].RailEntry;
			if ( entry is null ) continue;
			var popped = slots[i].PoppedOut;
			entry.SetClass( "hidden", !slots[i].Allowed );
			entry.SetClass( "current", !popped && slots[i].Id == current );
			entry.SetClass( "popped", popped );
			entry.Tooltip = popped ? SuperuserLocale.Text( "In its own window: click to bring it to the front" ) : "";
		}
		for ( int band = 0; band < _bands.Count; band++ )
		{
			var from = _bandStart[band];
			var until = band + 1 < _bandStart.Count ? _bandStart[band + 1] : slots.Count;
			var shown = false;
			for ( int i = from; i < until; i++ )
				if ( slots[i].Allowed ) { shown = true; break; }
			_bands[band].SetClass( "hidden", !shown );
		}
	}
}

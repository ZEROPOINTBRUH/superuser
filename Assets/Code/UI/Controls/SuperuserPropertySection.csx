/// <summary>
/// A titled run of properties that opens and closes from its header: a chevron, the name in mono capitals, the number
/// of rows on the right, and a reset icon once a row in it changed. Sections are separated by space, never by a
/// divider. Search filtering hides the rows that don't match (and opens every section with a match). Whether you left
/// it open is remembered by its title (<see cref="SuperuserUiMemory"/>, "open/&lt;title&gt;"); <c>open</c> is only the
/// first time's state: basic sections start open, advanced ones folded.
/// </summary>
public sealed class SuperuserPropertySection : Sandbox.UI.Panel
{
	Sandbox.UI.Panel _rows;
	Sandbox.UI.Panel _header;
	Sandbox.UI.Label _count;
	SuperuserIconButton _reset;
	string _searchText;
	int _shownCount = -1;

	public string Title { get; private set; }

	public List<SuperuserPropertyRow> Rows { get; private set; } = new List<SuperuserPropertyRow>();

	/// <summary>Called when the mouse comes over its title.</summary>
	public System.Action<SuperuserPropertySection> Hovered { get; set; }

	/// <summary>Called when you open or close it.</summary>
	public System.Action<SuperuserPropertySection> Toggled { get; set; }

	/// <summary>The panel its rows go in, for rows that aren't property rows (a strip of presets).</summary>
	public Sandbox.UI.Panel Content => _rows;

	public bool IsOpen => HasClass( "open" );

	public SuperuserPropertySection( string title, bool open )
	{
		Title = title;
		var display = SuperuserLocale.Text( title );
		_searchText = (display + " " + title).ToLowerInvariant();
		AddClass( "superuser-section" );
		SetClass( "open", SuperuserUiMemory.GetFlag( MemoryKey(), open ) );

		_header = AddChild<Sandbox.UI.Panel>( "section-header" );
		var header = _header;
		SuperuserIcons.Add( header, "chevron-right" ).AddClass( "section-chevron" );
		header.AddChild( new Sandbox.UI.Label( display ) ).AddClass( "section-title" );
		System.Action reset = ResetAll;
		_reset = header.AddChild( new SuperuserIconButton( "reset", SuperuserLocale.Format( "Reset {0}", display, null, null ), "", reset ) );
		_reset.AddClass( "section-reset" );
		_count = header.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "section-count" );
		_rows = AddChild<Sandbox.UI.Panel>( "section-rows" );

		System.Action toggle = () =>
		{
			SetOpen( !IsOpen );
			SuperuserUiMemory.SetFlag( MemoryKey(), IsOpen );
			var toggled = Toggled;
			if ( toggled is not null ) toggled( this );
		};
		header.AddEventListener( "onclick", toggle );
		System.Action hover = () => { if ( Hovered is not null ) Hovered( this ); };
		header.AddEventListener( "onmouseover", hover );
	}

	public void SetOpen( bool open )
	{
		SetClass( "open", open );
	}

	/// <summary>What its rows have in common, said once: the tooltip of its title.</summary>
	public void SetTip( string text )
	{
		_header.Tooltip = text ?? "";
		_header.TooltipClass = "superuser-tooltip";
	}

	string MemoryKey() => "open/" + Title;

	public SuperuserPropertyRow Add( SuperuserPropertyRow row )
	{
		_rows.AddChild( row );
		Rows.Add( row );
		return row;
	}

	/// <summary>Puts every row back to its default. A row's change may rebuild the page (this section deleted with it): the rows are walked from a copy and a deleted one is skipped.</summary>
	public void ResetAll()
	{
		var rows = new List<SuperuserPropertyRow>( Rows );
		foreach ( var row in rows )
		{
			if ( !IsValid ) return;
			if ( row.IsValid() ) row.Reset();
		}
	}

	/// <summary>
	/// Shows the rows matching <paramref name="query"/> (lower case; "" shows all), or all of them when the section's
	/// title matches. Returns how many it shows.
	/// </summary>
	public int Filter( string query )
	{
		var all = query == "" || _searchText.Contains( query );
		var shown = 0;
		foreach ( var row in Rows )
		{
			var match = all || row.Matches( query );
			row.SetClass( "hidden", !match );
			if ( match ) shown++;
		}

		SetClass( "searching", query != "" );
		SetClass( "hidden", shown == 0 && Rows.Count > 0 );
		return shown;
	}

	public override void Tick()
	{
		base.Tick();
		if ( Rows.Count != _shownCount )
		{
			_shownCount = Rows.Count;
			_count.Text = Rows.Count > 0 ? Rows.Count.ToString() : "";
		}

		// An indexed loop: a foreach over a list boxes its enumerator in a script, every frame
		var changed = false;
		for ( int i = 0; i < Rows.Count && !changed; i++ ) changed = Rows[i].IsChanged;
		_reset.SetClass( "shown", changed );
	}
}

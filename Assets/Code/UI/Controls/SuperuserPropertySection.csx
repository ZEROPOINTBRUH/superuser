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
	string _scope = "";
	string _categoryKey = "";
	public bool IsCategory => _scope != "";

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
		System.Action reset = AskReset;
		_reset = header.AddChild( new SuperuserIconButton( "reset", SuperuserLocale.Format( "Reset {0}", display, null, null ), "", reset ) );
		_reset.AddClass( "section-reset" );
		_count = header.AddChild( new Sandbox.UI.Label( "" ) );
		_count.AddClass( "section-count" );
		_rows = AddChild<Sandbox.UI.Panel>( "section-rows" );

		System.Action toggle = () =>
		{
			if ( !HasClass( "searching" ) ) RememberOpen( !IsOpen );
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

	string MemoryKey() => "open/" + _scope + Title;

	public void AsCategory( string page, string key, bool open )
	{
		_scope = page + "/";
		_categoryKey = key;
		SetOpen( SuperuserUiMemory.GetFlag( MemoryKey(), open ) );
	}

	public void RememberOpen( bool open )
	{
		if ( open == IsOpen ) return;
		SetOpen( open );
		SuperuserUiMemory.SetFlag( MemoryKey(), open );
		var toggled = Toggled;
		if ( toggled is not null ) toggled( this );
	}

	void AskReset()
	{
		if ( !IsCategory )
		{
			ResetAll();
			return;
		}
		System.Action yes = () =>
		{
			if ( !IsValid ) return;
			if ( _categoryKey == "" ) ResetAll();
			else ResetSettings();
		};
		var title = SuperuserLocale.Format( "Reset {0}", SuperuserLocale.Text( Title ), null, null );
		SuperuserModal.Confirm( this, title + "?", SuperuserLocale.Text( "Reset all changed settings in this category, including those hidden by search?" ), SuperuserLocale.Text( "Reset" ), yes );
	}

	void ResetSettings()
	{
		var id = SuperuserMenuSections.Change( this, "reset " + SuperuserMenuLines.Clean( _categoryKey ) + " --category", "", "" );
		// Discard any unsettled slider edit too, or it would overwrite the reset a moment later.
		foreach ( var row in Rows )
		{
			if ( !row.IsChanged ) continue;
			foreach ( var child in row.Children )
				if ( child is SuperuserMenuSettingRow keeper ) keeper.FollowReset( id );
		}
	}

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
			if ( row.IsValid() && (!IsCategory || row.IsChanged) ) row.Reset();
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
		SetClass( "hidden", shown == 0 && (Rows.Count > 0 || !all) );
		_shownCount = Rows.Count;
		_count.Text = shown == 0 ? "" : shown.ToString();
		return Rows.Count == 0 && all ? 1 : shown;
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
		for ( int i = 0; i < Rows.Count && i < 512; i++ )
		{
			var off = Rows[i].IsChanged;
			if ( IsCategory ) Rows[i].ShowReset( off );
			changed = changed || off;
			if ( changed && !IsCategory ) break;
		}
		_reset.SetClass( "shown", changed );
	}
}

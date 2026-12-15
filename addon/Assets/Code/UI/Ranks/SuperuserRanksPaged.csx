/// <summary>
/// A table over a list the host sends 20 at a time (<see cref="SuperuserMenuData.Page"/>): the page asked for when
/// the list, its search or the page changes, shown when its answer comes (the rows stay while the next one loads), a
/// pager under it when there is more than one page, and the host's refusal in place of the rows. Its owner turns
/// each item into a row (<see cref="MakeRow"/>) and calls <see cref="Pulse"/> once a frame (it does work only when
/// the data or the question changed).
/// </summary>
public sealed class SuperuserRanksPaged : Sandbox.UI.Panel
{
	SuperuserPager _pager;
	Sandbox.UI.Label _state;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	List<object> _items = new List<object>();
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	SuperuserMenuPage _page;
	int _version = -1;
	int _stamp = -1;
	string _pageState = "";
	bool _asked;

	public SuperuserTable Table { get; private set; }

	/// <summary>Makes the row for one item of the page (its key: what <see cref="Item"/> finds it by).</summary>
	public System.Func<object, SuperuserTableRow> MakeRow { get; set; }

	/// <summary>Told when a new page of items is shown.</summary>
	public System.Action Filled { get; set; }

	public SuperuserRanksPaged()
	{
		AddClass( "ranks-paged" );
		Table = AddChild( new SuperuserTable() );
		_state = AddChild( new Sandbox.UI.Label( "" ) );
		_state.AddClass( "ranks-note" );
		_state.AddClass( "hidden" );
		_pager = AddChild( new SuperuserPager() );
		System.Action<int> turned = number => { Ask( _query.List, _query.Key, _query.Search, number ); };
		_pager.Changed = turned;
	}

	/// <summary>Shows <paramref name="list"/> for <paramref name="key"/> with <paramref name="search"/> at page <paramref name="number"/> (a new list or search starts at 0).</summary>
	public void Ask( string list, string key, string search, int number )
	{
		search = (search ?? "").Trim();
		if ( list != _query.List || key != _query.Key || search != _query.Search ) number = 0;
		if ( _asked && list == _query.List && key == _query.Key && search == _query.Search && number == _query.Page ) return;
		_asked = true;
		_query = new SuperuserMenuQuery();
		_query.List = list;
		_query.Key = key;
		_query.Search = search;
		_query.Page = number;
		_version = -1;
	}

	/// <summary>The page shown asked again (after a change of ours: the host's answer brings it anyway).</summary>
	public void Again()
	{
		_version = -1;
		_stamp = -1;
	}

	/// <summary>Once a frame: asks for the page when the data changed, shows its answer when it came.</summary>
	public void Pulse( SuperuserMenuData data )
	{
		if ( !_asked || data.Version() == _version ) return;
		_version = data.Version();
		_page = data.Page( _query );
		if ( _page is null || (_page.Stamp == _stamp && _page.State == _pageState) ) return;
		_stamp = _page.Stamp;
		_pageState = _page.State;
		Show();
	}

	void Show()
	{
		var failed = _page.State == "failed";
		var waiting = _page.State == "pending";
		_state.Text = failed ? (_page.Problem != "" ? _page.Problem : SuperuserLocale.Text( "The server couldn't send this list." )) : SuperuserLocale.Text( "Loading" );
		_state.SetClass( "hidden", !failed && !(waiting && _rows.Count == 0) );
		_state.SetClass( "error", failed );
		if ( waiting ) return;
		_rows.Clear();
		_items.Clear();
		var make = MakeRow;
		for ( int i = 0; !failed && make is not null && i < _page.Items.Count && i < SuperuserMenuPage.PageSize * 2; i++ )
		{
			var row = make.Invoke( _page.Items[i] );
			if ( row is null ) continue;
			_rows.Add( row );
			_items.Add( _page.Items[i] );
		}
		Table.SetRows( _rows );
		if ( Table.Selected != "" && Item( Table.Selected ) is null ) Table.Select( "" );
		_pager.Set( _query.Page, Math.Max( 1, _page.Pages ) );
		_pager.SetClass( "hidden", _page.Pages <= 1 );
		var filled = Filled;
		if ( filled is not null ) filled.Invoke();
	}

	/// <summary>The item shown with row key <paramref name="key"/>; null when it isn't on this page.</summary>
	public object Item( string key )
	{
		for ( int i = 0; i < _rows.Count; i++ )
			if ( _rows[i].Key == key ) return _items[i];
		return null;
	}

	/// <summary>The items shown now (this page's).</summary>
	public List<object> Items => _items;

	/// <summary>How many match in all (0 before the first answer).</summary>
	public int Count => _page is null ? 0 : _page.Count;
}

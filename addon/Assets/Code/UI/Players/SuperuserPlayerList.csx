/// <summary>
/// One of a profile's own lists (history, notes, linked accounts, evidence, flags, addresses) as a page of 20 from the
/// host: asked only while its section is open (<see cref="Refresh"/> with open), its rows filled by the owner
/// (<see cref="Filled"/>) when the page's answer moves, a quiet line while it loads, when it is empty or refused, and a
/// pager under it when there is more than one page.
/// </summary>
public sealed class SuperuserPlayerList : Sandbox.UI.Panel
{
	SuperuserMenuQuery _query = new SuperuserMenuQuery();
	Sandbox.UI.Label _quiet;
	SuperuserPager _pager;
	string _empty;
	int _stamp = -1;

	/// <summary>Where the owner puts the rows.</summary>
	public Sandbox.UI.Panel Rows { get; private set; }

	/// <summary>Put before the Steam ID in the list's key (a module's list keyed "player:&lt;steamid&gt;").</summary>
	public string KeyPrefix { get; set; } = "";

	/// <summary>Whether <see cref="Rows"/> holds the owner's own panel (a table) that must stay: the owner empties it then.</summary>
	public bool KeepsRows { get; set; }

	/// <summary>Told the page each time its answer moved (fill <see cref="Rows"/> from its items).</summary>
	public System.Action<SuperuserMenuPage> Filled { get; set; }

	/// <summary>A list of <paramref name="list"/> ("history"), saying <paramref name="empty"/> when there is nothing.</summary>
	public SuperuserPlayerList( string list, string empty )
	{
		AddClass( "player-list" );
		_query.List = list;
		_empty = empty ?? "";
		_quiet = AddChild( new Sandbox.UI.Label( "" ) );
		_quiet.AddClass( "player-quiet" );
		Rows = AddChild<Sandbox.UI.Panel>( "player-list-rows" );
		_pager = AddChild( new SuperuserPager() );
		System.Action<int> turned = page => { Turn( page ); };
		_pager.Changed = turned;
	}

	/// <summary>The list is about <paramref name="steamId"/> now (page 1, nothing shown until it is asked).</summary>
	public void Show( string steamId )
	{
		_query.Key = (steamId ?? "") == "" ? "" : KeyPrefix + steamId;
		_query.Page = 0;
		_stamp = -1;
		if ( !KeepsRows ) Rows.DeleteChildren( true );
		Quiet( "" );
		_pager.Set( 0, 1 );
	}

	void Turn( int page )
	{
		_query.Page = page;
		_stamp = -1;
	}

	/// <summary>
	/// On a data change (or its section opening): while <paramref name="open"/>, asks the host for the current page
	/// (kept pages come back at once) and hands it to the owner when its answer moved.
	/// </summary>
	public void Refresh( SuperuserMenuData data, bool open )
	{
		if ( !open || _query.Key == "" ) return;
		var page = data.Page( _query );
		if ( page is null || page.Stamp == _stamp && _stamp >= 0 ) return;
		if ( page.State == "pending" )
		{
			if ( _stamp < 0 ) Quiet( SuperuserLocale.Text( "Loading" ) );
			return;
		}
		_stamp = page.Stamp;
		if ( page.State == "failed" )
		{
			if ( !KeepsRows ) Rows.DeleteChildren( true );
			Quiet( page.Problem != "" ? page.Problem : "The server couldn't send this list." );
			_pager.Set( 0, 1 );
			return;
		}
		Quiet( page.Count == 0 ? _empty : "" );
		var filled = Filled;
		if ( filled is not null ) filled.Invoke( page );
		_pager.Set( page.Query.Page, Math.Max( 1, page.Pages ) );
	}

	void Quiet( string text )
	{
		_quiet.Text = text;
		_quiet.SetClass( "hidden", text == "" );
	}
}

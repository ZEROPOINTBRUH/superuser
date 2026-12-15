/// <summary>
/// The Players tab (owners): the players with a rank or permissions of their own, 20 a page from the host (rank, how
/// many direct permissions), on the left; the picked one on the right with Change rank and their direct permissions,
/// which win over every rank. Any other player (online, or a pasted Steam id) opens from the field above the list.
/// </summary>
public sealed class SuperuserRanksPlayers : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	SuperuserTextField _search;
	SuperuserUserPicker _find;
	SuperuserRanksPaged _list;
	SuperuserRanksDirect _direct;
	string _typed = "";

	public SuperuserRanksPlayers( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-view" );
		AddClass( "ranks-players" );
		var side = AddChild<Sandbox.UI.Panel>( "ranks-side wide" );
		var bar = side.AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_search = SuperuserRanksUi.Search( bar, SuperuserLocale.Text( "Search these players" ) );
		var findBar = side.AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_find = findBar.AddChild( new SuperuserUserPicker( SuperuserLocale.Text( "Open a player online, or paste a Steam ID" ) ) );
		_find.AddClass( "ranks-find" );
		System.Action<string> asked = Find;
		_find.Asked = asked;
		System.Action<SuperuserUserSuggestion> picked = user => { Pick( user.SteamId ); };
		_find.Picked = picked;
		System.Action<string> resolved = id => { Pick( id ); };
		_find.Resolved = resolved;
		_list = side.AddChild( new SuperuserRanksPaged() );
		var table = _list.Table;
		table.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 0f, false );
		table.AddColumn( SuperuserLocale.Text( "Rank" ), 110f, false, false );
		table.AddColumn( SuperuserLocale.Text( "Direct" ), 64f, false, true );
		table.Empty = SuperuserLocale.Text( "Nobody has a rank or permissions of their own yet" );
		System.Func<object, SuperuserTableRow> make = Row;
		_list.MakeRow = make;
		System.Action filled = Filled;
		_list.Filled = filled;
		System.Action<string> selected = key => { if ( key != "" ) _direct.Open( key ); };
		table.SelectionChanged = selected;
		_direct = AddChild( new SuperuserRanksDirect( context ) );
		_list.Ask( "members", "", "", 0 );
	}

	void Filled()
	{
		if ( _direct.SteamId != "" ) return;
		var items = _list.Items;
		if ( items.Count == 0 ) return;
		var first = items[0] as SuperuserMenuRankMember;
		if ( first is null ) return;
		_list.Table.Select( first.SteamId );
		_direct.Open( first.SteamId );
	}

	SuperuserTableRow Row( object item )
	{
		var member = item as SuperuserMenuRankMember;
		if ( member is null ) return null;
		var row = new SuperuserTableRow();
		row.Key = member.SteamId;
		row.Cells.Add( SuperuserRanksRules.Name( member ) );
		row.Cells.Add( member.Rank == SuperuserRanksRules.Player ? SuperuserLocale.Text( "No rank" ) : _context.Title( member.Rank ) + (member.ExpiresTicks > 0 ? ", " + SuperuserLocale.Text( "temporary" ) : "") );
		row.Cells.Add( member.Direct == 0 ? "" : member.Direct.ToString() );
		row.SteamIds.Add( member.SteamId );
		return row;
	}

	// Players online whose name holds the text
	void Find( string text )
	{
		var found = new List<SuperuserUserSuggestion>();
		var lower = text.ToLowerInvariant();
		var players = _context.Data.Players();
		for ( int i = 0; i < players.Count && i < 256 && found.Count < 8; i++ )
		{
			if ( !players[i].Name.ToLowerInvariant().Contains( lower ) ) continue;
			var user = new SuperuserUserSuggestion();
			user.SteamId = players[i].SteamId;
			user.Name = players[i].Name;
			user.Role = players[i].RankTitle;
			found.Add( user );
		}
		_find.Show( text, found, "" );
	}

	/// <summary>Opens player <paramref name="steamId"/> on the right.</summary>
	public void Pick( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) return;
		_find.Text = "";
		_list.Table.Select( steamId );
		_direct.Open( steamId );
	}

	/// <summary>Once a frame while shown.</summary>
	public void Pulse()
	{
		var typed = _search.Text ?? "";
		if ( typed != _typed )
		{
			_typed = typed;
			_list.Ask( "members", "", typed, 0 );
		}
		_list.Pulse( _context.Data );
		_direct.Pulse();
	}

	public bool Back()
	{
		if ( _direct.Back() ) return true;
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}
}

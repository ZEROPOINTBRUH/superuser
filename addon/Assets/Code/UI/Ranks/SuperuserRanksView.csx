/// <summary>
/// The Ranks tab: the ranks in a table on the left (name, immunity, members, 20 a page; owners get New rank above it)
/// and the picked rank on the right (<see cref="SuperuserRanksDetail"/>). The highest rank this admin may give is
/// picked at first.
/// </summary>
public sealed class SuperuserRanksView : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	SuperuserRanksPaged _list;
	SuperuserButton _create;
	SuperuserRanksDetail _detail;
	string _wanted = "";

	public SuperuserRanksView( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-view" );
		var side = AddChild<Sandbox.UI.Panel>( "ranks-side" );
		var bar = side.AddChild<Sandbox.UI.Panel>( "ranks-bar" );
		bar.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Ranks" ) ) ).AddClass( "ranks-heading" );
		System.Action create = () => { SuperuserRanksNew.Open( this, _context ); };
		_create = bar.AddChild( new SuperuserButton( SuperuserLocale.Text( "New rank" ), "secondary", create ) );
		_create.Tooltip = "A new rank, with its immunity and the rank it inherits.\n/group create <rank> <immunity> [inherits]";
		_list = side.AddChild( new SuperuserRanksPaged() );
		var table = _list.Table;
		table.AddClass( "ranks-table" );
		table.AddColumn( SuperuserLocale.Text( "Rank" ), 0f, false, false );
		table.AddColumn( SuperuserLocale.Text( "Immunity" ), 72f, false, true );
		table.AddColumn( SuperuserLocale.Text( "Members" ), 84f, false, true );
		table.Empty = SuperuserLocale.Text( "No ranks" );
		System.Func<object, SuperuserTableRow> make = Row;
		_list.MakeRow = make;
		System.Action filled = Filled;
		_list.Filled = filled;
		System.Action<string> picked = key => { Show( key ); };
		table.SelectionChanged = picked;
		_detail = AddChild( new SuperuserRanksDetail( _context ) );
		_list.Ask( "ranks", "", "", 0 );
	}

	SuperuserTableRow Row( object item )
	{
		var rank = item as SuperuserMenuRank;
		if ( rank is null ) return null;
		var row = new SuperuserTableRow();
		row.Key = rank.Id;
		row.Cells.Add( SuperuserRanksRules.Title( rank ) );
		row.Cells.Add( rank.Id == SuperuserRanksRules.Owner ? "100" : rank.Immunity.ToString() );
		row.Cells.Add( rank.Id == SuperuserRanksRules.Player ? SuperuserLocale.Text( "Everyone" ) : rank.Members.ToString() );
		// Ranks this admin can't give read quieter
		row.Tones.Add( SuperuserRanksRules.AssignRefusal( _context.Data, rank ) == "" ? "" : "muted" );
		return row;
	}

	// A page of ranks came: the section knows them, and the picked one shows (or the first one this admin may give)
	void Filled()
	{
		_context.Ranks.Clear();
		var items = _list.Items;
		for ( int i = 0; i < items.Count; i++ )
		{
			var rank = items[i] as SuperuserMenuRank;
			if ( rank is not null ) _context.Ranks.Add( rank );
		}
		_create.SetClass( "hidden", !SuperuserRanksRules.MayEdit( _context.Data ) );
		var table = _list.Table;
		if ( _wanted != "" && _context.Find( _wanted ) is not null ) table.Select( _wanted );
		else if ( table.Selected == "" || _context.Find( table.Selected ) is null ) table.Select( FirstAssignable() );
		_wanted = "";
		_detail.TakeIn( _context.Find( table.Selected ) );
	}

	string FirstAssignable()
	{
		var ranks = _context.Ranks;
		for ( int i = 0; i < ranks.Count; i++ )
			if ( SuperuserRanksRules.AssignRefusal( _context.Data, ranks[i] ) == "" ) return ranks[i].Id;
		return ranks.Count > 0 ? ranks[0].Id : "";
	}

	void Show( string id )
	{
		_detail.TakeIn( _context.Find( id ) );
	}

	/// <summary>Picks rank <paramref name="id"/> (now, or once the ranks came).</summary>
	public void Pick( string id )
	{
		if ( _context.Find( id ) is null )
		{
			_wanted = id;
			return;
		}
		_list.Table.Select( id );
	}

	/// <summary>Once a frame while shown: the list and the picked rank follow the data.</summary>
	public void Pulse()
	{
		_list.Pulse( _context.Data );
		_detail.Pulse();
	}

	public bool Back() => _detail.Back();
}

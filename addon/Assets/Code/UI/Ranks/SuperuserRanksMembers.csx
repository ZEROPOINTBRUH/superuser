/// <summary>
/// A rank's members, 20 a page from the host: a search, Add player, Length and Remove above a table of players
/// (avatar and name, Steam id, how long the rank has left). Right-click a member for their actions; double-click
/// opens their profile. Giving and taking are offered only for ranks below this admin's own (owners: any); each
/// change says so with an Undo that puts the member back as they were.
/// </summary>
public sealed class SuperuserRanksMembers : Sandbox.UI.Panel
{
	const float TickSeconds = 5f;

	SuperuserRanksContext _context;
	SuperuserTextField _search;
	SuperuserButton _add;
	SuperuserButton _length;
	SuperuserButton _remove;
	SuperuserRanksPaged _list;
	Sandbox.UI.Label _note;
	SuperuserMenuRank _rank;
	string _refusal = "";
	string _typed = "";
	bool _temporary;
	float _tickedAt;

	public SuperuserRanksMembers( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-members" );
		var bar = AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_search = SuperuserRanksUi.Search( bar, SuperuserLocale.Text( "Search members" ) );
		System.Action add = () => { SuperuserRanksGrant.Open( this, _context, _rank.Id, null ); };
		_add = bar.AddChild( new SuperuserButton( SuperuserLocale.Text( "Add player" ), "secondary", add ) );
		System.Action length = () => { ChangeLength( _list.Table.Selected ); };
		_length = bar.AddChild( new SuperuserButton( SuperuserLocale.Text( "Length" ), "ghost", length ) );
		System.Action remove = () => { Remove( _list.Table.Selected ); };
		_remove = bar.AddChild( new SuperuserButton( SuperuserLocale.Text( "Remove" ), "ghost destructive", remove ) );
		_note = AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Everyone without a rank is a player: give a rank from that rank's members." ) ) );
		_note.AddClass( "ranks-note" );
		_list = AddChild( new SuperuserRanksPaged() );
		var table = _list.Table;
		table.AddPlayerColumn( SuperuserLocale.Text( "Player" ), 0f, false );
		table.AddColumn( SuperuserLocale.Text( "Steam ID" ), 150f, false, false );
		table.SetQuiet( table.AddColumn( SuperuserLocale.Text( "Rank ends" ), 130f, false, false ) );
		System.Func<object, SuperuserTableRow> make = Row;
		_list.MakeRow = make;
		System.Action<string> selected = key => { Buttons(); };
		table.SelectionChanged = selected;
		System.Action<string> menu = key => { Menu( key ); };
		table.RowMenu = menu;
		System.Action<string> open = key => { SuperuserMenuSections.Go( this, "players", key ); };
		table.RowActivated = open;
	}

	/// <summary>Shows <paramref name="rank"/>'s members; <paramref name="fresh"/> when another rank was picked (the search clears).</summary>
	public void TakeIn( SuperuserMenuRank rank, bool fresh )
	{
		_rank = rank;
		_refusal = SuperuserRanksRules.AssignRefusal( _context.Data, rank );
		if ( fresh ) _search.Text = "";
		var everyone = rank.Id == SuperuserRanksRules.Player;
		_note.SetClass( "hidden", !everyone );
		_list.SetClass( "hidden", everyone );
		_add.SetClass( "hidden", everyone || _refusal != "" );
		_list.Table.Empty = SuperuserLocale.Text( "Nobody has this rank yet" );
		_typed = _search.Text ?? "";
		if ( !everyone ) _list.Ask( "members", rank.Id, _typed, 0 );
		Buttons();
	}

	SuperuserTableRow Row( object item )
	{
		var member = item as SuperuserMenuRankMember;
		if ( member is null ) return null;
		var row = new SuperuserTableRow();
		row.Key = member.SteamId;
		// The Steam ID has its own column: a player never seen is said to be unknown, not named twice by number
		row.Cells.Add( member.Name != "" ? member.Name : SuperuserLocale.Text( "Unknown player" ) );
		row.Cells.Add( member.SteamId );
		row.Cells.Add( SuperuserRanksRules.Until( member.ExpiresTicks ) );
		row.SteamIds.Add( member.SteamId );
		if ( member.ExpiresTicks > 0 ) _temporary = true;
		return row;
	}

	SuperuserMenuRankMember Member( string steamId ) => _list.Item( steamId ) as SuperuserMenuRankMember;

	// Length and Remove act on the selected member, when this admin may take this rank
	void Buttons()
	{
		var picked = _list.Table.Selected != "";
		var may = _refusal == "" && _rank is not null && _rank.Id != SuperuserRanksRules.Player;
		_remove.SetClass( "hidden", !may );
		_length.SetClass( "hidden", !may );
		_remove.SetEnabled( picked, SuperuserLocale.Text( "Pick a member first." ) );
		_length.SetEnabled( picked, SuperuserLocale.Text( "Pick a member first." ) );
		if ( !picked ) return;
		_remove.Tooltip = "Takes the rank away (they become a player).\n/rank <player> player";
		_length.Tooltip = "How long they keep it: for good, or until a time.\n/rank <player> <rank> <length>";
	}

	void Menu( string steamId )
	{
		var member = Member( steamId );
		if ( member is null ) return;
		var menu = SuperuserContextMenu.OpenAt( this, Mouse.Position );
		menu.AddPlayerHeading( steamId, SuperuserRanksRules.Name( member ) );
		var may = _refusal == "";
		System.Action open = () => { SuperuserMenuSections.Go( this, "players", steamId ); };
		menu.Add( "person", SuperuserLocale.Text( "Open profile" ), "", true, "", open );
		System.Action length = () => { ChangeLength( steamId ); };
		menu.Add( "timer", SuperuserLocale.Text( "Change length" ), "/rank " + steamId + " " + _rank.Id + " <length>", may, _refusal, length );
		System.Action remove = () => { Remove( steamId ); };
		menu.Add( "remove", SuperuserLocale.Text( "Remove from rank" ), "/rank " + steamId + " player", may, _refusal, remove );
	}

	void ChangeLength( string steamId )
	{
		var member = Member( steamId );
		if ( member is not null ) SuperuserRanksGrant.Open( this, _context, _rank.Id, member );
	}

	void Remove( string steamId )
	{
		var member = Member( steamId );
		if ( member is null || _refusal != "" ) return;
		var name = SuperuserRanksRules.Name( member );
		var done = _rank.Id == SuperuserRanksRules.Owner ? name + " is no longer an owner" : name + " is no longer " + SuperuserRanksRules.Title( _rank );
		SuperuserMenuSections.Change( this, "rank " + steamId + " " + SuperuserRanksRules.Player, done, "" );
	}

	/// <summary>Once a frame while shown: the page follows the data and the search; times left tick every few seconds.</summary>
	public void Pulse()
	{
		if ( _rank is null || _rank.Id == SuperuserRanksRules.Player ) return;
		var typed = _search.Text ?? "";
		if ( typed != _typed )
		{
			_typed = typed;
			_list.Ask( "members", _rank.Id, typed, 0 );
		}
		_list.Pulse( _context.Data );
		if ( !_temporary || RealTime.Now - _tickedAt < TickSeconds ) return;
		_tickedAt = RealTime.Now;
		_temporary = false;
		_list.Again();
	}

	public bool Back()
	{
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}
}

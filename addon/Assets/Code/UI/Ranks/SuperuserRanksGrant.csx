/// <summary>
/// Gives a player a rank, for good or for a time (a temporary rank ends on its own): a modal with the player (found
/// as you type among the players online and those with a rank, or a pasted Steam id), the rank (when not given: those
/// this admin may give, or no rank) and the length. The player's rank now is asked from the host when they are
/// picked; sending says what happened, with an Undo that puts back the rank they had and its time left.
/// </summary>
public sealed class SuperuserRanksGrant : Sandbox.UI.Panel
{
	const int MostFound = 8;

	SuperuserRanksContext _context;
	SuperuserModal _modal;
	SuperuserUserPicker _picker;
	Sandbox.UI.Panel _who;
	Sandbox.UI.Label _whoRank;
	SuperuserDropdown _rankChoice;
	SuperuserSegmented _lengths;
	SuperuserTextField _custom;
	Sandbox.UI.Label _problem;
	SuperuserMenuRankMember _member;
	SuperuserMenuPage _user;
	SuperuserMenuPage _found;
	string _steamId = "";
	string _name = "";
	string _rank = "";
	string _asked = "";
	int _foundStamp = -1;
	int _seen = -1;

	/// <summary>
	/// Opens it over the menu: <paramref name="rankId"/> "" lets the admin pick the rank; <paramref name="member"/>
	/// null lets them pick the player (else it changes how long that member keeps it, or their rank).
	/// </summary>
	public static void Open( Sandbox.UI.Panel anyPanel, SuperuserRanksContext context, string rankId, SuperuserMenuRankMember member )
	{
		var name = member is null ? "" : SuperuserRanksRules.Name( member );
		var title = member is not null && rankId != "" ? "Change how long " + name + " keeps it"
			: rankId == "" ? "Change " + name + "'s rank" : "Add a player to " + context.Title( rankId );
		var modal = SuperuserModal.Open( anyPanel, "m", title, "" );
		var grant = modal.Body.AddChild( new SuperuserRanksGrant() );
		grant.Fill( modal, context, rankId, member );
	}

	public SuperuserRanksGrant()
	{
		AddClass( "ranks-grant" );
		StyleSheet.Load( "/Code/UI/Ranks/SuperuserRanks.scss" );
	}

	void Fill( SuperuserModal modal, SuperuserRanksContext context, string rankId, SuperuserMenuRankMember member )
	{
		_modal = modal;
		_context = context;
		_rank = rankId;
		if ( member is null ) AddPicker();
		else Chosen( member.SteamId, SuperuserRanksRules.Name( member ) );
		_member = member;
		if ( rankId == "" ) AddRankChoice();
		AddLength();
		_problem = AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "ranks-problem" );
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action send = Send;
		var label = SuperuserLocale.Text( member is not null && rankId != "" ? "Save" : "Give rank" );
		modal.AddAction( label, "primary", send ).Tooltip = "/rank <player> <rank> [length]";
	}

	void AddPicker()
	{
		Field( SuperuserLocale.Text( "Player" ) );
		_picker = AddChild( new SuperuserUserPicker( SuperuserLocale.Text( "Name or Steam ID" ) ) );
		System.Action<string> asked = text => { _asked = text; _foundStamp = -1; _seen = -1; };
		_picker.Asked = asked;
		System.Action<SuperuserUserSuggestion> picked = user => { Chosen( user.SteamId, user.Name ); };
		_picker.Picked = picked;
		System.Action<string> resolved = id => { Chosen( id, id ); };
		_picker.Resolved = resolved;
		_who = AddChild<Sandbox.UI.Panel>( "ranks-who" );
		_picker.FocusField();
	}

	// Matches for the typed text: online players, then those with a rank (the host's first page for the search)
	void Find()
	{
		_found = _context.Data.Page( SuperuserRanksRules.Query( "members", "", _asked, 0 ) );
		if ( _found.State == "pending" || _found.Stamp == _foundStamp ) return;
		_foundStamp = _found.Stamp;
		var users = new List<SuperuserUserSuggestion>();
		var lower = _asked.ToLowerInvariant();
		var players = _context.Data.Players();
		for ( int i = 0; i < players.Count && i < 256 && users.Count < MostFound; i++ )
			if ( players[i].Name.ToLowerInvariant().Contains( lower ) ) users.Add( Suggestion( players[i].SteamId, players[i].Name, players[i].RankTitle ) );
		for ( int i = 0; i < _found.Items.Count && users.Count < MostFound; i++ )
		{
			var member = _found.Items[i] as SuperuserMenuRankMember;
			if ( member is null || Has( users, member.SteamId ) ) continue;
			users.Add( Suggestion( member.SteamId, SuperuserRanksRules.Name( member ), _context.Title( member.Rank ) ) );
		}
		_picker.Show( _asked, users, _found.State == "failed" ? _found.Problem : "" );
	}

	static SuperuserUserSuggestion Suggestion( string steamId, string name, string role )
	{
		var user = new SuperuserUserSuggestion();
		user.SteamId = steamId;
		user.Name = name;
		user.Role = role;
		return user;
	}

	static bool Has( List<SuperuserUserSuggestion> users, string steamId )
	{
		for ( int i = 0; i < users.Count; i++ )
			if ( users[i].SteamId == steamId ) return true;
		return false;
	}

	// The player chosen: avatar and name now, their rank once the host says
	void Chosen( string steamId, string name )
	{
		_steamId = steamId;
		_name = name;
		_member = null;
		_user = null;
		_seen = -1;
		if ( _who is null ) _who = AddChild<Sandbox.UI.Panel>( "ranks-who" );
		_who.DeleteChildren( true );
		_who.AddChild( new SuperuserAvatar() ).Show( steamId );
		_who.AddChild( new Sandbox.UI.Label( name ) ).AddClass( "player-name" );
		_whoRank = _who.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Asking for their rank" ) ) );
		_whoRank.AddClass( "ranks-who-rank" );
		if ( _picker is not null ) _picker.Text = "";
	}

	public override void Tick()
	{
		base.Tick();
		// Pages are looked at again only when the data moved (or the question changed)
		if ( _context is null || _context.Data.Version() == _seen ) return;
		_seen = _context.Data.Version();
		if ( _asked != "" && _picker is not null ) Find();
		if ( _steamId == "" || _member is not null ) return;
		_user = _context.Data.Page( SuperuserRanksRules.Query( "user", _steamId, "", 0 ) );
		if ( _user.State == "pending" ) return;
		_member = _user.Items.Count > 0 ? _user.Items[0] as SuperuserMenuRankMember : null;
		if ( _member is null )
		{
			_member = new SuperuserMenuRankMember();
			_member.SteamId = _steamId;
		}
		_whoRank.Text = _member.Rank == SuperuserRanksRules.Player ? SuperuserLocale.Text( "No rank" ) : _context.Title( _member.Rank ) + ", " + SuperuserRanksRules.Until( _member.ExpiresTicks ).ToLowerInvariant();
		if ( _rankChoice is not null ) _rankChoice.Set( _member.Rank, false );
	}

	void Field( string title )
	{
		AddChild( new Sandbox.UI.Label( title ) ).AddClass( "ranks-field-title" );
	}

	// The ranks this admin may give, highest first, and "No rank"
	void AddRankChoice()
	{
		Field( SuperuserLocale.Text( "Rank" ) );
		_rankChoice = AddChild( new SuperuserDropdown() );
		var ranks = _context.Ranks;
		for ( int i = 0; i < ranks.Count; i++ )
		{
			if ( ranks[i].Id == SuperuserRanksRules.Player || SuperuserRanksRules.AssignRefusal( _context.Data, ranks[i] ) != "" ) continue;
			_rankChoice.Add( ranks[i].Id, SuperuserRanksRules.Title( ranks[i] ) );
		}
		_rankChoice.Add( SuperuserRanksRules.Player, SuperuserLocale.Text( "No rank" ) );
		_rankChoice.Set( SuperuserRanksRules.Player, false );
	}

	void AddLength()
	{
		Field( SuperuserLocale.Text( "Length" ) );
		_lengths = AddChild( new SuperuserSegmented() );
		SuperuserRanksUi.AddLengths( _lengths );
		_lengths.Set( "", false );
		_custom = AddChild( new SuperuserTextField() );
		_custom.AddClass( "superuser-field" );
		_custom.AddClass( "ranks-custom-length" );
		_custom.Placeholder = "Or type a length: 12h, 3d, 2w";
		_custom.MaxLength = 16;
		if ( _member is not null && _member.ExpiresTicks > 0 ) _custom.Text = SuperuserRanksRules.Remaining( _member.ExpiresTicks );
	}

	// The length typed wins over the one picked; null when what was typed isn't a length
	string Length()
	{
		var typed = (_custom.Text ?? "").Trim().ToLowerInvariant();
		if ( typed == "" ) return _lengths.Value;
		var duration = SuperuserDuration.Parse( typed );
		if ( duration is null ) return null;
		return duration.IsPermanent ? "" : duration.Text();
	}

	void Send()
	{
		var rank = _rankChoice is null ? _rank : _rankChoice.Value;
		var length = Length();
		if ( !SuperuserSteamId.IsValid( _steamId ) ) { _problem.Text = SuperuserLocale.Text( "Pick a player first." ); return; }
		if ( _member is null ) { _problem.Text = "Still asking the server for their rank."; return; }
		if ( length is null ) { _problem.Text = "That isn't a length: use a number and m, h, d or w (30m, 12h, 3d)."; return; }
		if ( rank == SuperuserRanksRules.Player ) length = "";
		var refusal = rank == SuperuserRanksRules.Player ? "" : SuperuserRanksRules.AssignRefusal( _context.Data, _context.Find( rank ) );
		if ( refusal != "" ) { _problem.Text = refusal; return; }
		var done = rank == SuperuserRanksRules.Player ? _name + " no longer has a rank"
			: _name + " is now " + _context.Title( rank ) + SuperuserRanksUi.ForWords( length );
		var line = "rank " + _steamId + " " + rank + (length == "" ? "" : " " + length);
		// The host's Undo: it carries the exact end and the ranks they go back to after it
		if ( SuperuserMenuSections.Change( this, line, done, "" ) != 0 ) _modal.Close();
	}
}

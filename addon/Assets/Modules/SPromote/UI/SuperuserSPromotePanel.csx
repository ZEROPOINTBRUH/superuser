/// <summary>
/// sPromote's block on its Modules page: the rules, smallest time first (the rank, the playtime it takes, a button to
/// remove it), and a row to add one (a rank of the server, a time such as 10h). Every change runs as /promotion on the
/// host, with Undo. Asked again only when the menu's data moves.
/// </summary>
public sealed class SuperuserSPromotePanel : SuperuserModulePanel
{
	const int MostRows = 20;
	const int MostTime = 16;

	Sandbox.UI.Panel _body;
	SuperuserPropertySection _section;
	Sandbox.UI.Label _empty;
	SuperuserDropdown _rank;
	SuperuserTextField _time;
	List<SuperuserPropertyRow> _rows = new List<SuperuserPropertyRow>();
	SuperuserMenuQuery _rulesQuery = new SuperuserMenuQuery();
	SuperuserMenuQuery _ranksQuery = new SuperuserMenuQuery();
	int _version = -1;
	int _rulesStamp = -1;
	int _ranksStamp = -1;

	public override string Module() => "spromote";

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		_rulesQuery.List = SuperuserSPromoteModule.RulesList;
		_ranksQuery.List = SuperuserSPromoteModule.RanksList;
		_section = body.AddChild( new SuperuserPropertySection( "Rules", false ) );
		_section.SetTip( "A player gets a rule's rank once their total playtime reaches its time, if that rank is above theirs. Nobody is ever moved down." );
		_empty = _section.Content.AddChild( new Sandbox.UI.Label( "No rules yet: add one below." ) );
		_empty.AddClass( "row-hint" );
		_empty.Style.PaddingLeft = Sandbox.UI.Length.Pixels( 16f );
		BuildAdd();
	}

	void BuildAdd()
	{
		var row = _section.Add( new SuperuserPropertyRow( "Add a rule", "choice" ) );
		row.SetTip( "The rank to give and the playtime it takes: 90m, 10h or 2d." );
		_rank = row.AddDropdown();
		_time = new SuperuserTextField();
		_time.AddClass( "superuser-field" );
		_time.Placeholder = "10h";
		_time.MaxLength = MostTime;
		_time.Style.Width = Sandbox.UI.Length.Pixels( 72f );
		System.Func<string, bool> keys = button => { if ( button != "enter" ) return false; Add(); return true; };
		_time.Keys = keys;
		row.AddControl( _time );
		System.Action add = Add;
		row.AddControl( new SuperuserButton( "Add", "secondary", add ) );
	}

	void Add()
	{
		var rank = _rank.Value ?? "";
		var time = (_time.Text ?? "").Trim().ToLowerInvariant();
		if ( rank == "" || time == "" ) return;
		SuperuserMenuSections.Change( _body, $"promotion add {rank} {time}", $"Players become {rank} at {time} of playtime", $"promotion remove {rank}" );
		_time.Text = "";
	}

	void Remove( string rank, long minutes )
	{
		SuperuserMenuSections.Change( _body, $"promotion remove {rank}", $"Players no longer become {rank} for playtime", $"promotion add {rank} {minutes}m" );
	}

	public override void Update()
	{
		if ( _body is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		if ( data is null || data.Version() == _version ) return;
		_version = data.Version();
		var ranks = data.Page( _ranksQuery );
		if ( ranks is not null && ranks.State == "ok" && ranks.Stamp != _ranksStamp )
		{
			_ranksStamp = ranks.Stamp;
			Ranks( ranks );
		}

		var rules = data.Page( _rulesQuery );
		if ( rules is null || rules.Stamp == _rulesStamp ) return;
		_rulesStamp = rules.Stamp;
		if ( rules.State == "failed" ) _empty.Text = rules.Problem;
		if ( rules.State == "ok" ) Rules( rules );
	}

	void Ranks( SuperuserMenuPage page )
	{
		var was = _rank.Value ?? "";
		_rank.ClearChoices();
		var first = "";
		for ( var i = 0; i < page.Items.Count && i < MostRows; i++ )
		{
			var item = page.Items[i] as JsonObject;
			var rank = item is null || item["rank"] is null ? "" : item["rank"].ToString();
			if ( rank == "" ) continue;
			if ( first == "" ) first = rank;
			_rank.Add( rank, rank );
		}

		_rank.Set( was != "" ? was : first, false );
		// The pick isn't a setting: no reset button for it
		_rank.Default = _rank.Value;
	}

	void Rules( SuperuserMenuPage page )
	{
		for ( var i = 0; i < _rows.Count; i++ )
		{
			_section.Rows.Remove( _rows[i] );
			_rows[i].Delete( true );
		}

		_rows.Clear();
		for ( var i = 0; i < page.Items.Count && i < MostRows; i++ )
		{
			var item = page.Items[i] as JsonObject;
			if ( item is null || item["rank"] is null || item["minutes"] is null ) continue;
			_rows.Add( RuleRow( item["rank"].ToString(), item["minutes"].GetValue<long>(), item["words"] is null ? "" : item["words"].ToString(), i ) );
		}

		_empty.Style.Display = _rows.Count == 0 ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
	}

	SuperuserPropertyRow RuleRow( string rank, long minutes, string words, int index )
	{
		var row = new SuperuserPropertyRow( rank, "text" );
		_section.Content.AddChild( row );
		_section.Content.SetChildIndex( row, index + 1 );
		_section.Rows.Add( row );
		row.SetTip( $"Players become {rank} once they have played {words} here." );
		var time = row.AddControl( new Sandbox.UI.Label( "at " + words ) );
		time.Style.Width = Sandbox.UI.Length.Pixels( 120f );
		time.Style.FontColor = new Color( 0.74f, 0.75f, 0.78f, 1f );
		System.Action remove = () => { Remove( rank, minutes ); };
		row.AddControl( new SuperuserIconButton( "delete", "Remove this rule", "", remove ) );
		return row;
	}
}

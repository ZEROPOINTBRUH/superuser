/// <summary>
/// One rank on the right of the Ranks tab: its name and what defines it in a line under it, then Members (everyone
/// who may give ranks), Permissions and Settings (owners only: those are rank definitions). The rank's own
/// definition (its entries and limits) is asked for when it is picked.
/// </summary>
public sealed class SuperuserRanksDetail : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _facts;
	SuperuserSegmented _tabs;
	SuperuserRanksMembers _members;
	SuperuserRanksPermissions _permissions;
	SuperuserRanksSettings _settings;
	SuperuserMenuRank _rank;
	SuperuserMenuPage _definition;
	int _version = -1;
	int _stamp = -1;

	public SuperuserRanksDetail( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-detail" );
		var head = AddChild<Sandbox.UI.Panel>( "ranks-detail-head" );
		_title = head.AddChild( new Sandbox.UI.Label( "" ) );
		_title.AddClass( "ranks-title" );
		_facts = SuperuserText.Clip( head.AddChild( new Sandbox.UI.Label( "" ) ) );
		_facts.AddClass( "ranks-facts" );
		_tabs = AddChild( new SuperuserSegmented() );
		_tabs.AddClass( "ranks-detail-tabs" );
		_tabs.Add( "members", SuperuserLocale.Text( "Members" ), "", SuperuserLocale.Text( "Who holds this rank, and until when." ) );
		_tabs.Add( "permissions", SuperuserLocale.Text( "Permissions" ), "", SuperuserLocale.Text( "What this rank may do." ) );
		_tabs.Add( "settings", SuperuserLocale.Text( "Settings" ), "", SuperuserLocale.Text( "Immunity, inheritance and length limits." ) );
		System.Action<string> picked = value => { ShowTab( value ); };
		_tabs.Changed = picked;
		_members = AddChild( new SuperuserRanksMembers( context ) );
		_permissions = AddChild( new SuperuserRanksPermissions( context ) );
		_settings = AddChild( new SuperuserRanksSettings( context ) );
		_tabs.Set( "members", false );
		ShowTab( "members" );
	}

	void ShowTab( string tab )
	{
		_members.SetClass( "hidden", tab != "members" );
		_permissions.SetClass( "hidden", tab != "permissions" );
		_settings.SetClass( "hidden", tab != "settings" );
	}

	/// <summary>Shows <paramref name="rank"/> (a summary from the ranks list; null shows nothing).</summary>
	public void TakeIn( SuperuserMenuRank rank )
	{
		SetClass( "hidden", rank is null );
		if ( rank is null ) return;
		var fresh = _rank is null || _rank.Id != rank.Id;
		_rank = rank;
		_title.Text = SuperuserRanksRules.Title( rank );
		_facts.Text = Facts( rank );
		var owner = SuperuserRanksRules.MayEdit( _context.Data );
		var definable = owner && rank.Id != SuperuserRanksRules.Owner;
		_tabs.SetClass( "hidden", !definable );
		if ( _tabs.Value != "members" && !definable )
		{
			_tabs.Set( "members", false );
			ShowTab( "members" );
		}
		_members.TakeIn( rank, fresh );
		if ( !definable ) return;
		_permissions.TakeIn( rank, fresh );
		_settings.TakeIn( rank, fresh );
		if ( fresh )
		{
			_version = -1;
			_stamp = -1;
		}
	}

	// "Immunity 10, inherits Player, 3 members", in words
	string Facts( SuperuserMenuRank rank )
	{
		if ( rank.Id == SuperuserRanksRules.Owner ) return "Immunity 100, every permission; owners can't act on each other";
		var text = "Immunity " + rank.Immunity;
		if ( rank.Parents.Count > 0 )
		{
			var names = new List<string>();
			for ( int i = 0; i < rank.Parents.Count && i < 16; i++ ) names.Add( _context.Title( rank.Parents[i] ) );
			text += ", inherits " + string.Join( ", ", names );
		}
		if ( rank.Id == SuperuserRanksRules.Player ) return text + ", everyone without a rank";
		return text + ", " + rank.Members + (rank.Members == 1 ? " member" : " members");
	}

	/// <summary>Once a frame while shown: the open tab follows the data; the rank's definition comes for Settings.</summary>
	public void Pulse()
	{
		if ( _rank is null ) return;
		if ( _tabs.Value == "members" ) _members.Pulse();
		else if ( _tabs.Value == "permissions" ) _permissions.Pulse();
		else
		{
			Definition();
			_settings.Pulse();
		}
	}

	// The rank's own entries and limits, asked for while Settings shows
	void Definition()
	{
		var data = _context.Data;
		if ( data.Version() == _version ) return;
		_version = data.Version();
		_definition = data.Page( SuperuserRanksRules.Query( "rank", _rank.Id, "", 0 ) );
		if ( _definition.State != "ok" || _definition.Stamp == _stamp ) return;
		_stamp = _definition.Stamp;
		var full = _definition.Items.Count > 0 ? _definition.Items[0] as SuperuserMenuRank : null;
		_settings.TakeDefinition( full );
	}

	public bool Back()
	{
		if ( _tabs.Value == "members" ) return _members.Back();
		if ( _tabs.Value == "permissions" && _permissions.Back() ) return true;
		_tabs.Set( "members", false );
		ShowTab( "members" );
		return true;
	}
}

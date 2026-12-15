/// <summary>
/// One player in the Players tab, asked from the host when picked: avatar, name, rank and Change rank, then the
/// permissions given to them directly (Allowed in green, Denied in red; these win over every rank), a field to find
/// another key, and Allow, Deny and Clear for the picked one. Shows a balanced empty state when nobody is picked.
/// </summary>
public sealed class SuperuserRanksDirect : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	Sandbox.UI.Panel _empty;
	Sandbox.UI.Panel _content;
	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _rank;
	SuperuserButton _change;
	SuperuserSuggestField _add;
	SuperuserButton _allow;
	SuperuserButton _deny;
	SuperuserButton _clear;
	SuperuserTable _table;
	Sandbox.UI.Label _none;
	List<SuperuserTableRow> _rows = new List<SuperuserTableRow>();
	SuperuserMenuRankMember _member;
	SuperuserMenuPage _keys;
	string _steamId = "";
	string _extra = "";
	string _asked = "-";
	int _version = -1;
	int _stamp = -1;
	int _keysStamp = -1;

	/// <summary>The player currently shown on the right, or "" when none is picked.</summary>
	public string SteamId => _steamId;

	public SuperuserRanksDirect( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-detail" );
		BuildEmpty();
		BuildContent();
	}

	void BuildEmpty()
	{
		_empty = AddChild<Sandbox.UI.Panel>( "ranks-direct-empty" );
		SuperuserIcons.Add( _empty, "person" ).AddClass( "ranks-empty-icon" );
		_empty.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Select a player" ) ) ).AddClass( "ranks-empty-title" );
		_empty.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Pick someone from the list or search above to manage their rank and direct permissions." ) ) ).AddClass( "ranks-empty-text" );
	}

	void BuildContent()
	{
		_content = AddChild<Sandbox.UI.Panel>( "ranks-direct-content hidden" );
		var head = _content.AddChild<Sandbox.UI.Panel>( "ranks-person" );
		_avatar = head.AddChild( new SuperuserAvatar() );
		_avatar.AddClass( "large" );
		var words = head.AddChild<Sandbox.UI.Panel>( "ranks-person-words" );
		_name = SuperuserText.Clip( words.AddChild( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "ranks-title" );
		_rank = words.AddChild( new Sandbox.UI.Label( "" ) );
		_rank.AddClass( "ranks-facts" );
		System.Action change = () => { if ( _member is not null ) SuperuserRanksGrant.Open( this, _context, "", _member ); };
		_change = head.AddChild( new SuperuserButton( SuperuserLocale.Text( "Change rank" ), "secondary", change ) );
		_change.Tooltip = "/rank <player> <rank> [length]";
		var find = _content.AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_add = find.AddChild( new SuperuserSuggestField( SuperuserLocale.Text( "Find a permission to give or deny" ) ) );
		_add.AddClass( "ranks-add-key" );
		System.Action<string> asked = text => { _asked = text; _keysStamp = -1; _version = -1; };
		_add.Asked = asked;
		System.Action<SuperuserSuggestion> picked = item => { Extra( item.Key ); };
		_add.Picked = picked;
		var bar = _content.AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_allow = Button( bar, SuperuserLocale.Text( "Allow" ), "secondary", "allow" );
		_deny = Button( bar, SuperuserLocale.Text( "Deny" ), "ghost destructive", "deny" );
		_clear = Button( bar, SuperuserLocale.Text( "Clear" ), "ghost", "unset" );
		_none = _content.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Nothing given to this player directly: their rank decides. Find a permission above to give or deny it." ) ) );
		_none.AddClass( "ranks-note" );
		_table = _content.AddChild( new SuperuserTable() );
		_table.AddColumn( SuperuserLocale.Text( "Permission" ), 0f, true, false );
		_table.AddColumn( SuperuserLocale.Text( "Effect" ), 100f, true, false );
		System.Action<string> selected = key => { Buttons(); };
		_table.SelectionChanged = selected;
	}

	SuperuserButton Button( Sandbox.UI.Panel bar, string label, string kind, string how )
	{
		System.Action act = () => { Set( _table.Selected, how ); };
		return bar.AddChild( new SuperuserButton( label, kind, act ) );
	}

	/// <summary>Shows player <paramref name="steamId"/> (asked from the host).</summary>
	public void Open( string steamId )
	{
		if ( steamId == _steamId && !_content.HasClass( "hidden" ) ) return;
		_steamId = steamId;
		_extra = "";
		_member = null;
		_version = -1;
		_stamp = -1;
		_empty.AddClass( "hidden" );
		_content.RemoveClass( "hidden" );
		_avatar.Show( steamId );
		_name.Text = steamId;
		_rank.Text = SuperuserLocale.Text( "Loading..." );
		_change.SetEnabled( false, SuperuserLocale.Text( "Loading rank..." ) );
		_rows.Clear();
		_table.SetRows( _rows );
	}

	/// <summary>Once a frame while shown: the player's page and the key suggestions follow the data.</summary>
	public void Pulse()
	{
		if ( _steamId == "" || _context.Data.Version() == _version ) return;
		_version = _context.Data.Version();
		if ( _asked != "-" ) Keys();
		var page = _context.Data.Page( SuperuserRanksRules.Query( "user", _steamId, "", 0 ) );
		if ( page.State == "pending" || page.Stamp == _stamp ) return;
		_stamp = page.Stamp;
		_member = page.Items.Count > 0 ? page.Items[0] as SuperuserMenuRankMember : null;
		Show( page );
	}

	void Show( SuperuserMenuPage page )
	{
		if ( _member is null )
		{
			_rank.Text = page.State == "failed" ? page.Problem : "The server knows nothing about this player.";
			return;
		}
		_name.Text = SuperuserRanksRules.Name( _member );
		_rank.Text = _member.Rank == SuperuserRanksRules.Player ? SuperuserLocale.Text( "No rank" ) : _context.Title( _member.Rank ) + ", " + SuperuserRanksRules.Until( _member.ExpiresTicks ).ToLowerInvariant();
		_change.SetEnabled( true, "" );
		_change.Tooltip = "/rank <player> <rank> [length]";
		_rows.Clear();
		for ( int i = 0; i < _member.Allowed.Count && i < 1024; i++ ) _rows.Add( Row( _member.Allowed[i], "allow" ) );
		for ( int i = 0; i < _member.Denied.Count && i < 1024; i++ ) _rows.Add( Row( _member.Denied[i], "deny" ) );
		if ( _extra != "" && Effect( _extra ) == "" ) _rows.Add( Row( _extra, "" ) );
		_none.SetClass( "hidden", _rows.Count > 0 );
		_table.SetClass( "hidden", _rows.Count == 0 );
		_table.SetRows( _rows );
		Buttons();
	}

	static SuperuserTableRow Row( string key, string effect )
	{
		var row = new SuperuserTableRow();
		row.Key = key;
		row.Cells.Add( key );
		row.Cells.Add( SuperuserLocale.Text( effect == "allow" ? "Allowed" : effect == "deny" ? "Denied" : "Not set" ) );
		row.Tones.Add( "" );
		row.Tones.Add( effect == "allow" ? "ok" : effect == "deny" ? "error" : "muted" );
		return row;
	}

	string Effect( string key )
	{
		if ( _member is null ) return "-";
		return _member.Allowed.Contains( key ) ? "allow" : _member.Denied.Contains( key ) ? "deny" : "";
	}

	// Keys holding the typed text, with what they allow: the host's first page for the search
	void Keys()
	{
		_keys = _context.Data.Page( SuperuserRanksRules.Query( "permissions", "", _asked, 0 ) );
		if ( _keys.State == "pending" || _keys.Stamp == _keysStamp ) return;
		_keysStamp = _keys.Stamp;
		var found = new List<SuperuserSuggestion>();
		for ( int i = 0; i < _keys.Items.Count && found.Count < 8; i++ )
		{
			var permission = _keys.Items[i] as SuperuserMenuPermission;
			if ( permission is null ) continue;
			var item = new SuperuserSuggestion();
			item.Key = permission.Key;
			item.Name = permission.Key;
			item.Sub = permission.Description;
			item.Icon = "lock";
			found.Add( item );
		}
		_add.Show( _asked, found );
	}

	// A key picked from the field: listed (Not set) and selected, ready for Allow or Deny
	void Extra( string key )
	{
		_extra = key;
		_stamp = -1;
		_version = -1;
		Pulse();
		_table.Select( key );
	}

	void Buttons()
	{
		var key = _table.Selected;
		var effect = key == "" ? "-" : Effect( key );
		var pick = SuperuserLocale.Text( "Pick a permission first." );
		_allow.SetEnabled( effect != "-" && effect != "allow", effect == "-" ? pick : SuperuserLocale.Text( "Already allowed to this player." ) );
		_deny.SetEnabled( effect != "-" && effect != "deny", effect == "-" ? pick : SuperuserLocale.Text( "Already denied to this player." ) );
		_clear.SetEnabled( effect == "allow" || effect == "deny", effect == "-" ? pick : SuperuserLocale.Text( "Nothing is set for this player." ) );
	}

	void Set( string key, string how )
	{
		var before = key == "" ? "-" : Effect( key );
		if ( before == "-" ) return;
		var undo = before == "" ? "unset" : before;
		if ( undo == how ) return;
		var name = SuperuserRanksRules.Name( _member );
		var done = how == "allow" ? name + " may now " + key : how == "deny" ? name + " is denied " + key : name + " follows their rank for " + key;
		SuperuserMenuSections.Change( this, "user " + how + " " + _steamId + " " + key, done, "user " + undo + " " + _steamId + " " + key );
	}

	/// <summary>Escape: clears the picked player.</summary>
	public bool Back()
	{
		if ( _steamId == "" ) return false;
		_steamId = "";
		_content.AddClass( "hidden" );
		_empty.RemoveClass( "hidden" );
		return true;
	}
}

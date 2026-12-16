/// <summary>
/// A rank's permissions (owners only), 20 a page from the host: a search and "Granted" or "All" over a table of keys
/// with their effect in coloured words (Allowed green, Denied red, inherited ones in secondary text naming the rank
/// they come from; what each allows in its tooltip), and Allow, Deny and Clear for the picked key. Each change says
/// so, with an Undo. Permissions are exact keys, denied until granted; a deny anywhere it inherits wins.
/// </summary>
public sealed class SuperuserRanksPermissions : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	SuperuserTextField _search;
	SuperuserSegmented _scope;
	SuperuserButton _allow;
	SuperuserButton _deny;
	SuperuserButton _clear;
	SuperuserRanksPaged _list;
	SuperuserMenuRank _rank;
	string _typed = "";

	public SuperuserRanksPermissions( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-permissions" );
		var bar = AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_search = SuperuserRanksUi.Search( bar, SuperuserLocale.Text( "Search permissions" ) );
		_scope = bar.AddChild( new SuperuserSegmented() );
		_scope.AddClass( "ranks-scope" );
		_scope.Add( "granted", SuperuserLocale.Text( "Granted" ), "", SuperuserLocale.Text( "Keys this rank allows or denies, itself or through the ranks it inherits." ) );
		_scope.Add( "permissions", SuperuserLocale.Text( "All" ), "", SuperuserLocale.Text( "Every permission the server knows." ) );
		_scope.Set( "permissions", false );
		System.Action<string> scoped = value => { Ask(); };
		_scope.Changed = scoped;
		bar = AddChild<Sandbox.UI.Panel>( "ranks-toolbar" );
		_allow = Button( bar, SuperuserLocale.Text( "Allow" ), "secondary", "allow" );
		_deny = Button( bar, SuperuserLocale.Text( "Deny" ), "ghost destructive", "deny" );
		_clear = Button( bar, SuperuserLocale.Text( "Clear" ), "ghost", "unset" );
		_list = AddChild( new SuperuserRanksPaged() );
		var table = _list.Table;
		table.AddColumn( SuperuserLocale.Text( "Permission" ), 0f, false, false );
		table.AddColumn( SuperuserLocale.Text( "Effect" ), 140f, false, false );
		System.Func<object, SuperuserTableRow> make = Row;
		_list.MakeRow = make;
		System.Action filled = Buttons;
		_list.Filled = filled;
		System.Action<string> selected = key => { Buttons(); };
		table.SelectionChanged = selected;
		System.Action<string> menu = Menu;
		table.RowMenu = menu;
		System.Action<string> flip = key => { Set( key, Effect( key ) == "allow" ? "unset" : "allow" ); };
		table.RowActivated = flip;
	}

	SuperuserButton Button( Sandbox.UI.Panel bar, string label, string kind, string how )
	{
		System.Action act = () => { Set( _list.Table.Selected, how ); };
		return bar.AddChild( new SuperuserButton( label, kind, act ) );
	}

	public void TakeIn( SuperuserMenuRank rank, bool fresh )
	{
		_rank = rank;
		if ( !fresh ) return;
		_search.Text = "";
		_typed = "";
		_scope.Set( "permissions", false );
		Ask();
	}

	void Ask()
	{
		if ( _rank is null ) return;
		var granted = _scope.Value == "granted";
		_list.Table.Empty = SuperuserLocale.Text( granted ? "This rank grants nothing yet: show All to allow one" : "No permissions match" );
		_list.Ask( _scope.Value, _rank.Id, _typed, 0 );
	}

	SuperuserTableRow Row( object item )
	{
		var permission = item as SuperuserMenuPermission;
		if ( permission is null ) return null;
		var effect = permission.Effect ?? "";
		var row = new SuperuserTableRow();
		row.Key = permission.Key;
		row.Cells.Add( permission.Key );
		row.Cells.Add( Words( effect ) );
		var tip = permission.Description ?? "";
		var about = permission.Title ?? "";
		if ( !string.IsNullOrEmpty( permission.Category ) ) about = about == "" ? permission.Category : permission.Category + " — " + about;
		if ( about != "" ) tip = tip == "" ? about : about + "\n" + tip;
		row.Tips.Add( tip );
		row.Tones.Add( "" );
		row.Tones.Add( effect == "allow" ? "ok" : effect == "deny" ? "error" : "muted" );
		return row;
	}

	// The effect in words: set here, inherited from a rank, or not granted
	string Words( string effect )
	{
		if ( effect == "allow" ) return SuperuserLocale.Text( "Allowed" );
		if ( effect == "deny" ) return SuperuserLocale.Text( "Denied" );
		if ( effect.StartsWith( "allow:" ) ) return SuperuserLocale.Format( "From {0}", _context.Title( effect.Substring( 6 ) ), null, null );
		if ( effect.StartsWith( "deny:" ) ) return SuperuserLocale.Format( "Denied by {0}", _context.Title( effect.Substring( 5 ) ), null, null );
		return SuperuserLocale.Text( "Not granted" );
	}

	// What the key does on this rank: "allow", "deny", inherited or "" (unknown off this page: "-")
	string Effect( string key )
	{
		var permission = _list.Item( key ) as SuperuserMenuPermission;
		return permission is null ? "-" : permission.Effect ?? "";
	}

	// Allow, Deny and Clear fit what the picked key has set on this rank
	void Buttons()
	{
		var key = _list.Table.Selected;
		var effect = key == "" ? "-" : Effect( key );
		var pick = SuperuserLocale.Text( "Pick a permission first." );
		_allow.SetEnabled( effect != "-" && effect != "allow", effect == "-" ? pick : SuperuserLocale.Text( "This rank already allows it." ) );
		_deny.SetEnabled( effect != "-" && effect != "deny", effect == "-" ? pick : SuperuserLocale.Text( "This rank already denies it." ) );
		_clear.SetEnabled( effect == "allow" || effect == "deny", effect == "-" ? pick : SuperuserLocale.Text( "Nothing is set on this rank for it." ) );
		if ( effect == "-" || _rank is null ) return;
		if ( effect != "allow" ) _allow.Tooltip = "/group allow " + _rank.Id + " " + key;
		if ( effect != "deny" ) _deny.Tooltip = "/group deny " + _rank.Id + " " + key;
		if ( effect == "allow" || effect == "deny" ) _clear.Tooltip = "Back to what it inherits.\n/group unset " + _rank.Id + " " + key;
	}

	void Menu( string key )
	{
		var effect = Effect( key );
		if ( effect == "-" || _rank is null ) return;
		var menu = SuperuserContextMenu.OpenAt( this, Mouse.Position );
		menu.AddHeading( key );
		System.Action allow = () => { Set( key, "allow" ); };
		menu.Add( "check", SuperuserLocale.Text( "Allow" ), "/group allow " + _rank.Id + " " + key, effect != "allow", SuperuserLocale.Text( "This rank already allows it." ), allow );
		System.Action deny = () => { Set( key, "deny" ); };
		menu.Add( "ban", SuperuserLocale.Text( "Deny" ), "/group deny " + _rank.Id + " " + key, effect != "deny", SuperuserLocale.Text( "This rank already denies it." ), deny );
		System.Action clear = () => { Set( key, "unset" ); };
		menu.Add( "reset", SuperuserLocale.Text( "Clear" ), "/group unset " + _rank.Id + " " + key, effect == "allow" || effect == "deny", SuperuserLocale.Text( "Nothing is set on this rank for it." ), clear );
	}

	// Runs the change; Undo puts back what this rank had set for the key
	void Set( string key, string how )
	{
		var before = key == "" ? "-" : Effect( key );
		if ( before == "-" || _rank is null ) return;
		var undo = before == "allow" || before == "deny" ? before : "unset";
		if ( undo == how ) return;
		var title = SuperuserRanksRules.Title( _rank );
		var done = how == "allow" ? title + " may now " + key : how == "deny" ? title + " is denied " + key : title + " no longer sets " + key;
		SuperuserMenuSections.Change( this, "group " + how + " " + _rank.Id + " " + key, done, "group " + undo + " " + _rank.Id + " " + key );
	}

	public void Pulse()
	{
		var typed = _search.Text ?? "";
		if ( typed != _typed )
		{
			_typed = typed;
			Ask();
		}
		_list.Pulse( _context.Data );
	}

	public bool Back()
	{
		if ( (_search.Text ?? "") == "" ) return false;
		_search.Text = "";
		return true;
	}
}

/// <summary>
/// Check access: whether a player has a permission, and which rank or entry decides it. Pick the player (online,
/// stored, or a Steam id) and the permission, then Check; the host's answer shows under it, allowed in green and
/// denied in red.
/// </summary>
public sealed class SuperuserRanksCheck : Sandbox.UI.Panel
{
	SuperuserRanksContext _context;
	SuperuserUserPicker _player;
	Sandbox.UI.Panel _who;
	SuperuserSuggestField _key;
	Sandbox.UI.Label _answer;
	string _steamId = "";
	string _permission = "";
	int _request;
	string _asked = "-";
	int _keysStamp = -1;
	int _version = -1;

	public SuperuserRanksCheck( SuperuserRanksContext context )
	{
		_context = context;
		AddClass( "ranks-check" );
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Shows whether a player has a permission, and which rank or entry decides it." ) ) ).AddClass( "ranks-note" );
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Player" ) ) ).AddClass( "ranks-field-title" );
		_player = AddChild( new SuperuserUserPicker( SuperuserLocale.Text( "Name or Steam ID" ) ) );
		System.Action<string> asked = Find;
		_player.Asked = asked;
		System.Action<SuperuserUserSuggestion> picked = user => { Chosen( user.SteamId ); };
		_player.Picked = picked;
		System.Action<string> resolved = id => { Chosen( id ); };
		_player.Resolved = resolved;
		_who = AddChild<Sandbox.UI.Panel>( "ranks-who" );
		AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Permission" ) ) ).AddClass( "ranks-field-title" );
		_key = AddChild( new SuperuserSuggestField( "admin.players.ban" ) );
		_key.KeepText = true;
		System.Action<string> keys = text => { _asked = text; _keysStamp = -1; _version = -1; };
		_key.Asked = keys;
		System.Action<SuperuserSuggestion> key = item => { _permission = item.Key; };
		_key.Picked = key;
		System.Action<string> entered = text => { _permission = text; Check(); };
		_key.Entered = entered;
		System.Action check = Check;
		var button = AddChild( new SuperuserButton( SuperuserLocale.Text( "Check" ), "primary", check ) );
		button.Tooltip = "/explain <player> <permission>";
		_answer = AddChild( new Sandbox.UI.Label( "" ) );
		_answer.AddClass( "ranks-answer" );
	}

	/// <summary>The tab came up: the player field takes the keyboard when nobody is picked yet.</summary>
	public void Arrived()
	{
		if ( _steamId == "" ) _player.FocusField();
	}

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
		_player.Show( text, found, "" );
	}

	void Chosen( string steamId )
	{
		_steamId = steamId;
		_player.Text = "";
		_who.DeleteChildren( true );
		_who.AddChild( new SuperuserAvatar() ).Show( steamId );
		_who.AddChild( new Sandbox.UI.Label( Named( steamId ) ) ).AddClass( "player-name" );
		_who.AddChild( new Sandbox.UI.Label( steamId ) ).AddClass( "ranks-who-rank" );
		_key.FocusField();
	}

	// A player online's name, else the Steam id
	string Named( string steamId )
	{
		var players = _context.Data.Players();
		for ( int i = 0; i < players.Count && i < 256; i++ )
			if ( players[i].SteamId == steamId ) return players[i].Name;
		return steamId;
	}

	// Keys holding the typed text: the host's first page for the search
	void Keys()
	{
		var page = _context.Data.Page( SuperuserRanksRules.Query( "permissions", "", _asked, 0 ) );
		if ( page.State == "pending" || page.Stamp == _keysStamp ) return;
		_keysStamp = page.Stamp;
		var found = new List<SuperuserSuggestion>();
		for ( int i = 0; i < page.Items.Count && found.Count < 8; i++ )
		{
			var permission = page.Items[i] as SuperuserMenuPermission;
			if ( permission is null ) continue;
			var item = new SuperuserSuggestion();
			item.Key = permission.Key;
			item.Name = permission.Key;
			item.Sub = permission.Description;
			item.Icon = "lock";
			found.Add( item );
		}
		_key.Show( _asked, found );
	}

	void Check()
	{
		var permission = _permission != "" ? _permission : (_key.Text ?? "").Trim().ToLowerInvariant();
		if ( !SuperuserSteamId.IsValid( _steamId ) ) { Answer( SuperuserLocale.Text( "Pick a player first." ), "error" ); return; }
		if ( !SuperuserKey.IsValid( permission ) ) { Answer( SuperuserLocale.Text( "Pick a permission first." ), "error" ); return; }
		_request = SuperuserMenuSections.Run( this, "explain " + _steamId + " " + permission );
		_permission = "";
		Answer( SuperuserLocale.Text( _request == 0 ? "Couldn't send request." : "Checking..." ), _request == 0 ? "error" : "muted" );
	}

	void Answer( string text, string tone )
	{
		_answer.Text = text;
		_answer.SetClass( "ok", tone == "ok" );
		_answer.SetClass( "error", tone == "error" );
		_answer.SetClass( "muted", tone == "muted" );
	}

	public override void Tick()
	{
		base.Tick();
		if ( _context is null || _context.Data.Version() == _version ) return;
		_version = _context.Data.Version();
		if ( _asked != "-" ) Keys();
		if ( _request == 0 ) return;
		var result = _context.Data.Result( _request );
		if ( result is not null && result.State == "pending" ) return;
		_request = 0;
		if ( result is null ) return;
		var allowed = result.State == "ok" && result.Text.StartsWith( "Allowed" );
		Answer( result.Text, allowed ? "ok" : "error" );
	}
}

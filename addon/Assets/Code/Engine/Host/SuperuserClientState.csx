/// <summary>
/// What one machine heard from the host: answers to its requests, its command catalog and notices (shown as chat
/// lines), the gagged players, whose voice the game's adapter stops playing on this machine, and the admin menu's
/// data (kept until the menu's feed takes it). Answers to the menu's own requests go to the menu, not the chat box. A
/// joined player's machine also reports its client token once.
/// </summary>
public sealed class SuperuserClientState
{
	public const int KeptAnswers = 20;
	const int MaximumLines = 40;
	const int MaximumWarnings = 8;
	const float SilenceSeconds = 1f;
	const int KeptMenu = 64;
	const int KeptQuiet = 64;

	const string TokenPath = "superuser/client-token.txt";

	List<string> _answers = new List<string>();
	List<string> _menu = new List<string>();
	List<string> _menuAnswers = new List<string>();
	List<string> _quiet = new List<string>();
	float _silencedAt = -100f;
	bool _identified;

	/// <summary>The commands this player may run, as the host last sent them (JSON).</summary>
	public string Catalog { get; private set; } = "";

	/// <summary>Goes up whenever something here changes.</summary>
	public int Version { get; private set; }

	/// <summary>The latest answers, oldest first (JSON, a copy).</summary>
	public List<string> Answers() => _answers.ToList();

	public void Answered( string json )
	{
		if ( json is null || json.Length > SuperuserRequest.MaximumLength * 8 ) return;
		Version++;
		try
		{
			var answer = SuperuserJson.Parse( json );
			var id = SuperuserJson.Text( answer, "id", SuperuserModerationRecord.MaximumIdLength, "answer" );
			if ( _quiet.Remove( id ) )
			{
				_menuAnswers.Add( json );
				if ( _menuAnswers.Count > KeptMenu ) _menuAnswers.RemoveAt( 0 );
				return;
			}

			_answers.Add( json );
			if ( _answers.Count > KeptAnswers ) _answers.RemoveAt( 0 );
			Show( SuperuserJson.Text( answer, "text", SuperuserRequest.MaximumLength * 8, "answer" ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: an answer from the host couldn't be read: " + e.Message );
		}
	}

	/// <summary>The menu asks the host under this request id: its answer goes to the menu (<see cref="TakeMenuAnswers"/>), not the chat box.</summary>
	public void Quiet( string id )
	{
		_quiet.Add( id );
		if ( _quiet.Count > KeptQuiet ) _quiet.RemoveAt( 0 );
	}

	/// <summary>The answers to the menu's requests since the last call, oldest first (JSON).</summary>
	public List<string> TakeMenuAnswers()
	{
		var taken = _menuAnswers;
		_menuAnswers = new List<string>();
		return taken;
	}

	/// <summary>Menu data from the host (only staff get any); kept until the menu's feed takes it.</summary>
	public void Menu( string json )
	{
		if ( json is null ) return;
		if ( json.Length > SuperuserMenuHost.MaximumMessage )
		{
			Log.Warning( $"Superuser: menu data from the host was {json.Length} characters, over {SuperuserMenuHost.MaximumMessage}; dropped." );
			return;
		}

		_menu.Add( json );
		if ( _menu.Count > KeptMenu ) _menu.RemoveAt( 0 );
	}

	/// <summary>The menu data since the last call, oldest first (JSON).</summary>
	public List<string> TakeMenu()
	{
		var taken = _menu;
		_menu = new List<string>();
		return taken;
	}

	public void Cataloged( string json )
	{
		Catalog = json ?? "";
		Version++;
	}

	public void Noticed( string text ) => Show( text ?? "" );

	/// <summary>Another player took over as host: the client token goes to them too (once).</summary>
	public void HostChanged()
	{
		_identified = false;
	}

	/// <summary>Warnings from the host: each as chat lines and on the centre notice, then confirmed back so the host stops keeping them.</summary>
	public void Warned( SuperuserHost host, string json )
	{
		var notices = new List<SuperuserWarningNotice>();
		try
		{
			var root = SuperuserJson.Parse( "{\"notices\":" + (json ?? "") + "}" );
			var array = SuperuserJson.Array( root, "notices", MaximumWarnings, "warnings" );
			for ( var i = 0; i < array.Count; i++ ) notices.Add( SuperuserWarningNotice.Read( SuperuserJson.Item( array, i, "warning" ), "warning" ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: warnings from the host couldn't be read: " + e.Message );
			return;
		}

		var ids = new List<string>();
		foreach ( var notice in notices )
		{
			Show( string.Join( "\n", notice.ChatLines() ) );
			ids.Add( notice.Id );
		}

		SuperuserWarningScreen.Show( host.Scene, notices );
		if ( ids.Count > 0 ) host.WarningsSeen( string.Join( ",", ids ) );
	}

	public void Update( SuperuserHost host )
	{
		if ( !_identified ) Identify( host );
		if ( RealTime.Now - _silencedAt < SilenceSeconds ) return;
		_silencedAt = RealTime.Now;
		var adapter = host.Adapter;
		if ( adapter is not null ) adapter.Silence( host.Gagged ?? "" );
	}

	// Once per connection, a joined player's machine tells the host its client token, one of the ban-evasion signals:
	// a hash of the machine's own secret (made once, kept in its data folder, never sent) and the server's Steam ID,
	// so each server gets a different value that is useless on any other. No server ID, no token. The host itself
	// has nothing to report.
	void Identify( SuperuserHost host )
	{
		if ( !Networking.IsActive || Networking.IsHost ) return;
		_identified = true;
		var server = Connection.Host;
		var serverId = server is null ? "" : server.SteamId.ToString();
		if ( serverId == "" || serverId == "0" ) return;
		var secret = ClientToken();
		if ( secret != "" ) host.Identify( SuperuserNetworkHash.Hash( secret, "server|" + serverId ) );
	}

	static string ClientToken()
	{
		try
		{
			var saved = FileSystem.Data.FileExists( TokenPath ) ? (FileSystem.Data.ReadAllText( TokenPath ) ?? "").Trim() : "";
			if ( SuperuserNetworkHash.IsHex( saved ) ) return saved;
			var token = SuperuserNetworkHash.NewRandom();
			FileSystem.Data.CreateDirectory( "superuser" );
			FileSystem.Data.WriteAllText( TokenPath, token );
			return token;
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser: the client token couldn't be read or made: " + e.Message );
			return "";
		}
	}

	// Each line as its own system line in the chat box
	static void Show( string text )
	{
		var lines = text.Split( '\n' );
		for ( var i = 0; i < lines.Length && i < MaximumLines; i++ )
			if ( lines[i] != "" ) Sandbox.Platform.Chat.AddText( lines[i] );
	}
}

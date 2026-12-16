/// <summary>
/// The message of the day on the network: one object the host spawns while the module runs. <see cref="Document"/>
/// (synced from the host) is the message every machine shows; <see cref="Mode"/> says when it shows by itself (every
/// join, when it changed, or only when asked). Staff save the editor's message with <see cref="AskSave"/>; the host
/// checks the caller's permission, the rate and every value, keeps it (module file motd.document) and answers only them.
/// The host shows it to a player or everyone with <see cref="SendShow"/>.
/// </summary>
public sealed class SuperuserMotdNet : Component
{
	public const string DocumentFile = "motd.document";
	public const string ServerFile = "motd.server";
	const float SaveSeconds = 2f;
	const float ReadyAfter = 1f;
	const int MostSavers = 64;

	Dictionary<string, float> _savedAt = new Dictionary<string, float>();
	bool _loaded;
	bool _halted;
	bool _shownThisSession;
	float _documentSince = -1f;

	/// <summary>The message (JSON, <see cref="SuperuserMotdDocument.Write"/>); only the host writes it.</summary>
	[Sync( SyncFlags.FromHost )] public string Document { get; set; } = "";

	/// <summary>join, changed or command (<see cref="SuperuserMotdModule.ShowSetting"/>).</summary>
	[Sync( SyncFlags.FromHost )] public string Mode { get; set; } = "";

	/// <summary>This server's own id (made once and kept in the module's files): each player's machine remembers the message it saw per server.</summary>
	[Sync( SyncFlags.FromHost )] public string Server { get; set; } = "";

	/// <summary>Seconds after joining before it shows by itself.</summary>
	[Sync( SyncFlags.FromHost )] public float Delay { get; set; } = 2f;

	/// <summary>blocks, url or html.</summary>
	[Sync( SyncFlags.FromHost )] public string Source { get; set; } = "blocks";

	/// <summary>https address when <see cref="Source"/> is url.</summary>
	[Sync( SyncFlags.FromHost )] public string Page { get; set; } = "";

	/// <summary>HTML when <see cref="Source"/> is html. Placeholders are filled on each player's machine.</summary>
	[Sync( SyncFlags.FromHost )] public string Html { get; set; } = "";

	/// <summary>The answer to this staff member's last save: ok, and the words (for the editor).</summary>
	public bool AnswerOk { get; private set; }
	public string AnswerText { get; private set; } = "";
	public int Answers { get; private set; }

	protected override void OnUpdate()
	{
		if ( _halted ) return;
		if ( SuperuserHost.IsHostMachine() && Superuser.IsReady() && !_loaded ) Load();
		var local = Connection.Local;
		if ( local is null || local.IsDedicatedServer ) return;
		ShowByItself();
	}

	protected override void OnDestroy()
	{
		Halt();
	}

	public void Halt()
	{
		_halted = true;
		SuperuserMotdScreen.CloseIn( Scene );
	}

	void Load()
	{
		_loaded = true;
		var document = SuperuserMotdDocument.Starter();
		try
		{
			var text = Superuser.ModuleRead( DocumentFile );
			if ( text is not null ) document = SuperuserMotdDocument.Read( text );
		}
		catch ( Exception e )
		{
			Log.Warning( "MOTD: couldn't read the saved message, showing the starter one: " + e.Message );
		}

		Document = document.Write();
		try
		{
			Html = Superuser.ModuleRead( SuperuserMotdModule.HtmlFile ) ?? "";
		}
		catch ( Exception e )
		{
			Log.Warning( "MOTD: couldn't read the HTML page: " + e.Message );
			Html = "";
		}

		Server = ServerId();
		ReadSettings();
	}

	// The server's id: read from its file, or made and kept the first time
	static string ServerId()
	{
		try
		{
			var text = Superuser.ModuleRead( ServerFile );
			if ( text is not null )
			{
				var id = SuperuserJson.Text( SuperuserJson.Parse( text ), "id", 64, "motd server" );
				if ( id != "" ) return id;
			}
		}
		catch ( Exception e )
		{
			Log.Warning( "MOTD: couldn't read this server's id, making a new one: " + e.Message );
		}

		var made = Guid.NewGuid().ToString( "N" );
		var json = new JsonObject();
		json["id"] = JsonValue.Create( made );
		var problem = Superuser.ModuleWrite( ServerFile, json.ToJsonString() );
		if ( problem is not null ) Log.Warning( "MOTD: couldn't keep this server's id: " + problem );
		return made;
	}

	/// <summary>The settings again (at load and when one changed).</summary>
	public void ReadSettings()
	{
		Mode = Superuser.SettingValue( SuperuserMotdModule.ShowSetting );
		Delay = (float)Superuser.SettingNumber( SuperuserMotdModule.DelaySetting );
		Source = Superuser.SettingValue( SuperuserMotdModule.SourceSetting );
		Page = Superuser.SettingValue( SuperuserMotdModule.UrlSetting );
	}

	// On a player's machine: once the message is here (and the delay passed), it shows as the mode says
	void ShowByItself()
	{
		var document = Document ?? "";
		if ( Mode == "" || (Server ?? "") == "" || _shownThisSession ) return;
		if ( (Source ?? "") == "url" && (Page ?? "") == "" ) return;
		if ( (Source ?? "") == "html" && (Html ?? "") == "" ) return;
		if ( (Source ?? "") != "url" && (Source ?? "") != "html" && document == "" ) return;
		if ( _documentSince < 0f ) _documentSince = RealTime.Now;
		if ( RealTime.Now - _documentSince < Math.Max( ReadyAfter, Delay ) ) return;
		_shownThisSession = true;
		if ( Mode == "command" ) return;
		// Per server: having seen one server's message says nothing about another's, even when both say the same
		var seenKey = "motd/seen/" + Server;
		var hash = (Source ?? "") == "url" ? (Page ?? "") : (Source ?? "") == "html" ? (Html ?? "") : document.Md5();
		if ( Mode == "changed" && SuperuserUiMemory.Get( seenKey, "" ) == hash ) return;
		SuperuserUiMemory.Set( seenKey, hash );
		Open();
	}

	/// <summary>Shows the message on this machine now.</summary>
	public void Open()
	{
		if ( (Source ?? "") == "url" )
		{
			SuperuserMotdScreen.OpenUrl( Scene, Page ?? "" );
			return;
		}

		if ( (Source ?? "") == "html" )
		{
			SuperuserMotdScreen.OpenHtml( Scene, Html ?? "" );
			return;
		}

		var text = Document ?? "";
		if ( text == "" ) return;
		try
		{
			SuperuserMotdScreen.OpenIn( Scene, SuperuserMotdDocument.Read( text ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "MOTD: couldn't show the message: " + e.Message );
		}
	}

	// ---- Staff to the host

	/// <summary>Saves the HTML page used when Source is html.</summary>
	[Rpc.Host]
	public void AskSaveHtml( string html )
	{
		var caller = Rpc.Caller ?? Connection.Local;
		if ( caller is null || !SuperuserHost.IsHostMachine() ) return;
		html = html ?? "";
		if ( !Superuser.Has( caller, SuperuserMotdModule.EditPermission ) )
		{
			Answer( caller, false, "You may not change the message of the day." );
			return;
		}

		if ( html.Length > 24000 )
		{
			Answer( caller, false, "The HTML is too long." );
			return;
		}

		var problem = Superuser.ModuleWrite( SuperuserMotdModule.HtmlFile, html );
		if ( problem is not null )
		{
			Answer( caller, false, "Not saved: " + problem );
			return;
		}

		Html = html;
		Answer( caller, true, "Saved the HTML page." );
	}

	/// <summary>Saves the editor's message (<see cref="SuperuserMotdDocument.Write"/> as text).</summary>
	[Rpc.Host]
	public void AskSave( string json )
	{
		var caller = Rpc.Caller ?? Connection.Local;
		if ( caller is null || !SuperuserHost.IsHostMachine() ) return;
		var key = caller.Id.ToString();
		if ( _savedAt.ContainsKey( key ) && RealTime.Now - _savedAt[key] < SaveSeconds )
		{
			Answer( caller, false, "Saving too fast: wait a moment." );
			return;
		}

		if ( _savedAt.Count >= MostSavers ) _savedAt.Clear();
		_savedAt[key] = RealTime.Now;
		Answer( caller, Save( caller, json ), _problem );
	}

	string _problem = "";

	bool Save( Connection caller, string json )
	{
		_problem = "";
		if ( !Superuser.Has( caller, SuperuserMotdModule.EditPermission ) ) _problem = "You may not change the message of the day.";
		else if ( (json ?? "").Length > SuperuserMotdDocument.MostSize ) _problem = "The message is too long.";
		if ( _problem != "" ) return false;
		try
		{
			var text = SuperuserMotdDocument.Read( json ).Write();
			var problem = Superuser.ModuleWrite( DocumentFile, text );
			if ( problem is not null )
			{
				_problem = "Not saved: " + problem;
				return false;
			}

			Document = text;
			_problem = "Saved. Players see it the next time it shows.";
			Log.Info( $"MOTD: {caller.DisplayName} ({caller.SteamId}) saved the message of the day." );
			return true;
		}
		catch ( Exception e )
		{
			_problem = e.Message;
			return false;
		}
	}

	void Answer( Connection to, bool ok, string text )
	{
		using ( Rpc.FilterInclude( to ) ) Answered( ok, text );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Answered( bool ok, string text )
	{
		if ( Rpc.Caller is not null && !Rpc.Caller.IsHost ) return;
		AnswerOk = ok;
		AnswerText = text ?? "";
		Answers++;
	}

	// ---- The host to players

	/// <summary>Shows the message on <paramref name="to"/>'s machine (null: everyone's).</summary>
	public void SendShow( Connection to )
	{
		if ( to is null )
		{
			Shown();
			return;
		}

		using ( Rpc.FilterInclude( to ) ) Shown();
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Shown()
	{
		if ( Rpc.Caller is not null && !Rpc.Caller.IsHost ) return;
		var local = Connection.Local;
		if ( local is not null && local.IsDedicatedServer ) return;
		Open();
	}

	/// <summary>The object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserMotdNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserMotdNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static SuperuserMotdNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser MOTD";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserMotdNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}
}

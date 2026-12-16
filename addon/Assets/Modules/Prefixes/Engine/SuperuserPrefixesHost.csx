/// <summary>
/// The host's side of Prefixes: the server's prefixes and who wears which (<see cref="SuperuserPrefixesBook"/>, saved in
/// the module files prefixes.catalog and prefixes.history), the display every machine draws (worked out again when a
/// prefix or assignment changes, a player joins or leaves, a setting changes, or a player's ranks change: those are
/// read again once a second), and the Prefixes page's state for the staff who asked (sent again on every change).
/// Every change is a command (/prefix …: permission, rank, journal, audit, Undo, see <see cref="SuperuserPrefixesCommands"/>);
/// the editor's save is checked here first and handed to /prefix save under a one-time token.
/// </summary>
public sealed class SuperuserPrefixesHost
{
	public const string CatalogFile = "prefixes.catalog";
	public const string HistoryFile = "prefixes.history";
	const float PollSeconds = 1f;
	const int MostWatchers = 32;
	const int MostStaged = 16;
	const float StagedSeconds = 30f;
	const int MostSaveLength = 16384;
	const int MostDisplayLength = 200000;
	const int MostOnline = 256;
	const int MostRunLength = 256;
	const float WatchSeconds = 60f;
	const int MostAnswerLength = 4096;
	const string Where = "command answer";

	/// <summary>The catalog file's most characters: under a module file's 512 KB.</summary>
	public const int MostCatalogLength = 500000;

	SuperuserPrefixesBook _book = SuperuserPrefixesBook.Starter();
	SuperuserPrefixesSettings _settings = new SuperuserPrefixesSettings();
	SuperuserRateLimiter _limits = new SuperuserRateLimiter( 8, 2 );
	Dictionary<string, string> _worn = new Dictionary<string, string>();
	List<Guid> _watchers = new List<Guid>();
	Dictionary<Guid, int> _watchPage = new Dictionary<Guid, int>();
	Dictionary<Guid, float> _watchAt = new Dictionary<Guid, float>();
	Dictionary<string, SuperuserPrefix> _staged = new Dictionary<string, SuperuserPrefix>();
	Dictionary<string, string> _stagedBy = new Dictionary<string, string>();
	Dictionary<string, float> _stagedAt = new Dictionary<string, float>();
	bool _dirty = true;
	bool _locked;
	bool _trimmedLogged;
	float _polledAt = -100f;

	/// <summary>Why prefixes can't be changed now (the saved file couldn't be read), or "".</summary>
	public string Problem { get; private set; } = "";

	public SuperuserPrefixesBook Book => _book;


	/// <summary>Reads the saved prefixes (the starter ones when there are none yet) and their history, and the settings.</summary>
	public void Load()
	{
		try
		{
			var text = Superuser.ModuleRead( CatalogFile );
			if ( text is not null ) _book = new SuperuserPrefixesBook( SuperuserPrefixesFormat.ReadCatalog( text ) );
		}
		catch ( Exception e )
		{
			// Keep the file as it is: a change now would write over prefixes that only couldn't be read
			_locked = true;
			Problem = "The saved prefixes couldn't be read (" + e.Message + "); nothing can be changed until the file is fixed.";
			Log.Warning( "Superuser prefixes: " + Problem );
		}

		try
		{
			var history = Superuser.ModuleRead( HistoryFile );
			if ( history is not null ) _book.ReadHistory( history );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser prefixes: the undo history couldn't be read, older changes can't be undone: " + e.Message );
		}

		ReadSettings();
	}

	/// <summary>Takes the module's settings again (at load and when one changed).</summary>
	public void ReadSettings()
	{
		_settings.BodyTag = Superuser.SettingBool( SuperuserPrefixesModule.BodyTagSetting );
		_settings.Distance = (long)Math.Clamp( Superuser.SettingNumber( SuperuserPrefixesModule.DistanceSetting ),
			SuperuserPrefixesSettings.LeastDistance, SuperuserPrefixesSettings.MostDistance );
		_settings.Scoreboard = Superuser.SettingBool( SuperuserPrefixesModule.ScoreboardSetting );
		_settings.Nameplates = Superuser.SettingBool( SuperuserPrefixesModule.NameplatesSetting );
		_settings.BodyTagAvatar = Superuser.SettingBool( SuperuserPrefixesModule.BodyTagAvatarSetting );
		_settings.BodyTagRole = Superuser.SettingBool( SuperuserPrefixesModule.BodyTagRoleSetting );
		_settings.BodyTagBuddy = Superuser.SettingBool( SuperuserPrefixesModule.BodyTagBuddySetting );
		_settings.BodyTagPrefix = Superuser.SettingBool( SuperuserPrefixesModule.BodyTagPrefixSetting );
		_settings.HideNameplates = Superuser.SettingBool( SuperuserPrefixesModule.HideNameplatesSetting );
		_dirty = true;
	}

	/// <summary>Something that changes what players wear happened: the display is worked out again this frame.</summary>
	public void Changed() => _dirty = true;

	/// <summary>Every frame on the host: once a second who wears what is read again (ranks change without telling); on a change the display goes out.</summary>
	public void Tick( SuperuserPrefixesNet net )
	{
		var now = RealTime.Now;
		if ( now - _polledAt >= PollSeconds )
		{
			_polledAt = now;
			if ( Poll() ) _dirty = true;
			Expire( now );
			Expired( now );
		}

		if ( !_dirty ) return;
		_dirty = false;
		Poll();
		Publish( net );
		Push( net );
	}

	// Who wears which prefix now; true when it differs from the last time
	bool Poll()
	{
		var worn = new Dictionary<string, string>();
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > MostOnline ) break;
			if ( connection.IsDedicatedServer ) continue;
			var steamId = connection.SteamId.ToString();
			if ( !SuperuserSteamId.IsValid( steamId ) ) continue;
			var id = Wears( connection, steamId );
			if ( id is not null ) worn[steamId] = id;
		}

		var same = worn.Count == _worn.Count;
		foreach ( var steamId in worn.Keys )
			if ( same && (!_worn.ContainsKey( steamId ) || _worn[steamId] != worn[steamId]) ) same = false;
		_worn = worn;
		return !same;
	}

	/// <summary>The prefix id a player wears: their own, else that of the first of their ranks that has one; null for none.</summary>
	public string Wears( Connection connection, string steamId )
	{
		var catalog = _book.Catalog;
		var own = catalog.UserPrefix( steamId );
		if ( own is not null ) return own;
		var ranks = Superuser.RanksOf( connection );
		if ( ranks is null ) return null;
		foreach ( var rank in ranks )
		{
			var id = catalog.GroupPrefix( rank );
			if ( id is not null ) return id;
		}

		return null;
	}

	void Publish( SuperuserPrefixesNet net )
	{
		var worn = new List<SuperuserPrefix>();
		var ids = new HashSet<string>();
		foreach ( var steamId in _worn.Keys )
		{
			var prefix = _book.Catalog.Find( _worn[steamId] );
			if ( prefix is not null && ids.Add( prefix.Id ) ) worn.Add( prefix );
		}

		var text = SuperuserPrefixesFormat.WriteDisplay( _settings, worn, _worn );
		if ( text.Length > MostDisplayLength ) text = Trimmed( worn );
		if ( net.Display != text ) net.Display = text;
	}

	// Too much effect code is worn at once for one synced value: the effects go, the tags stay
	string Trimmed( List<SuperuserPrefix> worn )
	{
		if ( !_trimmedLogged ) Log.Warning( "Superuser prefixes: the prefixes worn now hold too much effect code to send; they show without effects." );
		_trimmedLogged = true;
		var plain = new List<SuperuserPrefix>();
		foreach ( var prefix in worn )
			plain.Add( new SuperuserPrefix( prefix.Id, prefix.Name, prefix.Tag, prefix.Template, null, null, prefix.Palette.Hex() ) );
		return SuperuserPrefixesFormat.WriteDisplay( _settings, plain, _worn );
	}

	// ---- Changes (from SuperuserPrefixesCommands)

	/// <summary>Why nothing may change now, or null.</summary>
	public string Refusal() => _locked ? Problem : null;

	/// <summary>
	/// A rank that wears prefix <paramref name="id"/> (or one of <paramref name="more"/>, ranks a restore would give it
	/// to) that <paramref name="caller"/> doesn't rank above, so they may not change it or hand it out; null when there is
	/// none. Never one for the console and owners; ranks the server no longer has don't count.
	/// </summary>
	public string HigherWearer( Connection caller, string id, List<string> more )
	{
		if ( caller is null || id is null ) return null;
		var groups = _book.Catalog.Groups();
		foreach ( var rank in groups.Keys )
			if ( groups[rank] == id && Above( caller, rank ) ) return rank;
		if ( more is null ) return null;
		for ( var i = 0; i < more.Count && i < SuperuserPrefixCatalog.MaximumGroupAssignments; i++ )
			if ( Above( caller, more[i] ) ) return more[i];
		return null;
	}

	static bool Above( Connection caller, string rank ) => Superuser.IsRank( rank ) && !Superuser.RankBelow( caller, rank );

	/// <summary>Text a client sent, cut to an id's length before it is echoed back.</summary>
	public static string Bounded( string text )
	{
		text = text ?? "";
		return text.Length <= SuperuserPrefix.MaximumIdLength ? text : text.Substring( 0, SuperuserPrefix.MaximumIdLength ) + "…";
	}

	/// <summary>
	/// Saves the catalog (and the history when <paramref name="history"/>), journaled with A/B copies. On a failure the
	/// book goes back to <paramref name="catalogBefore"/> / <paramref name="historyBefore"/> and the reason comes back.
	/// </summary>
	public string Persist( bool history, string catalogBefore, string historyBefore )
	{
		var problem = history ? Superuser.ModuleWrite( HistoryFile, _book.WriteHistory() ) : null;
		if ( problem is null ) problem = Superuser.ModuleWrite( CatalogFile, SuperuserPrefixesFormat.WriteCatalog( _book.Catalog ) );
		if ( problem is null )
		{
			_dirty = true;
			Superuser.MenuChanged( SuperuserPrefixesModule.PlayerList );
			return null;
		}

		Revert( catalogBefore, historyBefore );
		return problem;
	}

	/// <summary>Puts the book back as it was before a change that failed.</summary>
	public void Revert( string catalogBefore, string historyBefore )
	{
		var book = new SuperuserPrefixesBook( SuperuserPrefixesFormat.ReadCatalog( catalogBefore ) );
		book.ReadHistory( historyBefore );
		_book = book;
	}

	// ---- The editor's save: checked here, then run as /prefix save <id> <token> as the staff member

	public void AskSave( SuperuserPrefixesNet net, Connection caller, string json, bool isNew )
	{
		if ( !Allowed( net, caller ) ) return;
		if ( !Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission ) )
		{
			net.SendAnswer( caller, false, "You can't edit prefixes: you need prefixes.manage.", "" );
			return;
		}

		var problem = json is null || json.Length > MostSaveLength ? "The prefix is too large to save." : null;
		SuperuserPrefix prefix = null;
		if ( problem is null )
		{
			try
			{
				prefix = SuperuserPrefixesFormat.PrefixFromText( json );
				problem = Mistake( "tag", prefix.TagStyle ) ?? Mistake( "name", prefix.NameStyle )
					?? (isNew && _book.Catalog.Find( prefix.Id ) is not null ? $"there is already a prefix called '{prefix.Id}'; pick it in the list to edit it." : null);
			}
			catch ( Exception e )
			{
				problem = e.Message;
			}
		}

		if ( problem is not null )
		{
			net.SendAnswer( caller, false, "Not saved: " + problem, "" );
			return;
		}

		Stage( net, caller, prefix );
	}

	static string Mistake( string part, SuperuserPrefixStyle style )
	{
		var problem = style.Problem();
		return problem is null ? null : $"the {part} effect has a mistake ({problem}).";
	}

	void Stage( SuperuserPrefixesNet net, Connection caller, SuperuserPrefix prefix )
	{
		if ( _staged.Count >= MostStaged ) Expire( float.MaxValue );
		var token = Guid.NewGuid().ToString().Substring( 0, 8 );
		_staged[token] = prefix;
		_stagedBy[token] = caller.SteamId.ToString();
		_stagedAt[token] = RealTime.Now;
		RunFor( net, caller, $"prefix save {prefix.Id} {token}", "Not saved: the save was refused." );
		Forget( token );
	}

	// Runs a /prefix line as the staff member and answers them with the command's own words (also a refusal before the
	// module ran) and Undo
	void RunFor( SuperuserPrefixesNet net, Connection caller, string line, string failed )
	{
		var ok = false;
		var text = failed;
		var undo = "";
		try
		{
			var answer = SuperuserJson.Parse( Superuser.RunAnswer( caller, line ) );
			ok = SuperuserJson.Text( answer, "outcome", 32, Where ) == "success";
			text = SuperuserJson.Text( answer, "text", MostAnswerLength, Where );
			undo = answer["undo"] is null ? "" : SuperuserJson.Text( answer, "undo", MostRunLength * 2, Where );
		}
		catch ( Exception e )
		{
			text = failed + " " + e.Message;
		}

		// One Undo line is offered (a prefix command gives one)
		var newline = undo.IndexOf( '\n' );
		if ( newline >= 0 ) undo = undo.Substring( 0, newline );
		net.SendAnswer( caller, ok, text, ok ? undo : "" );
	}

	/// <summary>/prefix save: the prefix staged under <paramref name="token"/> by this caller, or null (taken once).</summary>
	public SuperuserPrefix TakeStaged( string token, string callerId )
	{
		if ( token is null || !_staged.ContainsKey( token ) || _stagedBy[token] != callerId ) return null;
		var prefix = _staged[token];
		_staged.Remove( token );
		return prefix;
	}

	void Expire( float now )
	{
		var old = new List<string>();
		foreach ( var token in _stagedAt.Keys )
			if ( now - _stagedAt[token] > StagedSeconds ) old.Add( token );
		foreach ( var token in old ) Forget( token );
	}

	void Forget( string token )
	{
		_staged.Remove( token );
		_stagedBy.Remove( token );
		_stagedAt.Remove( token );
	}

	/// <summary>The page's Delete: run as /prefix delete as the staff member, answered with the Undo.</summary>
	public void AskDelete( SuperuserPrefixesNet net, Connection caller, string id )
	{
		if ( !Allowed( net, caller ) ) return;
		id = (id ?? "").Trim();
		var refusal = !Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission ) ? "You can't delete prefixes: you need prefixes.manage."
			: _book.Catalog.Find( id ) is null ? $"There is no prefix called '{Bounded( id )}'."
			: Refusal();
		if ( refusal is not null )
		{
			net.SendAnswer( caller, false, refusal, "" );
			return;
		}

		RunFor( net, caller, "prefix delete " + id, "The prefix couldn't be deleted." );
	}

	/// <summary>
	/// The page's Undo buttons and its Ranks and Players tabs: a /prefix restore, set or clear line run as the staff
	/// member (every check of the command applies), answered with its words and Undo.
	/// </summary>
	public void AskRun( SuperuserPrefixesNet net, Connection caller, string line )
	{
		if ( !Allowed( net, caller ) ) return;
		line = line ?? "";
		var known = line.StartsWith( "prefix restore " ) || line.StartsWith( "prefix set " ) || line.StartsWith( "prefix clear " );
		if ( !known || line.Length > MostRunLength || line.Contains( "\n" ) )
		{
			net.SendAnswer( caller, false, "The page can only undo or assign prefixes.", "" );
			return;
		}

		RunFor( net, caller, line, "That wasn't done." );
	}

	// ---- The Prefixes page's state, for staff who asked

	public void AskState( SuperuserPrefixesNet net, Connection caller, int page )
	{
		if ( !Allowed( net, caller ) ) return;
		if ( !IsStaff( caller ) )
		{
			net.SendAnswer( caller, false, "You can't see the prefixes page: you need prefixes.assign or prefixes.manage.", "" );
			return;
		}

		Watching( caller.Id );
		_watchPage[caller.Id] = Math.Clamp( page, 0, SuperuserPrefixCatalog.MaximumPrefixes );
		net.SendState( caller, SuperuserPrefixesState.Write( this, caller, _watchPage[caller.Id] ) );
	}

	/// <summary>The page is still on this staff member's screen (<paramref name="on"/>, every few seconds), or it left it.</summary>
	public void Watch( SuperuserPrefixesNet net, Connection caller, bool on )
	{
		if ( !Allowed( net, caller ) ) return;
		if ( !on ) Unwatch( caller.Id );
		else if ( _watchPage.ContainsKey( caller.Id ) ) _watchAt[caller.Id] = RealTime.Now;
		else if ( IsStaff( caller ) )
		{
			// Dropped meanwhile (the watcher limit, a stall): watching again, with the state it missed
			Watching( caller.Id );
			_watchPage[caller.Id] = 0;
			net.SendState( caller, SuperuserPrefixesState.Write( this, caller, 0 ) );
		}
	}

	void Watching( Guid id )
	{
		if ( !_watchers.Contains( id ) )
		{
			if ( _watchers.Count >= MostWatchers ) Unwatch( _watchers[0] );
			_watchers.Add( id );
		}

		_watchAt[id] = RealTime.Now;
	}

	void Unwatch( Guid id )
	{
		_watchers.Remove( id );
		_watchPage.Remove( id );
		_watchAt.Remove( id );
	}

	// Staff whose page stopped saying it is on screen (closed without a word, a lost connection)
	void Expired( float now )
	{
		for ( var i = _watchers.Count - 1; i >= 0; i-- )
			if ( now - _watchAt[_watchers[i]] > WatchSeconds ) Unwatch( _watchers[i] );
	}

	// Every watcher still online and still staff gets the state again
	void Push( SuperuserPrefixesNet net )
	{
		for ( var i = _watchers.Count - 1; i >= 0; i-- )
		{
			var connection = Connection.Find( _watchers[i] );
			if ( connection is null || !IsStaff( connection ) )
			{
				Unwatch( _watchers[i] );
				continue;
			}

			net.SendState( connection, SuperuserPrefixesState.Write( this, connection, _watchPage[_watchers[i]] ) );
		}
	}

	static bool IsStaff( Connection caller ) =>
		Superuser.Has( caller, SuperuserPrefixesModule.AssignPermission ) || Superuser.Has( caller, SuperuserPrefixesModule.ManagePermission );

	bool Allowed( SuperuserPrefixesNet net, Connection caller )
	{
		if ( caller is null ) return false;
		return _limits.Allow( caller.Id.ToString(), RealTime.Now, 1 );
	}

	/// <summary>A player left: their request budget goes.</summary>
	public void Left( Connection player )
	{
		if ( player is not null )
		{
			_limits.Forget( player.Id.ToString() );
			Unwatch( player.Id );
		}

		_dirty = true;
	}
}

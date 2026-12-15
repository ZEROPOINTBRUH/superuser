/// <summary>
/// CAnticheat's settings, declared with Superuser's settings (group "canticheat" for the whole, "canticheat.&lt;check&gt;"
/// for each check) with the presets Off (CAnticheat off), Lenient, Standard and Strict, and their values now, read
/// again whenever one changes so events never look a setting up by name.
/// </summary>
public sealed class CAnticheatSettings
{
	public const string Module = "canticheat";
	const string Actions = "log,block,kick,ban";
	const int MostDeclared = 512;

	List<string> _keys = new List<string>();
	List<string> _owners = new List<string>();
	List<string> _names = new List<string>();
	List<string> _kinds = new List<string>();
	List<bool> _advanced = new List<bool>();
	Dictionary<string, bool> _checkOn = new Dictionary<string, bool>();
	Dictionary<string, string> _checkAction = new Dictionary<string, string>();
	Dictionary<string, double> _checkStrikes = new Dictionary<string, double>();
	Dictionary<string, HashSet<string>> _checkGroups = new Dictionary<string, HashSet<string>>();
	Dictionary<string, HashSet<string>> _checkPlayers = new Dictionary<string, HashSet<string>>();

	public bool On { get; private set; }
	public bool DryRun { get; private set; }
	public bool Silent { get; private set; }
	public string Action { get; private set; } = "log";
	public double BanMinutes { get; private set; }
	public double KickAt { get; private set; }
	public double BanAt { get; private set; }
	public double Decay { get; private set; }
	public bool Alerts { get; private set; }
	public double AlertSeconds { get; private set; }
	public double Cooldown { get; private set; }
	public bool Screenshot { get; private set; }
	public double ScreenshotSeconds { get; private set; }
	public bool HeldFloor { get; private set; }
	public HashSet<string> ExemptGroups { get; private set; } = new HashSet<string>();
	public HashSet<string> ExemptPlayers { get; private set; } = new HashSet<string>();
	public HashSet<string> ExemptWeapons { get; private set; } = new HashSet<string>();
	public HashSet<string> JudgedWeapons { get; private set; } = new HashSet<string>();
	public HashSet<string> AllowedComponents { get; private set; } = new HashSet<string>();

	/// <summary>Sandbox's own guns: the weapons statistical checks judge out of the box (addon guns may aim, home or skip spread on purpose).</summary>
	public const string StockWeapons = "colt1911,crowbar,fists,m4a1,mp5,revolver,shotgun,sniper,usp";

	/// <summary>The settings of CAnticheat as a whole.</summary>
	public void DeclareOverall()
	{
		Overall( "on", "bool", "true", 0, 0, "", "CAnticheat on", "Master switch; disables all checks when off.", false );
		Superuser.SettingPreset( "off", "canticheat.on", "false" );
		foreach ( var preset in new List<string> { "lenient", "standard", "strict" } ) Superuser.SettingPreset( preset, "canticheat.on", "true" );
		Overall( "dryrun", "bool", "false", 0, 0, "", "Dry run", "Flags are recorded and staff alerted, but nothing is done to anyone and no strikes are added.", false );
		Overall( "silent", "bool", "false", 0, 0, "", "Silent", "Players aren't told why: no notices, and kicks and bans only say the server removed them.", false );
		Overall( "action", "choice", "log", 0, 0, Actions, "Default action", "What a flag does when its check has no action of its own.", false );
		Overall( "ban.minutes", "integer", "1440", 0, 525600, "", "Ban length (minutes, 0 forever)", "How long a ban by CAnticheat lasts.", false );
		Overall( "strikes.kick", "integer", "5", 0, 100, "", "Strikes to kick (0 off)", "A player who reaches this many strikes is kicked. Only flags whose action is block or stronger add strikes or are raised.", false );
		Presets( "canticheat.strikes.kick", "8", "5", "3" );
		Overall( "strikes.ban", "integer", "0", 0, 100, "", "Strikes to ban (0 off)", "A player who reaches this many strikes is banned.", false );
		Presets( "canticheat.strikes.ban", "0", "0", "8" );
		Overall( "strikes.decay", "number", "10", 0, 1440, "", "Minutes for a strike to wear off", "Strikes fade by one in this time (0: they never fade).", false );
		Presets( "canticheat.strikes.decay", "5", "10", "30" );
		Overall( "alerts", "bool", "true", 0, 0, "", "Alert staff", "Staff with canticheat.alerts get a chat line for each flag.", false );
		Overall( "alerts.seconds", "integer", "30", 0, 600, "", "Seconds between alerts (per player and check)", "Repeated flags of one player by one check are alerted once in this time.", true );
		Overall( "cooldown", "integer", "10", 1, 300, "", "Seconds between flags (per player and check)", "A check flags the same player at most once in this time; what it blocks stays blocked.", true );
		Overall( "screenshot", "bool", "true", 0, 0, "", "Screenshot on flag", "Ask the flagged player's machine for a screenshot when a flag is raised (off in dry run; rate limited).", false );
		Presets( "canticheat.screenshot", "false", "true", "true" );
		Overall( "screenshot.seconds", "integer", "60", 15, 600, "", "Seconds between flag screenshots (per player)", "CAnticheat asks the same player for a screenshot at most once in this time.", true );
		Presets( "canticheat.screenshot.seconds", "120", "60", "30" );
		Overall( "exempt.groups", "list", "", 0, 0, "", "Exempt ranks", "Rank ids no check looks at (comma separated).", false );
		Overall( "exempt.players", "list", "", 0, 0, "", "Exempt players", "Steam IDs no check looks at (comma separated).", false );
		Overall( "weapons.exempt", "list", "", 0, 0, "", "Exempt weapons", "Weapons no shot check looks at: the name of the weapon's prefab file (mp5 for weapons/mp5/mp5.prefab) or of its object.", false );
		Overall( "weapons.judged", "list", StockWeapons, 0, 0, "", "Weapons statistics judge", "Statistical shot checks (spread, aim) judge only these weapons; any other gun may aim, home or skip spread by design.", true );
		Overall( "components.allowed", "list", "", 0, 0, "", "Allowed components",
			"Component types (class names, e.g. HighlightOutline) the spawn guard and visual tampering never remove from what players bring in. What the game, installed addons and modules add on the server is never touched, whatever this says.", false );
		Overall( "heldfloor", "bool", "true", 0, 0, "", "Held props aren't floors", "A prop a player holds with the physgun is let go while it is under their own feet, so nobody climbs on what they hold.", false );
	}

	void Overall( string name, string kind, string value, double min, double max, string choices, string title, string description, bool advanced )
	{
		Superuser.Setting( "canticheat." + name, kind, value, min, max, choices, "General", "", title, description, advanced );
	}

	/// <summary>The settings every check has: on, action, strikes per flag and its own exemptions.</summary>
	public void DeclareCommon( CAnticheatCheck check )
	{
		var id = check.Id();
		var prefix = "canticheat." + id;
		var group = check.Title();
		var on = check.StartsOn() ? "true" : "false";
		Superuser.Setting( prefix + ".on", "bool", on, 0, 0, "", group, "", "On", "Enable " + group + " detection.", false );
		Superuser.Setting( prefix + ".action", "choice", check.DefaultAction(), 0, 0, "default," + check.Actions(), group, "", "Action", "Action on flag; default uses CAnticheat's default action.", false );
		Superuser.Setting( prefix + ".strikes", "number", "1", 0, 10, "", group, "", "Strikes per flag", "Strikes added per flag toward kick and ban thresholds.", true );
		Superuser.Setting( prefix + ".exempt.groups", "list", "", 0, 0, "", group, "", "Exempt ranks", "Rank IDs excluded from this check.", false );
		Superuser.Setting( prefix + ".exempt.players", "list", "", 0, 0, "", group, "", "Exempt players", "Steam IDs excluded from this check.", false );
	}

	/// <summary>One of a check's own settings (<see cref="CAnticheatCheck.Setting"/>).</summary>
	public void Declare( CAnticheatCheck check, string name, string kind, string title, string description, double min, double max, string lenient, string standard, string strict, bool advanced )
	{
		if ( _keys.Count >= MostDeclared ) throw new Exception( $"CAnticheat checks may declare at most {MostDeclared} settings." );
		var key = "canticheat." + check.Id() + "." + name;
		Superuser.Setting( key, kind, standard, min, max, "", check.Title(), "", title, description, advanced );
		if ( kind != "list" ) Presets( key, lenient, standard, strict );
		_keys.Add( key );
		_owners.Add( check.Id() );
		_names.Add( name );
		_kinds.Add( kind );
		_advanced.Add( advanced );
	}

	static void Presets( string key, string lenient, string standard, string strict )
	{
		Superuser.SettingPreset( "lenient", key, lenient );
		Superuser.SettingPreset( "standard", key, standard );
		Superuser.SettingPreset( "strict", key, strict );
	}

	/// <summary>Reads every value again (at start and after any CAnticheat setting changed).</summary>
	public void Read( List<CAnticheatCheck> checks )
	{
		ReadOverall();
		var byId = new Dictionary<string, CAnticheatCheck>();
		for ( int i = 0; i < checks.Count && i < MostDeclared; i++ )
		{
			var check = checks[i];
			byId[check.Id()] = check;
			ReadCommon( check );
		}

		ReadCustom( byId );
	}

	void ReadOverall()
	{
		On = Superuser.SettingBool( "canticheat.on" );
		DryRun = Superuser.SettingBool( "canticheat.dryrun" );
		Silent = Superuser.SettingBool( "canticheat.silent" );
		Action = Superuser.SettingValue( "canticheat.action" );
		BanMinutes = Superuser.SettingNumber( "canticheat.ban.minutes" );
		KickAt = Superuser.SettingNumber( "canticheat.strikes.kick" );
		BanAt = Superuser.SettingNumber( "canticheat.strikes.ban" );
		Decay = Superuser.SettingNumber( "canticheat.strikes.decay" );
		Alerts = Superuser.SettingBool( "canticheat.alerts" );
		AlertSeconds = Superuser.SettingNumber( "canticheat.alerts.seconds" );
		Cooldown = Superuser.SettingNumber( "canticheat.cooldown" );
		Screenshot = Superuser.SettingBool( "canticheat.screenshot" );
		ScreenshotSeconds = Superuser.SettingNumber( "canticheat.screenshot.seconds" );
		HeldFloor = Superuser.SettingBool( "canticheat.heldfloor" );
		ExemptGroups = Words( Superuser.SettingValue( "canticheat.exempt.groups" ) );
		ExemptPlayers = Words( Superuser.SettingValue( "canticheat.exempt.players" ) );
		ExemptWeapons = Words( Superuser.SettingValue( "canticheat.weapons.exempt" ).ToLowerInvariant() );
		JudgedWeapons = Words( Superuser.SettingValue( "canticheat.weapons.judged" ).ToLowerInvariant() );
		AllowedComponents = Words( Superuser.SettingValue( "canticheat.components.allowed" ).ToLowerInvariant() );
	}

	void ReadCommon( CAnticheatCheck check )
	{
		var id = check.Id();
		var group = "canticheat." + id;
		_checkOn[id] = Superuser.SettingBool( group + ".on" );
		_checkAction[id] = Superuser.SettingValue( group + ".action" );
		_checkStrikes[id] = Superuser.SettingNumber( group + ".strikes" );
		_checkGroups[id] = Words( Superuser.SettingValue( group + ".exempt.groups" ) );
		_checkPlayers[id] = Words( Superuser.SettingValue( group + ".exempt.players" ) );
	}

	void ReadCustom( Dictionary<string, CAnticheatCheck> byId )
	{
		for ( int i = 0; i < _keys.Count && i < MostDeclared; i++ )
		{
			if ( !byId.ContainsKey( _owners[i] ) ) continue;
			var check = byId[_owners[i]];
			if ( _kinds[i] == "list" ) check.StoreText( _names[i], Superuser.SettingValue( _keys[i] ) );
			else if ( _kinds[i] == "bool" ) check.StoreNumber( _names[i], Superuser.SettingBool( _keys[i] ) ? 1.0 : 0.0 );
			else check.StoreNumber( _names[i], Superuser.SettingNumber( _keys[i] ) );
		}
	}

	public bool CheckOn( string id ) => _checkOn.ContainsKey( id ) && _checkOn[id];

	/// <summary>The check's own action, or "" when it follows the default.</summary>
	public string CheckAction( string id ) => _checkAction.ContainsKey( id ) && _checkAction[id] != "default" ? _checkAction[id] : "";

	public double CheckStrikes( string id ) => _checkStrikes.ContainsKey( id ) ? _checkStrikes[id] : 1;

	/// <summary>Whether any player or rank is exempt from everything or from this check (else nobody is: no need to ask).</summary>
	public bool AnyExempt( string id )
	{
		if ( ExemptPlayers.Count > 0 || ExemptGroups.Count > 0 ) return true;
		return (_checkPlayers.ContainsKey( id ) && _checkPlayers[id].Count > 0) || (_checkGroups.ContainsKey( id ) && _checkGroups[id].Count > 0);
	}

	/// <summary>Whether a player (Steam ID, rank id) is exempt from everything or from this check.</summary>
	public bool Exempt( string id, string steamId, string rank )
	{
		if ( ExemptPlayers.Contains( steamId ) || ExemptGroups.Contains( rank ) ) return true;
		return (_checkPlayers.ContainsKey( id ) && _checkPlayers[id].Contains( steamId )) || (_checkGroups.ContainsKey( id ) && _checkGroups[id].Contains( rank ));
	}

	/// <summary>A check's own setting keys, basic or advanced, in declared order (for its window).</summary>
	public JsonArray Keys( string id, bool advanced )
	{
		var keys = new JsonArray();
		for ( int i = 0; i < _keys.Count; i++ )
			if ( _owners[i] == id && _advanced[i] == advanced ) keys.Add( JsonValue.Create( _keys[i] ) );
		return keys;
	}

	// Superuser keeps a list setting to 64 items in at most 128 comma-separated parts (empty ones included), so every
	// item it accepts is read
	const int MostParts = 128;
	const int MostWords = 64;

	static HashSet<string> Words( string text )
	{
		var words = new HashSet<string>();
		var parts = (text ?? "").Split( ',' );
		for ( int i = 0; i < parts.Length && i < MostParts && words.Count < MostWords; i++ )
		{
			var word = parts[i].Trim();
			if ( word != "" ) words.Add( word );
		}

		return words;
	}
}

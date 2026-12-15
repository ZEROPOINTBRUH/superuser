/// <summary>
/// Tells staff when a returning offender or a flagged account joins: a ban that
/// ended lately, active warning points, recent kicks, a staff link to a banned account, a ban-evasion score, or a
/// module's flag (<see cref="Superuser.JoinAlert"/>, e.g. CAnticheat's). What one frame finds about a player goes out
/// as one notice per permission; later finds (a score a few seconds on) follow as their own. Each line says which
/// permission sees it: history findings need admin.players.history, ban-evasion findings (staff links, the score)
/// admin.evasion.review; notices, /alerts and Home show each staff member only their lines. The alert stays for staff's Home and
/// /alerts while the player is online, until dismissed.
/// </summary>
public sealed class SuperuserJoinWatch
{
	public const int MaximumAlerts = 32;

	List<SuperuserJoinAlert> _alerts = new List<SuperuserJoinAlert>();
	// New lines per player not yet told to staff, as indexes into their alert (sent once a frame)
	Dictionary<string, List<int>> _untold = new Dictionary<string, List<int>>();
	// Per player, the permissions whose holders already heard about them (later lines say "more on")
	Dictionary<string, HashSet<string>> _told = new Dictionary<string, HashSet<string>>();

	/// <summary>Goes up whenever an alert is added, grows, is dismissed or goes (the player left).</summary>
	public int Version { get; private set; }

	/// <summary>The alerts of players online now, newest first (a copy).</summary>
	public List<SuperuserJoinAlert> Current() => _alerts.ToList();

	/// <summary>
	/// The alerts as <c>actor</c> may see them, newest first: only their permitted lines, alerts with none left out, and
	/// none about a vanished player they can't find (to them that player is offline).
	/// </summary>
	public List<SuperuserJoinAlert> Visible( SuperuserHostState state, string actor )
	{
		var allowed = new HashSet<string>();
		var asked = new HashSet<string>();
		var visible = new List<SuperuserJoinAlert>();
		var findsVanished = state.Vanish.MayFind( state, actor );
		foreach ( var alert in _alerts )
		{
			if ( !findsVanished && state.Vanish.IsVanished( alert.SteamId ) ) continue;
			for ( var i = 0; i < alert.Count; i++ )
			{
				var permission = alert.Permission( i );
				if ( asked.Add( permission ) && state.Has( actor, permission ) ) allowed.Add( permission );
			}

			var seen = alert.For( allowed );
			if ( seen is not null ) visible.Add( seen );
		}

		return visible;
	}

	/// <summary>A player joined: what their history and staff decisions say, when the setting is on.</summary>
	public void Joined( SuperuserHostState state, Connection connection, string steamId )
	{
		if ( !Enabled( state ) ) return;
		var now = SuperuserHostState.Now();
		var days = (int)state.Settings.Registry.Number( SuperuserCoreSettings.AlertsDays );
		foreach ( var line in SuperuserReturningOffender.Reasons( state.Data.Ledger, state.Data.Punishment.Warnings, steamId, now, days ) )
			Add( steamId, connection.DisplayName, line, SuperuserPermissions.History, true );
		var identity = state.Data.Identities.Find( steamId );
		if ( identity is not null )
			foreach ( var banned in identity.Links().Take( 3 ) )
				Add( steamId, connection.DisplayName, $"Linked by staff to {banned}, a banned account.", SuperuserPermissions.EvasionReview, true );
	}

	/// <summary>
	/// Something more about a player online now (a ban-evasion score, a module's flag), for holders of
	/// <c>permission</c>; <c>tell</c>: they hear it too (false when the caller told them already). Null when kept, else why not.
	/// </summary>
	public string Flag( SuperuserHostState state, string steamId, string line, string permission, bool tell )
	{
		if ( !Enabled( state ) ) return null;
		var connection = state.FindPlayer( steamId );
		if ( connection is null ) return $"{steamId} isn't online.";
		if ( string.IsNullOrWhiteSpace( line ) ) return "A join alert needs a line of text.";
		Add( steamId, connection.DisplayName, line, permission, tell );
		return null;
	}

	void Add( string steamId, string name, string line, string permission, bool tell )
	{
		var alert = Find( steamId );
		if ( alert is null )
		{
			alert = new SuperuserJoinAlert( steamId, name, SuperuserHostState.Now() );
			_alerts.Insert( 0, alert );
			if ( _alerts.Count > MaximumAlerts )
			{
				_untold.Remove( _alerts[MaximumAlerts].SteamId );
				_alerts.RemoveAt( MaximumAlerts );
			}
		}

		if ( !alert.Add( line, permission ) ) return;
		Version++;
		if ( !tell ) return;
		if ( !_untold.ContainsKey( steamId ) ) _untold[steamId] = new List<int>();
		_untold[steamId].Add( alert.Count - 1 );
	}

	/// <summary>Sends what this frame found: per player, one notice to the holders of each line's permission.</summary>
	public void Update( SuperuserHostState state, SuperuserHost host )
	{
		if ( _untold.Count == 0 ) return;
		foreach ( var steamId in _untold.Keys.ToList() )
		{
			var alert = Find( steamId );
			if ( alert is null ) continue;
			if ( !_told.ContainsKey( steamId ) ) _told[steamId] = new HashSet<string>();
			var byPermission = new Dictionary<string, List<string>>();
			foreach ( var index in _untold[steamId] )
			{
				if ( index >= alert.Count ) continue;
				var permission = alert.Permission( index );
				if ( !byPermission.ContainsKey( permission ) ) byPermission[permission] = new List<string>();
				byPermission[permission].Add( alert.Line( index ) );
			}

			foreach ( var permission in byPermission.Keys )
			{
				var head = _told[steamId].Add( permission ) ? $"Join alert: {alert.Name} ({steamId}):" : $"Join alert, more on {alert.Name} ({steamId}):";
				var more = permission == SuperuserPermissions.EvasionReview ? $" (/evasion {steamId})" : $" (/history {steamId})";
				state.TellHoldersAbout( host, permission, steamId, head + " " + string.Join( " ", byPermission[permission] ) + more );
			}
		}

		_untold.Clear();
	}

	/// <summary>The player left: their alert goes.</summary>
	public void Left( string steamId )
	{
		_told.Remove( steamId );
		_untold.Remove( steamId );
		Dismiss( steamId );
	}

	/// <summary>Takes a player's alert off staff's Home; false when they had none.</summary>
	public bool Dismiss( string steamId )
	{
		for ( var i = 0; i < _alerts.Count; i++ )
		{
			if ( _alerts[i].SteamId != steamId ) continue;
			_alerts.RemoveAt( i );
			_untold.Remove( steamId );
			_told.Remove( steamId );
			Version++;
			return true;
		}

		return false;
	}

	/// <summary>The player's alert, or null.</summary>
	public SuperuserJoinAlert Find( string steamId )
	{
		foreach ( var alert in _alerts )
			if ( alert.SteamId == steamId ) return alert;
		return null;
	}

	static bool Enabled( SuperuserHostState state ) => state.Settings.Registry.Value( SuperuserCoreSettings.AlertsJoin ) == "true";
}

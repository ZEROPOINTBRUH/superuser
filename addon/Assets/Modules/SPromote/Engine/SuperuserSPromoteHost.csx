/// <summary>
/// sPromote on the host: a host-only object holding the rules and who was promoted (module files spromote.rules and
/// spromote.applied), checking the players online every 30 seconds. A player whose total playtime (sTime) reached a
/// rule's time is given its rank as the server console would (/rank: journal, audit, their machine told), but only
/// when that rank is above the one they hold, never over an owner or a temporary rank, and only once per threshold:
/// a player staff moved down isn't promoted again by a rule they already passed.
/// </summary>
public sealed class SuperuserSPromoteHost : Component
{
	public const string RulesFile = "spromote.rules";
	public const string AppliedFile = "spromote.applied";
	const float CheckSeconds = 30f;
	const float RetrySeconds = 600f;
	const int MostPlayers = 256;
	const int MostAnswer = 4096;

	SuperuserSPromoteRules _rules = new SuperuserSPromoteRules();
	SuperuserSPromoteApplied _applied = new SuperuserSPromoteApplied();
	Dictionary<string, float> _retryAt = new Dictionary<string, float>();
	bool _loaded;
	bool _broken;
	int _savedVersion;
	float _checkedAt = -100f;

	public SuperuserSPromoteRules Rules => _rules;

	protected override void OnUpdate()
	{
		if ( !SuperuserHost.IsHostMachine() || !Superuser.IsReady() ) return;
		if ( !_loaded ) Load();
		if ( _broken || RealTime.Now - _checkedAt < CheckSeconds ) return;
		_checkedAt = RealTime.Now;
		Check();
		if ( _applied.Version != _savedVersion ) SaveApplied();
	}

	/// <summary>Look again on the next frame (a rule changed, someone joined).</summary>
	public void CheckSoon()
	{
		_checkedAt = -100f;
	}

	void Load()
	{
		_loaded = true;
		try
		{
			var rules = Superuser.ModuleRead( RulesFile );
			if ( rules is not null ) _rules = SuperuserSPromoteRules.Read( rules );
			var applied = Superuser.ModuleRead( AppliedFile );
			if ( applied is not null ) _applied = SuperuserSPromoteApplied.Read( applied );
			_savedVersion = _applied.Version;
		}
		catch ( Exception e )
		{
			// Never promote on rules or a record it can't read: a staff member fixes it (or removes the module's files)
			_broken = true;
			Log.Warning( "sPromote: couldn't read its files, so nobody is promoted: " + e.Message );
			Superuser.MenuProblem( "spromote.files", "", "red", "sPromote can't read its rules", e.Message, "modules", "spromote" );
		}
	}

	void Check()
	{
		if ( _rules.Count == 0 ) return;
		var times = Superuser.Playtimes();
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > MostPlayers ) break;
			var id = connection.SteamId.ToString();
			if ( !times.ContainsKey( id ) || (_retryAt.ContainsKey( id ) && RealTime.Now < _retryAt[id]) ) continue;
			var rule = _rules.Reached( times[id] / 60L );
			if ( rule < 0 || _rules.Minutes( rule ) <= _applied.Of( id ) ) continue;
			try
			{
				Consider( connection, id, rule );
			}
			catch ( Exception e )
			{
				// One player's failure waits its turn; everyone else is still looked at
				_retryAt[id] = RealTime.Now + RetrySeconds;
				Log.Warning( $"sPromote: couldn't check {connection.DisplayName}: {e.Message}" );
			}
		}
	}

	void Consider( Connection connection, string id, int rule )
	{
		var target = _rules.Rank( rule );
		var minutes = _rules.Minutes( rule );
		var held = Superuser.RanksOf( connection );
		var top = held is null || held.Count == 0 ? "player" : held[0];
		if ( top == "owner" || !Superuser.IsRank( target ) || !Above( target, top ) )
		{
			// Already there or higher (or the rule's rank is gone): the threshold counts as handled
			_applied.Mark( id, minutes );
			return;
		}

		if ( Superuser.HasTemporaryRank( id ) )
		{
			_retryAt[id] = RealTime.Now + RetrySeconds;
			return;
		}

		Promote( connection, id, target, minutes );
	}

	void Promote( Connection connection, string id, string target, long minutes )
	{
		var answer = SuperuserJson.Parse( Superuser.RunAnswer( null, "rank " + id + " " + target ) );
		var outcome = SuperuserJson.Text( answer, "outcome", MostAnswer, "rank answer" );
		if ( outcome != "success" )
		{
			_retryAt[id] = RealTime.Now + RetrySeconds;
			var text = SuperuserJson.Text( answer, "text", MostAnswer, "rank answer" );
			Log.Warning( $"sPromote: couldn't promote {connection.DisplayName} to {target}: {text}" );
			return;
		}

		_applied.Mark( id, minutes );
		var hours = SuperuserSPromoteRules.Words( minutes );
		Log.Info( $"sPromote: {connection.DisplayName} reached {hours} of playtime and is now {target}." );
		if ( Superuser.SettingBool( SuperuserSPromoteModule.NotifySetting ) ) Superuser.Notify( connection, $"You reached {hours} of playtime and are now {target}." );
		if ( !Superuser.SettingBool( SuperuserSPromoteModule.AnnounceSetting ) ) return;
		var line = $"{connection.DisplayName} reached {hours} of playtime and is now {target}.";
		var seen = 0;
		foreach ( var other in Connection.All )
		{
			if ( ++seen > MostPlayers ) break;
			if ( other.Id != connection.Id ) Superuser.Notify( other, line );
		}
	}

	// Whether rank a is above rank b (Superuser.Ranks is highest immunity first; a rank it doesn't list is lowest)
	static bool Above( string a, string b )
	{
		var ranks = Superuser.Ranks();
		var at = ranks.IndexOf( a );
		var held = ranks.IndexOf( b );
		return at >= 0 && (held < 0 || at < held);
	}

	void SaveApplied()
	{
		var problem = Superuser.ModuleWrite( AppliedFile, _applied.Write() );
		if ( problem is not null )
		{
			Log.Warning( "sPromote: couldn't save who was promoted: " + problem );
			return;
		}

		_savedVersion = _applied.Version;
	}

	/// <summary>Saves the rules (after a command changed them): null when saved, else why not.</summary>
	public string SaveRules( SuperuserSPromoteRules rules )
	{
		var problem = Superuser.ModuleWrite( RulesFile, rules.Write() );
		if ( problem is not null ) return problem;
		_rules = rules;
		CheckSoon();
		Superuser.MenuChanged( SuperuserSPromoteModule.RulesList );
		return null;
	}

	public bool IsBroken => _broken;

	/// <summary>The object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserSPromoteHost Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var host in scene.GetAllComponents<SuperuserSPromoteHost>() )
			if ( !host.GameObject.IsDestroyed ) return host;
		return null;
	}

	/// <summary>The host's object, made when it isn't there yet (never networked: only the host promotes).</summary>
	public static SuperuserSPromoteHost Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser sPromote";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		holder.NetworkMode = NetworkMode.Never;
		Superuser.Own( holder );
		return holder.Components.Create<SuperuserSPromoteHost>();
	}
}

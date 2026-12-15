/// <summary>
/// Events, per-rank settings and presets: players must wait between spawns. The wait is a setting each rank can have
/// its own value of (/set spawncooldown.seconds 0 --rank admin), players with spawncooldown.bypass never wait, and two
/// built-in presets switch between a relaxed and a strict server (/preset load spawncooldown strict).
/// </summary>
public sealed class DocsSpawnCooldownModule : SuperuserModule
{
	const string Seconds = "spawncooldown.seconds";
	const string Warn = "spawncooldown.warn";

	// When each player (by Steam ID) last spawned something, in RealTime seconds; host memory only
	Dictionary<string, double> _lastSpawn = new Dictionary<string, double>();
	bool _warn = true;

	public override string Id() => "spawncooldown";
	public override string Title() => "Spawn cooldown";
	public override string Description() => "Makes players wait between spawns.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( "spawncooldown.bypass", "No spawn cooldown", "Spawn without waiting.", "admin" );
		Superuser.Setting( Seconds, "number", "1", 0, 30, "", "Cooldown", "", "Seconds between spawns",
			"How long a player waits after spawning something; 0 turns the wait off.", false );
		Superuser.Setting( Warn, "bool", "true", 0, 0, "", "Cooldown", "", "Tell the player",
			"A chat line to a player whose spawn was refused.", true );
		Superuser.SettingPreset( "relaxed", Seconds, "0.5" );
		Superuser.SettingPreset( "strict", Seconds, "5" );
		_warn = Superuser.SettingBool( Warn );
	}

	public override void Stop()
	{
		_lastSpawn.Clear();
	}

	// Runs on the host before the spawn happens; Superuser.Cancel() stops it
	public override void OnSpawn( Connection player )
	{
		if ( player is null || Superuser.Has( player, "spawncooldown.bypass" ) ) return;

		// The player's own rank decides: a value set with --rank wins over the server's
		var wait = Superuser.SettingNumberFor( Seconds, player );
		if ( wait <= 0 ) return;

		var id = player.SteamId.ToString();
		var now = (double)RealTime.Now;
		if ( _lastSpawn.ContainsKey( id ) && now - _lastSpawn[id] < wait )
		{
			Superuser.Cancel();
			if ( _warn ) Superuser.Notify( player, $"Wait {Math.Ceiling( wait - (now - _lastSpawn[id]) )} s before spawning again." );
			return;
		}

		_lastSpawn[id] = now;
	}

	public override void OnLeave( Connection player )
	{
		_lastSpawn.Remove( player.SteamId.ToString() );
	}

	// Read settings again when staff change them, instead of looking them up on every event
	public override void OnSettingChanged( string key )
	{
		if ( key == Warn ) _warn = Superuser.SettingBool( Warn );
	}
}

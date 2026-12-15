/// <summary>
/// Lag blame: notes players whose flags keep landing during their own lag (their ping well above their best of the
/// last two minutes). Either their connection trips the checks, and those flags deserve a second look, or they lag on
/// purpose when it suits them (a lag switch). Review only: it notes, never acts. (The engine's time since a
/// connection's last packet isn't reachable from scripts, so ping is the signal; Fake lag reads the movement bursts.)
/// </summary>
public sealed class CAnticheatLagBlameCheck : CAnticheatCheck
{
	const double SampleSeconds = 1;
	const int MostNewFlags = 20;
	const int MostPlayers = 256;

	CAnticheatLagBlame _blame = new CAnticheatLagBlame();
	Dictionary<Guid, string> _keys = new Dictionary<Guid, string>();
	Dictionary<string, Connection> _bySteamId = new Dictionary<string, Connection>();
	List<CAnticheatFlag> _new = new List<CAnticheatFlag>();
	int[] _total = new int[1];
	long _lastSeq = -2;
	double _sampledAt = -100;

	public override string Id() => "lagblame";
	public override string Title() => "Lag blame";
	public override string Description() => "Players whose flags keep coming while their own ping spikes: a bad connection tripping checks, or lag used on purpose. For review only.";
	public override string Actions() => "log";
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "spike", "integer", "Ping spike (ms over their best)", "Ping this far above the player's best of the last two minutes counts as lag.", 30, 2000, "250", "150", "100", false );
		Setting( "near", "integer", "Seconds before a flag", "Lag this long before a flag counts as coinciding with it.", 1, 30, "3", "5", "5", true );
		Setting( "flags", "integer", "Laggy flags in 10 min", "Flags during lag in 10 minutes (more than half of the player's) before a note.", 2, 50, "5", "3", "2", false );
	}

	public override void OnTick( int budget )
	{
		var now = (double)RealTime.Now;
		if ( now - _sampledAt >= SampleSeconds )
		{
			_sampledAt = now;
			var seen = 0;
			foreach ( var connection in Connection.All )
			{
				if ( ++seen > MostPlayers ) break;
				if ( !connection.IsHost ) _blame.Sample( Key( connection.Id ), now, (double)connection.Ping, Number( "spike" ) );
			}
		}

		Flags( now );
	}

	// Flags raised since the last tick (other checks'): each is judged laggy or not for its player
	void Flags( double now )
	{
		var module = Runtime as CAnticheatModule;
		if ( module is null ) return;
		var newest = module.Flags.Last( "" );
		var seq = newest is null ? -1 : newest.Seq;
		// The first tick only marks where the log stands: older flags came before any sample
		if ( _lastSeq == -2 || seq < _lastSeq )
		{
			_lastSeq = seq;
			return;
		}

		if ( seq == _lastSeq ) return;
		_new.Clear();
		foreach ( var flag in module.Flags.Page( "", "", "", 0, MostNewFlags, _total ) )
		{
			if ( flag.Seq <= _lastSeq ) break;
			_new.Add( flag );
		}

		_lastSeq = seq;
		_bySteamId.Clear();
		var seen = 0;
		foreach ( var connection in Connection.All )
		{
			if ( ++seen > MostPlayers ) break;
			if ( !connection.IsHost ) _bySteamId[connection.SteamId.ToString()] = connection;
		}

		for ( int i = _new.Count - 1; i >= 0; i-- ) Judge( _new[i], now );
	}

	void Judge( CAnticheatFlag flag, double now )
	{
		if ( flag.Check == Id() || !_bySteamId.ContainsKey( flag.SteamId ) ) return;
		var player = _bySteamId[flag.SteamId];
		var key = Key( player.Id );
		if ( !_blame.Flagged( key, now, Number( "near" ) ) ) return;
		var flags = _blame.Flags( key, now );
		var laggy = _blame.Laggy( key, now );
		if ( laggy < (int)Number( "flags" ) || laggy * 2 <= flags ) return;
		var facts = new CAnticheatFacts()
			.Add( "flags in 10 min", flags )
			.Add( "of them during lag", laggy )
			.Add( "best ping (ms)", _blame.Baseline( key ) )
			.Add( "worst ping in lag (ms)", _blame.Peak( key ) )
			.Text( "last flag", flag.Check + ": " + flag.Reason );
		Note( player, $"{laggy} of their {flags} flags in 10 min came while their connection lagged (ping {Math.Round( _blame.Baseline( key ) )} to {Math.Round( _blame.Peak( key ) )} ms)", facts.Json() );
		_blame.Clear( key );
	}

	string Key( Guid id )
	{
		if ( _keys.ContainsKey( id ) ) return _keys[id];
		var text = id.ToString();
		if ( _keys.Count < MostPlayers ) _keys[id] = text;
		return text;
	}

	public override void OnLeave( Connection player )
	{
		var id = player.Id;
		var key = _keys.ContainsKey( id ) ? _keys[id] : id.ToString();
		_keys.Remove( id );
		_blame.Forget( key );
	}
}

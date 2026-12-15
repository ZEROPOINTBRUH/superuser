/// <summary>
/// The host's heartbeat book: challenges sent to players' machines and what came back. A challenge's nonce is
/// "&lt;run&gt;-&lt;number&gt;-&lt;random&gt;": the run changes whenever CAnticheat starts (a hotload, a module restart), so
/// answers to an earlier run's challenges are ignored rather than judged. An answer is <see cref="Ok"/> (in time, proof
/// right), <see cref="Late"/> (to a challenge that already ran out: it stays a miss), <see cref="Forged"/> (the proof
/// doesn't match), <see cref="Replayed"/> (that challenge was answered already), <see cref="Unknown"/> (a challenge of
/// this run never sent, or changed) or <see cref="Ignored"/> (another run's). Bounded: at most
/// <see cref="MostPlayers"/> players, <see cref="MostOpen"/> open and <see cref="MostKept"/> remembered challenges each.
/// </summary>
public sealed class CAnticheatBeatBook
{
	public const int MostPlayers = 256;
	public const int MostOpen = 36;
	public const int MostKept = 16;
	public const int MostNonce = 48;
	public const string Ok = "ok";
	public const string Late = "late";
	public const string Forged = "forged";
	public const string Replayed = "replayed";
	public const string Unknown = "unknown";
	public const string Ignored = "ignored";

	Dictionary<string, CAnticheatBeatState> _players = new Dictionary<string, CAnticheatBeatState>();
	string _prefix;

	/// <summary>This run's mark, the first part of every nonce (8 hex digits).</summary>
	public string Run { get; private set; }

	public CAnticheatBeatBook( string run )
	{
		Run = run ?? "";
		_prefix = Run + "-";
	}

	/// <summary>
	/// A new challenge for the player, due at <paramref name="due"/> (same clock as <paramref name="now"/>), with
	/// <paramref name="random"/> (8 hex digits) as its unguessable part. Null when the book is full of other players.
	/// When the player already has <see cref="MostOpen"/> open, the oldest is dropped unjudged.
	/// </summary>
	public string Ask( string player, double now, double due, string random )
	{
		var state = State( player, true );
		if ( state is null ) return null;
		if ( state.Open.Count >= MostOpen )
		{
			NoteForgotten( state, state.Open[0] );
			Drop( state, 0 );
		}

		state.Number++;
		var nonce = _prefix + state.Number + "-" + (random ?? "");
		state.Open.Add( nonce );
		state.SentAt.Add( now );
		state.DueAt.Add( due );
		return nonce;
	}

	/// <summary>Judges an answer to <paramref name="nonce"/> whose proof should be <paramref name="expected"/>.</summary>
	public string Answer( string player, string nonce, string proof, string expected, double now )
	{
		if ( string.IsNullOrEmpty( nonce ) || nonce.Length > MostNonce ) return Unknown;
		if ( !nonce.StartsWith( _prefix ) ) return Ignored;
		var state = State( player, false );
		if ( state is null ) return Unknown;
		if ( state.Answered.Contains( nonce ) ) return Replayed;
		var open = state.Open.IndexOf( nonce );
		if ( open >= 0 )
		{
			if ( proof != expected ) return Forged;
			state.RoundTrip = now - state.SentAt[open];
			Drop( state, open );
			Remember( state.Answered, nonce );
			state.Misses = 0;
			state.Lates = 0;
			return Ok;
		}

		var expired = state.Expired.IndexOf( nonce );
		if ( expired >= 0 )
		{
			if ( proof != expected ) return Forged;
			state.LateBy = now - state.ExpiredAt[expired];
			state.Expired.RemoveAt( expired );
			state.ExpiredAt.RemoveAt( expired );
			Remember( state.Answered, nonce );
			state.Lates++;
			return Late;
		}

		// Wrong proof is forged; only a challenge that actually fell out of this player's expired/open lists can be late
		if ( proof != expected ) return Forged;
		var number = Number( nonce );
		return number > 0 && number <= state.ForgottenExpired && !Changed( state, nonce ) ? Late : Unknown;
	}

	/// <summary>Moves the player's challenges past due to the expired ones; their misses in a row now.</summary>
	public int Expire( string player, double now )
	{
		var state = State( player, false );
		if ( state is null ) return 0;
		for ( int i = state.Open.Count - 1; i >= 0; i-- )
		{
			if ( now < state.DueAt[i] ) continue;
			if ( state.Expired.Count >= MostKept ) NoteForgotten( state, state.Expired[0] );
			Remember( state.Expired, state.Open[i] );
			state.ExpiredAt.Add( state.DueAt[i] );
			if ( state.ExpiredAt.Count > state.Expired.Count ) state.ExpiredAt.RemoveAt( 0 );
			Drop( state, i );
			state.Misses++;
		}

		return state.Misses;
	}

	public int Misses( string player ) => _players.ContainsKey( player ?? "" ) ? _players[player].Misses : 0;

	public int Lates( string player ) => _players.ContainsKey( player ?? "" ) ? _players[player].Lates : 0;

	public int Open( string player ) => _players.ContainsKey( player ?? "" ) ? _players[player].Open.Count : 0;

	/// <summary>Seconds the last answer in time took (-1 before one).</summary>
	public double RoundTrip( string player ) => _players.ContainsKey( player ?? "" ) ? _players[player].RoundTrip : -1;

	/// <summary>Seconds past due the last late answer came.</summary>
	public double LateBy( string player ) => _players.ContainsKey( player ?? "" ) ? _players[player].LateBy : 0;

	/// <summary>Starts counting misses again (after a flag, or when the player was excused).</summary>
	public void Clear( string player )
	{
		if ( !_players.ContainsKey( player ?? "" ) ) return;
		_players[player].Misses = 0;
		_players[player].Lates = 0;
	}

	public void Forget( string player )
	{
		if ( player is not null ) _players.Remove( player );
	}

	public int Count => _players.Count;

	CAnticheatBeatState State( string player, bool make )
	{
		if ( player is null ) return null;
		if ( _players.ContainsKey( player ) ) return _players[player];
		if ( !make || _players.Count >= MostPlayers ) return null;
		var state = new CAnticheatBeatState();
		_players[player] = state;
		return state;
	}

	static void Drop( CAnticheatBeatState state, int index )
	{
		state.Open.RemoveAt( index );
		state.SentAt.RemoveAt( index );
		state.DueAt.RemoveAt( index );
	}

	static void Remember( List<string> kept, string nonce )
	{
		if ( kept.Count >= MostKept ) kept.RemoveAt( 0 );
		kept.Add( nonce );
	}

	static void NoteForgotten( CAnticheatBeatState state, string nonce )
	{
		var number = Number( nonce );
		if ( number > state.ForgottenExpired ) state.ForgottenExpired = number;
	}

	// The middle part of "<run>-<number>-<random>", or 0
	static long Number( string nonce )
	{
		var parts = nonce.Split( '-' );
		if ( parts.Length != 3 || parts[1].Length == 0 || parts[1].Length > 18 ) return 0;
		long value = 0;
		foreach ( var c in parts[1] )
		{
			if ( c < '0' || c > '9' ) return 0;
			value = value * 10 + (c - '0');
		}

		return value;
	}

	// The same number as a challenge the player has open, expired or answered, with another random part
	static bool Changed( CAnticheatBeatState state, string nonce )
	{
		var head = nonce.Substring( 0, nonce.LastIndexOf( '-' ) + 1 );
		for ( int i = 0; i < state.Open.Count; i++ )
			if ( state.Open[i].StartsWith( head ) ) return true;
		for ( int i = 0; i < state.Expired.Count; i++ )
			if ( state.Expired[i].StartsWith( head ) ) return true;
		for ( int i = 0; i < state.Answered.Count; i++ )
			if ( state.Answered[i].StartsWith( head ) ) return true;
		return false;
	}
}

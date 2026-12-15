/// <summary>
/// Lag blame: each player's ping (sampled about once a second) and the moments their connection went bad (ping well
/// above their own best lately), and whether each of their flags came during one. A player whose flags keep coinciding
/// with their lag either has a connection that trips the checks or lags on purpose when it suits them: for staff to
/// review, never acted on. Times are seconds on one clock. Bounded: at most
/// <see cref="MostPlayers"/> players, <see cref="MostSamples"/> samples, <see cref="MostSpikes"/> bad moments and
/// <see cref="MostFlags"/> flags each.
/// </summary>
public sealed class CAnticheatLagBlame
{
	public const int MostPlayers = 256;
	public const int MostSamples = 120;
	public const int MostSpikes = 64;
	public const int MostFlags = 64;

	/// <summary>Seconds of flags a judgement looks back over.</summary>
	public const double Window = 600;

	Dictionary<string, List<double>> _pings = new Dictionary<string, List<double>>();
	Dictionary<string, List<double>> _spikes = new Dictionary<string, List<double>>();
	Dictionary<string, List<double>> _peaks = new Dictionary<string, List<double>>();
	Dictionary<string, List<double>> _flags = new Dictionary<string, List<double>>();
	Dictionary<string, List<bool>> _laggy = new Dictionary<string, List<bool>>();

	/// <summary>
	/// A ping sample (ms): a bad moment when it is <paramref name="spike"/> ms or more above the player's best kept sample.
	/// Non-positive readings (e.g. 0 before the first RTT estimate lands) are ignored so they never pin the baseline.
	/// </summary>
	public void Sample( string player, double now, double ping, double spike )
	{
		if ( player is null || !double.IsFinite( ping ) || ping <= 0 ) return;
		if ( !_pings.ContainsKey( player ) )
		{
			if ( _pings.Count >= MostPlayers ) return;
			_pings[player] = new List<double>();
			_spikes[player] = new List<double>();
			_peaks[player] = new List<double>();
			_flags[player] = new List<double>();
			_laggy[player] = new List<bool>();
		}

		var pings = _pings[player];
		var best = Best( pings );
		if ( pings.Count >= MostSamples ) pings.RemoveAt( 0 );
		pings.Add( ping );
		var spikes = _spikes[player];
		var peaks = _peaks[player];
		TrimSpikes( spikes, peaks, now );
		if ( pings.Count < 2 || ping - best < spike ) return;
		if ( spikes.Count >= MostSpikes )
		{
			spikes.RemoveAt( 0 );
			peaks.RemoveAt( 0 );
		}

		spikes.Add( now );
		peaks.Add( ping );
	}

	/// <summary>Notes one of the player's flags at <paramref name="now"/>: laggy when a bad moment fell in the <paramref name="near"/> seconds before.</summary>
	public bool Flagged( string player, double now, double near )
	{
		if ( player is null || !_flags.ContainsKey( player ) ) return false;
		var laggy = false;
		var spikes = _spikes[player];
		TrimSpikes( spikes, _peaks[player], now );
		for ( int i = spikes.Count - 1; i >= 0 && !laggy; i-- )
			laggy = spikes[i] <= now && now - spikes[i] <= near;
		var flags = _flags[player];
		var marks = _laggy[player];
		Trim( flags, marks, now );
		if ( flags.Count >= MostFlags )
		{
			flags.RemoveAt( 0 );
			marks.RemoveAt( 0 );
		}

		flags.Add( now );
		marks.Add( laggy );
		return laggy;
	}

	/// <summary>The player's flags in the last <see cref="Window"/> seconds.</summary>
	public int Flags( string player, double now )
	{
		if ( player is null || !_flags.ContainsKey( player ) ) return 0;
		Trim( _flags[player], _laggy[player], now );
		return _flags[player].Count;
	}

	/// <summary>Of those, how many came during a bad moment.</summary>
	public int Laggy( string player, double now )
	{
		if ( Flags( player, now ) == 0 ) return 0;
		var count = 0;
		foreach ( var mark in _laggy[player] )
			if ( mark ) count++;
		return count;
	}

	/// <summary>The player's best kept ping (ms; 0 before a sample).</summary>
	public double Baseline( string player ) => player is not null && _pings.ContainsKey( player ) ? Best( _pings[player] ) : 0;

	/// <summary>The highest ping at a bad moment kept for the player (ms).</summary>
	public double Peak( string player )
	{
		if ( player is null || !_peaks.ContainsKey( player ) ) return 0;
		var most = 0.0;
		foreach ( var peak in _peaks[player] ) most = Math.Max( most, peak );
		return most;
	}

	/// <summary>Starts the player's flag count again (after a note).</summary>
	public void Clear( string player )
	{
		if ( player is null || !_flags.ContainsKey( player ) ) return;
		_flags[player].Clear();
		_laggy[player].Clear();
	}

	public void Forget( string player )
	{
		if ( player is null ) return;
		_pings.Remove( player );
		_spikes.Remove( player );
		_peaks.Remove( player );
		_flags.Remove( player );
		_laggy.Remove( player );
	}

	static double Best( List<double> pings )
	{
		if ( pings.Count == 0 ) return 0;
		var best = double.MaxValue;
		foreach ( var ping in pings ) best = Math.Min( best, ping );
		return best;
	}

	static void Trim( List<double> flags, List<bool> marks, double now )
	{
		var old = 0;
		while ( old < flags.Count && now - flags[old] > Window ) old++;
		if ( old == 0 ) return;
		flags.RemoveRange( 0, old );
		marks.RemoveRange( 0, old );
	}

	static void TrimSpikes( List<double> spikes, List<double> peaks, double now )
	{
		var old = 0;
		while ( old < spikes.Count && now - spikes[old] > Window ) old++;
		if ( old == 0 ) return;
		spikes.RemoveRange( 0, old );
		peaks.RemoveRange( 0, old );
	}
}

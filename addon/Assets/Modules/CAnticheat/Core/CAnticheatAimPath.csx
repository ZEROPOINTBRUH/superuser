/// <summary>
/// A player's view over a short stretch, at a fixed step (the network's update interval: the host only learns the
/// view that often, and resampling at it keeps the rules independent of the host's frame rate). Made once per check,
/// refilled for each shot looked at; the aim rules read it. Times are seconds on the host's clock.
/// </summary>
public sealed class CAnticheatAimPath
{
	public const int Most = 96;

	double[] _t = new double[Most];
	double[] _p = new double[Most];
	double[] _y = new double[Most];

	public int Count { get; private set; }
	public double Step { get; private set; } = 1.0 / 30.0;

	public double Time( int i ) => _t[i];
	public double Pitch( int i ) => _p[i];
	public double Yaw( int i ) => _y[i];

	/// <summary>Starts an empty path at <paramref name="step"/> seconds a sample.</summary>
	public void Clear( double step )
	{
		Count = 0;
		Step = step > 0 ? step : 1.0 / 30.0;
	}

	/// <summary>Appends a sample (false when full). Yaw is kept continuous, so turns never jump by 360.</summary>
	public bool Add( double time, double pitch, double yaw )
	{
		if ( Count >= Most ) return false;
		if ( Count > 0 ) yaw = _y[Count - 1] + CAnticheatHistory.Turn( (float)_y[Count - 1], (float)yaw );
		_t[Count] = time;
		_p[Count] = pitch;
		_y[Count] = yaw;
		Count++;
		return true;
	}

	/// <summary>
	/// Fills the path from the history between <paramref name="from"/> and <paramref name="to"/> (as much of it as the
	/// history still holds, at most <see cref="Most"/> samples); false when fewer than two samples were found.
	/// </summary>
	public bool Fill( CAnticheatHistory history, double from, double to, double step )
	{
		Clear( step );
		if ( history is null || to <= from ) return false;
		for ( int i = 0; i < Most; i++ )
		{
			var at = from + i * Step;
			if ( at > to + Step * 0.01 ) break;
			if ( history.Seek( at ) ) Add( at, history.SeekPitch, history.SeekYaw );
		}

		return Count >= 2;
	}

	/// <summary>The angle the view turned from sample <paramref name="i"/> to <paramref name="j"/>.</summary>
	public double Turned( int i, int j ) => CAnticheatAim.Between( _p[i], _y[i], _p[j], _y[j] );

	/// <summary>How fast the view turned into sample <paramref name="i"/> (degrees a second; 0 for the first).</summary>
	public double Speed( int i ) => i <= 0 || i >= Count ? 0 : Turned( i - 1, i ) / Math.Max( _t[i] - _t[i - 1], 0.000001 );

	/// <summary>The smallest angle between a direction and where the view pointed or swept through on this path (-1 when empty).</summary>
	public double Gap( double pitch, double yaw )
	{
		if ( Count == 0 ) return -1;
		var best = CAnticheatAim.Between( pitch, yaw, _p[0], _y[0] );
		for ( int i = 1; i < Count; i++ )
		{
			var gap = CAnticheatAim.ToTurn( pitch, yaw, _p[i - 1], _y[i - 1], _p[i], _y[i] );
			if ( gap < best ) best = gap;
		}

		return best;
	}

	/// <summary>The sample from <paramref name="first"/> on that looks closest to the direction (-1 when none).</summary>
	public int Nearest( double pitch, double yaw, int first )
	{
		var found = -1;
		var best = double.MaxValue;
		for ( int i = Math.Max( first, 0 ); i < Count; i++ )
		{
			var gap = CAnticheatAim.Between( pitch, yaw, _p[i], _y[i] );
			if ( gap >= best ) continue;
			best = gap;
			found = i;
		}

		return found;
	}

	/// <summary>
	/// pSilent: the view jumped onto the shot's direction and straight back. Takes the sample nearest the shot
	/// (within <paramref name="aim"/> degrees of it, from sample <paramref name="first"/> on) and looks for a sample
	/// before and one after it, no more than <paramref name="span"/> seconds apart, that are both at least
	/// <paramref name="snap"/> degrees from it but close to each other (within a third of the jump). Returns the
	/// smaller of the two jumps, or 0 when the view didn't do that.
	/// </summary>
	public double SnapBack( double pitch, double yaw, int first, double aim, double snap, double span )
	{
		var k = Nearest( pitch, yaw, first );
		if ( k <= 0 || k >= Count - 1 || CAnticheatAim.Between( pitch, yaw, _p[k], _y[k] ) > aim ) return 0;
		var best = 0.0;
		for ( int i = k - 1; i >= 0 && _t[k] - _t[i] <= span; i-- )
		{
			var there = Turned( i, k );
			if ( there < snap ) continue;
			for ( int j = k + 1; j < Count && _t[j] - _t[i] <= span; j++ )
			{
				var back = Turned( k, j );
				if ( back < snap ) continue;
				var jump = Math.Min( there, back );
				if ( Turned( i, j ) <= jump / 3 && jump > best ) best = jump;
			}
		}

		return best;
	}
}

/// <summary>
/// One player's recent measurements of one kind for an aim check (reaction times, flick shapes, hits on the head…):
/// a ring of (time, value), the oldest overwritten, read over the last stretch of time. Made once per player and
/// kind; reading allocates nothing.
/// </summary>
public sealed class CAnticheatAimTally
{
	public const int Most = 128;

	double[] _times = new double[Most];
	double[] _values = new double[Most];
	double[] _sorted = new double[Most];
	int _next;
	int _count;

	public void Add( double time, double value )
	{
		_times[_next] = time;
		_values[_next] = value;
		_next = (_next + 1) % Most;
		if ( _count < Most ) _count++;
	}

	public void Clear()
	{
		_next = 0;
		_count = 0;
	}

	int Index( int back ) => (_next - 1 - back + Most * 2) % Most;

	/// <summary>How many were added since <paramref name="since"/>.</summary>
	public int Count( double since )
	{
		var n = 0;
		for ( int back = 0; back < _count && _times[Index( back )] >= since; back++ ) n++;
		return n;
	}

	/// <summary>How many since <paramref name="since"/> are at least <paramref name="least"/>.</summary>
	public int CountAtLeast( double since, double least )
	{
		var n = 0;
		for ( int back = 0; back < _count && _times[Index( back )] >= since; back++ )
			if ( _values[Index( back )] >= least ) n++;
		return n;
	}

	public double Mean( double since )
	{
		var n = 0;
		var sum = 0.0;
		for ( int back = 0; back < _count && _times[Index( back )] >= since; back++ )
		{
			sum += _values[Index( back )];
			n++;
		}

		return n == 0 ? 0 : sum / n;
	}

	/// <summary>The sum of the values since <paramref name="since"/>.</summary>
	public double Sum( double since )
	{
		var sum = 0.0;
		for ( int back = 0; back < _count && _times[Index( back )] >= since; back++ ) sum += _values[Index( back )];
		return sum;
	}

	/// <summary>The standard deviation since <paramref name="since"/> (0 for fewer than two).</summary>
	public double Deviation( double since )
	{
		var n = Count( since );
		if ( n < 2 ) return 0;
		var mean = Mean( since );
		var sum = 0.0;
		for ( int back = 0; back < n; back++ )
		{
			var d = _values[Index( back )] - mean;
			sum += d * d;
		}

		return Math.Sqrt( sum / (n - 1) );
	}

	/// <summary>The median since <paramref name="since"/> (0 when none).</summary>
	public double Median( double since )
	{
		var n = Count( since );
		if ( n == 0 ) return 0;
		// Insertion sort into the scratch ring: n is at most Most
		for ( int back = 0; back < n; back++ )
		{
			var value = _values[Index( back )];
			var at = back;
			while ( at > 0 && _sorted[at - 1] > value )
			{
				_sorted[at] = _sorted[at - 1];
				at--;
			}

			_sorted[at] = value;
		}

		return n % 2 == 1 ? _sorted[n / 2] : (_sorted[n / 2 - 1] + _sorted[n / 2]) / 2;
	}

	/// <summary>The values since <paramref name="since"/>, newest first, rounded, for evidence ("82, 75, 91").</summary>
	public string List( double since, int most )
	{
		var text = "";
		for ( int back = 0; back < _count && back < most && _times[Index( back )] >= since; back++ )
			text += (back == 0 ? "" : ", ") + Math.Round( _values[Index( back )] ).ToString();
		return text;
	}
}

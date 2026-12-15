/// <summary>
/// The last quick turn of the view before a shot (a flick onto the target), measured on a <see cref="CAnticheatAimPath"/>:
/// how far and how long, its top speed and acceleration, and the shape of its speed over time. A hand speeds up then
/// slows down and lands with small corrections; an aimbot jumps (no time at all), turns at one steady speed, or closes a
/// fixed share of the remaining gap every step (each step a constant fraction of the one before, fastest first).
/// Made once per check and reused.
/// </summary>
public sealed class CAnticheatAimFlick
{
	const int MostSteps = 32;

	double[] _steps = new double[MostSteps];

	/// <summary>Whether a flick was found.</summary>
	public bool Found { get; private set; }
	public double Degrees { get; private set; }
	public double Seconds { get; private set; }
	public int Steps { get; private set; }
	public double TopSpeed { get; private set; }
	public double TopAcceleration { get; private set; }
	/// <summary>Spread of the step sizes against their mean (0: one steady speed).</summary>
	public double SpeedSpread { get; private set; }
	/// <summary>Mean of each step's size over the one before.</summary>
	public double Ratio { get; private set; }
	/// <summary>Spread of those ratios against their mean (0: a constant share of the gap each step).</summary>
	public double RatioSpread { get; private set; }
	/// <summary>Whether the first step was the biggest and every later one no bigger (no speeding up at all).</summary>
	public bool FastestFirst { get; private set; }

	/// <summary>
	/// Measures the flick that ends at or before sample <paramref name="end"/>: steps slower than <paramref name="move"/>
	/// degrees a second just before it (the view settling, up to <paramref name="settle"/> seconds) are skipped, then
	/// the run of faster steps is the flick.
	/// </summary>
	public void Measure( CAnticheatAimPath path, int end, double move, double settle )
	{
		Reset();
		if ( path is null || end <= 0 || end >= path.Count ) return;
		var i = end;
		while ( i > 0 && path.Speed( i ) < move && path.Time( end ) - path.Time( i ) < settle ) i--;
		var last = i;
		while ( i > 0 && path.Speed( i ) >= move && last - i < MostSteps ) i--;
		if ( i == last ) return;
		Found = true;
		Degrees = path.Turned( i, last );
		Seconds = path.Time( last ) - path.Time( i );
		Steps = last - i;
		var previous = path.Speed( i );
		for ( int k = 0; k < Steps; k++ )
		{
			var speed = path.Speed( i + 1 + k );
			_steps[k] = path.Turned( i + k, i + 1 + k );
			if ( speed > TopSpeed ) TopSpeed = speed;
			var acceleration = Math.Abs( speed - previous ) / path.Step;
			if ( acceleration > TopAcceleration ) TopAcceleration = acceleration;
			previous = speed;
		}

		Shape();
	}

	// Spread of the steps, the ratio of each to the one before, and whether it started at full speed
	void Shape()
	{
		var mean = 0.0;
		for ( int k = 0; k < Steps; k++ ) mean += _steps[k];
		mean /= Steps;
		var spread = 0.0;
		for ( int k = 0; k < Steps; k++ ) spread += (_steps[k] - mean) * (_steps[k] - mean);
		SpeedSpread = mean <= 0 ? 0 : Math.Sqrt( spread / Steps ) / mean;
		// The view is resampled from updates that don't line up with the flick's start, so its first step can hold only
		// part of a turn: a first step smaller than the second is skipped for the shape once there are enough steps
		var from = Steps >= 4 && _steps[0] < _steps[1] ? 1 : 0;
		FastestFirst = true;
		for ( int k = from + 1; k < Steps; k++ )
			if ( _steps[k] > _steps[k - 1] * 1.02 ) FastestFirst = false;
		if ( Steps - from < 3 ) return;
		var ratios = 0.0;
		var squares = 0.0;
		var n = 0;
		for ( int k = from + 1; k < Steps; k++ )
		{
			if ( _steps[k - 1] <= 0 ) continue;
			var r = _steps[k] / _steps[k - 1];
			ratios += r;
			squares += r * r;
			n++;
		}

		if ( n == 0 ) return;
		Ratio = ratios / n;
		var variance = Math.Max( squares / n - Ratio * Ratio, 0 );
		RatioSpread = Ratio <= 0 ? 0 : Math.Sqrt( variance ) / Ratio;
	}

	void Reset()
	{
		Found = false;
		Degrees = 0.0;
		Seconds = 0.0;
		Steps = 0;
		TopSpeed = 0.0;
		TopAcceleration = 0.0;
		SpeedSpread = 0.0;
		Ratio = 0.0;
		RatioSpread = 0.0;
		FastestFirst = false;
	}
}

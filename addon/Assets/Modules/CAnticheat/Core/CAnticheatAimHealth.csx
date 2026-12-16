/// <summary>
/// Real time between host fixed updates, not the configured tick rate or CAnticheat's 10 Hz check loop.
/// A few intervals smooth out frame scheduling jitter. A stall invalidates the view immediately, even when
/// the engine then runs several catch-up steps in the same frame (only one view was sampled).
/// </summary>
public sealed class CAnticheatAimHealth
{
	const double MinimumTps = 20;
	const int Intervals = 4;
	const double Window = Intervals / MinimumTps;
	const double Stall = 1.5 / MinimumTps;
	// Triggerbot reaches back 0.6 s + 0.2 s off target + network delay and up to 0.5 s ping.
	// Wallhack checks the older of its two positions against Since separately.
	const double Warmup = 1.5;

	double[] _ticks = new double[Intervals];
	int _next;
	int _count;
	double _last = -1;

	public double Since { get; private set; }
	public double ResumeAt => Since + Warmup;

	public void Reset()
	{
		_count = 0;
		_last = -1.0;
	}

	public void Tick( double now )
	{
		if ( now == _last ) return;
		if ( _count == 0 || now < _last || now - _last > Stall )
		{
			_count = 0;
			Since = now;
		}
		// Allow for subtraction rounding at exactly 20 TPS.
		if ( _count == Intervals && now - _ticks[_next] > Window + 0.000001 ) Since = now;
		_ticks[_next] = now;
		_next = (_next + 1) % Intervals;
		if ( _count < Intervals ) _count++;
		_last = now;
	}

	public bool Ready( double now ) => _count == Intervals && _last >= ResumeAt && now >= _last && now - _last <= Stall;
}

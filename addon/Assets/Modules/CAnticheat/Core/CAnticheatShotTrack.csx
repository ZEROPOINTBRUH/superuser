/// <summary>
/// One player's claimed hits with one weapon, for shot validation: when each pellet arrived and the direction it flew
/// (yaw and pitch in degrees, from the claimed origin to the claimed hit). Pellets that arrive in the same host frame
/// are one claim (one trigger pull). Fixed rings, made once; old entries are overwritten.
/// </summary>
public sealed class CAnticheatShotTrack
{
	public const int MostHits = 96;

	double[] _time = new double[MostHits];
	float[] _yaw = new float[MostHits];
	float[] _pitch = new float[MostHits];
	int _next;
	int _count;

	public int Count => _count;

	/// <summary>When the newest hit arrived (negative before the first).</summary>
	public double LastAt => _count == 0 ? -1 : _time[Index( 0 )];

	int Index( int back ) => (_next - 1 - back + MostHits * 2) % MostHits;

	public void Hit( double time, float yaw, float pitch )
	{
		_time[_next] = time;
		_yaw[_next] = yaw;
		_pitch[_next] = pitch;
		_next = (_next + 1) % MostHits;
		if ( _count < MostHits ) _count++;
	}

	/// <summary>Pellets that arrived since <paramref name="since"/>.</summary>
	public int PelletsSince( double since )
	{
		var n = 0;
		for ( int back = 0; back < _count && _time[Index( back )] >= since; back++ ) n++;
		return n;
	}

	/// <summary>
	/// How much single-pellet hits in a spray wander off a smooth line: the root mean square of the second difference
	/// of the directions (degrees) over the newest run of hits each within <paramref name="gap"/> seconds of the one
	/// before. Aim and recoil move smoothly, spread doesn't: random spread of σ degrees a side gives about 3.5σ, a gun without
	/// spread about 0. Counts the hits used in <see cref="SprayHits"/>; -1 when fewer than three.
	/// </summary>
	public double SprayJitter( double gap )
	{
		SprayHits = 0;
		var sum = 0.0;
		var terms = 0;
		for ( int back = 0; back < _count; back++ )
		{
			if ( back > 0 && _time[Index( back - 1 )] - _time[Index( back )] > gap ) break;
			if ( back > 0 && _time[Index( back - 1 )] == _time[Index( back )] ) break;
			SprayHits++;
			if ( back < 2 ) continue;
			var a = Index( back - 2 );
			var b = Index( back - 1 );
			var c = Index( back );
			var dy = CAnticheatHistory.Turn( _yaw[b], _yaw[a] ) - CAnticheatHistory.Turn( _yaw[c], _yaw[b] );
			var dp = (_pitch[a] - _pitch[b]) - (_pitch[b] - _pitch[c]);
			sum += dy * dy + dp * dp;
			terms++;
		}

		return terms == 0 ? -1 : Math.Sqrt( sum / terms );
	}

	public int SprayHits { get; private set; }

	/// <summary>
	/// The most pellets a weapon can land in <paramref name="window"/> seconds: a trigger pull every
	/// <paramref name="delay"/> seconds, plus <paramref name="burst"/> pulls for claims that queue up and arrive together.
	/// </summary>
	public static int AllowedPellets( double window, double delay, int pellets, int burst )
	{
		var pulls = Math.Floor( window / Math.Max( delay, 0.01 ) + 0.000001 ) + 1 + Math.Max( burst, 0 );
		return (int)pulls * Math.Max( pellets, 1 );
	}

}

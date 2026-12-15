/// <summary>
/// One player's time off the ground (NoCheatPlus's "gravity enforcer" idea): rising higher above the last footing than
/// a jump can carry, or still in the air after a while without falling as gravity makes everyone fall, is flying.
/// Fed a few times a second with the height and whether anything is under the feet.
/// </summary>
public sealed class CAnticheatAirtime
{
	public const int None = 0;
	public const int Rose = 1;
	public const int Hovered = 2;
	const int MostSamples = 64;

	double[] _time = new double[MostSamples];
	double[] _z = new double[MostSamples];
	int _next;
	int _count;
	double _airSince = -1;
	double _footZ;

	/// <summary>Seconds in the air at the last step.</summary>
	public double Seconds { get; private set; }

	/// <summary>Height above the last footing at the last step (units).</summary>
	public double Rise { get; private set; }

	/// <summary>How far the player came down over the last <c>dropSeconds</c> (units, negative when they went up).</summary>
	public double Drop { get; private set; }

	/// <summary>On the ground, or excused (seated, held, allowed noclip, launched): the air time starts again.</summary>
	public void Ground( double z )
	{
		_airSince = -1.0;
		_footZ = z;
		_count = 0;
		Seconds = 0.0;
		Rise = 0.0;
		Drop = 0.0;
	}

	/// <summary>
	/// One step in the air at height <paramref name="z"/>. <see cref="Rose"/> when more than <paramref name="maxRise"/>
	/// above the last footing; <see cref="Hovered"/> when in the air longer than <paramref name="limitSeconds"/> and down
	/// by less than <paramref name="minDrop"/> over the last <paramref name="dropSeconds"/>; else <see cref="None"/>.
	/// </summary>
	public int Air( double now, double z, double maxRise, double limitSeconds, double dropSeconds, double minDrop )
	{
		if ( _airSince < 0 )
		{
			_airSince = now;
			_count = 0;
		}

		_time[_next] = now;
		_z[_next] = z;
		_next = (_next + 1) % MostSamples;
		if ( _count < MostSamples ) _count++;
		Seconds = now - _airSince;
		Rise = z - _footZ;
		Drop = 0.0;
		if ( Rise > maxRise ) return Rose;
		if ( Seconds < limitSeconds ) return None;
		var then = ZAt( now - dropSeconds );
		Drop = then - z;
		return Drop < minDrop ? Hovered : None;
	}

	// The height at about that time (the oldest sample not newer than it)
	double ZAt( double time )
	{
		var z = _z[(_next - 1 + MostSamples) % MostSamples];
		for ( int back = 0; back < _count; back++ )
		{
			var i = (_next - 1 - back + MostSamples * 2) % MostSamples;
			z = _z[i];
			if ( _time[i] <= time ) break;
		}

		return z;
	}
}

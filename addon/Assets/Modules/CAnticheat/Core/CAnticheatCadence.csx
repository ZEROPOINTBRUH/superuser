/// <summary>
/// How a moving player's updates arrive (fake lag, as GrimAC's negative timer and NoCheatPlus's packet counts see
/// it): a client that holds its movement back and then sends it at once shows on the host as the player standing
/// still for a moment and then jumping ahead to where they would have been. Counts such stalls over a window; honest
/// connections stall now and then, a fake-lag cheat does it all the time.
/// Fed with every host frame's position of the player.
/// </summary>
public sealed class CAnticheatCadence
{
	const int MostStalls = 64;

	double _changedAt = -1;
	double _speed;
	double _x;
	double _y;
	double _z;
	double[] _stalls = new double[MostStalls];
	int _next;
	int _count;

	/// <summary>The length (s) and catch-up (units) of the last stall <see cref="Step"/> reported.</summary>
	public double StallSeconds { get; private set; }
	public double CatchUp { get; private set; }

	/// <summary>Forgets the past (a respawn, a seat, a grace).</summary>
	public void Reset()
	{
		_changedAt = -1.0;
		_count = 0;
		_speed = 0.0;
	}

	/// <summary>
	/// One host frame at (x, y, z). True when the position just moved again after standing still for at least
	/// <paramref name="stall"/> seconds while the player had been moving at <paramref name="moving"/> units/s or more,
	/// and jumped at least half of what that speed covers in the stall (it caught up).
	/// </summary>
	public bool Step( double now, double x, double y, double z, double stall, double moving )
	{
		if ( _changedAt < 0 )
		{
			Set( now, x, y, z, 0 );
			return false;
		}

		var dx = x - _x;
		var dy = y - _y;
		var dz = z - _z;
		var step = Math.Sqrt( dx * dx + dy * dy + dz * dz );
		if ( step < 0.01 ) return false;
		var gap = now - _changedAt;
		var before = _speed;
		Set( now, x, y, z, gap > 0 ? step / gap : 0 );
		if ( gap < stall || before < moving || step < before * gap * 0.5 ) return false;
		StallSeconds = gap;
		CatchUp = step;
		_stalls[_next] = now;
		_next = (_next + 1) % MostStalls;
		if ( _count < MostStalls ) _count++;
		return true;
	}

	void Set( double now, double x, double y, double z, double speed )
	{
		_changedAt = now;
		_x = x;
		_y = y;
		_z = z;
		// Short steps between frames are noisy; keep the speed of the moving updates only
		if ( speed > 0 ) _speed = speed;
	}

	/// <summary>Stalls that ended since <paramref name="since"/>.</summary>
	public int StallsSince( double since )
	{
		var n = 0;
		for ( int back = 0; back < _count; back++ )
			if ( _stalls[(_next - 1 - back + MostStalls * 2) % MostStalls] >= since ) n++;
		return n;
	}
}

/// <summary>
/// One player's recent past as the host saw it, for checks and evidence. Three fixed rings, made once per player and
/// overwritten oldest first (nothing is allocated after that):
/// ticks (every host frame, at most 100 a second: time, feet position, eye pitch and yaw, on the ground) for the last 5 s or more;
/// samples (every <see cref="SampleSeconds"/>: the same) for the last ~40 s, the evidence trail;
/// fires (each weapon attack the host heard, and each hit the player's machine claimed: origin, direction, where it hit,
/// whom, damage, head).
/// Readers index from the newest (back 0) to the oldest (back Count - 1). Times are seconds on the host's clock.
/// </summary>
public sealed class CAnticheatHistory
{
	public const int MostTicks = 512;
	public const int MostSamples = 160;
	public const int MostFires = 128;
	public const double SampleSeconds = 0.25;

	// Ticks
	double[] _tTime = new double[MostTicks];
	float[] _tX = new float[MostTicks];
	float[] _tY = new float[MostTicks];
	float[] _tZ = new float[MostTicks];
	float[] _tPitch = new float[MostTicks];
	float[] _tYaw = new float[MostTicks];
	bool[] _tGround = new bool[MostTicks];
	int _tNext;
	int _tCount;

	// Samples
	double[] _sTime = new double[MostSamples];
	float[] _sX = new float[MostSamples];
	float[] _sY = new float[MostSamples];
	float[] _sZ = new float[MostSamples];
	float[] _sPitch = new float[MostSamples];
	float[] _sYaw = new float[MostSamples];
	int _sNext;
	int _sCount;

	// Fires
	double[] _fTime = new double[MostFires];
	bool[] _fHit = new bool[MostFires];
	string[] _fWeapon = new string[MostFires];
	string[] _fVictim = new string[MostFires];
	float[] _fOX = new float[MostFires];
	float[] _fOY = new float[MostFires];
	float[] _fOZ = new float[MostFires];
	float[] _fDX = new float[MostFires];
	float[] _fDY = new float[MostFires];
	float[] _fDZ = new float[MostFires];
	float[] _fHX = new float[MostFires];
	float[] _fHY = new float[MostFires];
	float[] _fHZ = new float[MostFires];
	float[] _fDamage = new float[MostFires];
	bool[] _fHead = new bool[MostFires];
	int _fNext;
	int _fCount;

	/// <summary>When the last tick was recorded; negative before the first.</summary>
	public double TickedAt { get; private set; } = -1;

	/// <summary>
	/// Until when (host clock) the player's movement is explained by something that moved them (an explosion, CAnticheat
	/// putting them back): every movement check leaves them alone until then. Negative when nothing did.
	/// </summary>
	public double ExcusedUntil { get; private set; } = -1;

	/// <summary>Something moved the player: movement checks leave them alone until <paramref name="until"/> (the later time wins).</summary>
	public void Excuse( double until )
	{
		if ( until > ExcusedUntil ) ExcusedUntil = until;
	}

	// ---- Blasts: excused only when one visibly threw the player

	/// <summary>Seconds after a blast its throw may show in the player's movement (their machine moves them: ping included).</summary>
	public const double ThrowWindow = 0.75;
	// Speeds are measured over at least this long (host positions are interpolated, single frames are noisy)
	const double SpanSeconds = 0.1;
	// Share of Sandbox's knockback the speed change along it must reach (gravity, lag and interpolation eat the rest)
	const double ThrowShare = 0.4;
	// Sandbox's world gravity (units/s²): an airborne player's fall isn't counted against the throw
	const double Gravity = 800;
	// Sandbox's knockback: 900 units/s at the blast, falling to 300 at 512 units and beyond (Player.GetExplosionKnockback)
	const double KnockNear = 900;
	const double KnockFar = 300;
	const double KnockFalloff = 512;

	double _blastAt = -1;
	float _blastX;
	float _blastY;
	float _blastZ;

	/// <summary>
	/// A blast at (x, y, z) went off at <paramref name="time"/> with the player in its reach: <see cref="Thrown"/> excuses
	/// them only once their movement shows its knockback. The latest blast wins.
	/// </summary>
	public void Blasted( double time, float x, float y, float z )
	{
		_blastAt = time;
		_blastX = x;
		_blastY = y;
		_blastZ = z;
	}

	/// <summary>
	/// Whether the latest blast visibly threw the player: within <see cref="ThrowWindow"/> their speed changed along
	/// Sandbox's knockback (away from the blast and up) by a fair share of its strength. When it did, movement checks
	/// leave them alone for <paramref name="excuseSeconds"/> from the throw. The blast is forgotten once seen or its
	/// window passed; the ticks are read, so a late look still sees it.
	/// </summary>
	public bool Thrown( double now, double excuseSeconds )
	{
		if ( _blastAt < 0 ) return false;
		var at = ThrowAt();
		if ( at >= 0 ) Excuse( at + excuseSeconds );
		if ( at >= 0 || now - _blastAt > ThrowWindow ) _blastAt = -1.0;
		return at >= 0;
	}

	// When the knockback showed (host clock), or -1
	double ThrowAt()
	{
		var start = TickAt( _blastAt );
		var before = start < 0 ? -1 : TickAt( _tTime[TickIndex( start )] - SpanSeconds );
		if ( start < 0 || before < 0 || before == start ) return -1;
		var s = TickIndex( start );
		var b = TickIndex( before );
		var span = _tTime[s] - _tTime[b];
		var vx = (_tX[s] - _tX[b]) / span;
		var vy = (_tY[s] - _tY[b]) / span;
		var vz = (_tZ[s] - _tZ[b]) / span;
		// Knockback direction and strength from where the player stood (Sandbox measures from the feet)
		double ox = _tX[s] - _blastX;
		double oy = _tY[s] - _blastY;
		double oz = _tZ[s] - _blastZ;
		var distance = Length( ox, oy, oz );
		double dx = 0;
		double dy = 0;
		double dz = 1;
		if ( distance > 0.001 )
		{
			dx = ox / distance;
			dy = oy / distance;
			dz = oz / distance + 1;
		}

		var norm = Length( dx, dy, dz );
		if ( norm < 0.001 ) return -1;
		var strength = KnockFar + (KnockNear - KnockFar) * Math.Max( 0.0, 1.0 - distance / KnockFalloff );
		var need = ThrowShare * strength * norm;
		for ( int back = start - 1; back >= 0; back-- )
		{
			var i = TickIndex( back );
			if ( _tTime[i] - _blastAt > ThrowWindow ) break;
			var older = TickAt( _tTime[i] - SpanSeconds );
			if ( older < 0 || older <= back ) continue;
			var o = TickIndex( older );
			var dt = _tTime[i] - _tTime[o];
			var fall = _tGround[i] ? 0.0 : Gravity * (_tTime[i] - _tTime[s]);
			var gain = ((_tX[i] - _tX[o]) / dt - vx) * dx + ((_tY[i] - _tY[o]) / dt - vy) * dy + ((_tZ[i] - _tZ[o]) / dt - vz + fall) * dz;
			if ( gain >= need ) return _tTime[i];
		}

		return -1;
	}

	/// <summary>Results of <see cref="Seek"/>.</summary>
	public float SeekX { get; private set; }
	public float SeekY { get; private set; }
	public float SeekZ { get; private set; }
	public float SeekPitch { get; private set; }
	public float SeekYaw { get; private set; }

	// ---- Writing

	/// <summary>Records one host frame (and a trail sample when one is due).</summary>
	public void Tick( double time, float x, float y, float z, float pitch, float yaw, bool grounded )
	{
		_tTime[_tNext] = time;
		_tX[_tNext] = x;
		_tY[_tNext] = y;
		_tZ[_tNext] = z;
		_tPitch[_tNext] = pitch;
		_tYaw[_tNext] = yaw;
		_tGround[_tNext] = grounded;
		_tNext = (_tNext + 1) % MostTicks;
		if ( _tCount < MostTicks ) _tCount++;
		TickedAt = time;
		if ( _sCount > 0 && time - _sTime[(_sNext - 1 + MostSamples) % MostSamples] < SampleSeconds ) return;
		_sTime[_sNext] = time;
		_sX[_sNext] = x;
		_sY[_sNext] = y;
		_sZ[_sNext] = z;
		_sPitch[_sNext] = pitch;
		_sYaw[_sNext] = yaw;
		_sNext = (_sNext + 1) % MostSamples;
		if ( _sCount < MostSamples ) _sCount++;
	}

	/// <summary>
	/// Records a fire: an attack the host heard (<paramref name="hit"/> false: origin and direction are the synced eyes)
	/// or a hit claimed by the player's machine (origin as claimed, direction from it to <paramref name="hx"/>…,
	/// <paramref name="victim"/> the name of what was hit).
	/// </summary>
	public void Fire( double time, bool hit, string weapon, float ox, float oy, float oz, float dx, float dy, float dz, string victim, float hx, float hy, float hz, float damage, bool head )
	{
		var i = _fNext;
		_fTime[i] = time;
		_fHit[i] = hit;
		_fWeapon[i] = weapon ?? "";
		_fVictim[i] = victim ?? "";
		_fOX[i] = ox;
		_fOY[i] = oy;
		_fOZ[i] = oz;
		_fDX[i] = dx;
		_fDY[i] = dy;
		_fDZ[i] = dz;
		_fHX[i] = hx;
		_fHY[i] = hy;
		_fHZ[i] = hz;
		_fDamage[i] = damage;
		_fHead[i] = head;
		_fNext = (_fNext + 1) % MostFires;
		if ( _fCount < MostFires ) _fCount++;
	}

	// ---- Ticks, newest first

	public int Ticks => _tCount;

	int TickIndex( int back ) => (_tNext - 1 - back + MostTicks * 2) % MostTicks;

	public double TickTime( int back ) => _tTime[TickIndex( back )];
	public float TickX( int back ) => _tX[TickIndex( back )];
	public float TickY( int back ) => _tY[TickIndex( back )];
	public float TickZ( int back ) => _tZ[TickIndex( back )];
	public float TickPitch( int back ) => _tPitch[TickIndex( back )];
	public float TickYaw( int back ) => _tYaw[TickIndex( back )];
	public bool TickGrounded( int back ) => _tGround[TickIndex( back )];

	/// <summary>The newest tick at or before <paramref name="time"/> (its back index), or -1 when the ring starts later.</summary>
	public int TickAt( double time )
	{
		// The ring is in time order (newest at back 0): a binary search, at most log2(MostTicks) steps
		if ( _tCount == 0 || _tTime[TickIndex( _tCount - 1 )] > time ) return -1;
		int low = 0;
		int high = _tCount - 1;
		while ( low < high )
		{
			var middle = (low + high) / 2;
			if ( _tTime[TickIndex( middle )] <= time ) high = middle;
			else low = middle + 1;
		}

		return low;
	}

	/// <summary>
	/// The longest time (s) between <paramref name="from"/> and <paramref name="to"/> the player stayed at exactly the
	/// same spot off the ground from one tick to the next. Nobody hangs still in the air: it is their updates stalling
	/// (their machine hitched), and the moves that follow are a catch-up, not a jump (VM 2026-12-06, honest run: a 2.3 s
	/// hitch at the top of a jump read as a 2.7 s hover and a +428 units/s mid-air kick).
	/// </summary>
	public double AirStill( double from, double to )
	{
		var longest = 0.0;
		var run = 0.0;
		for ( int back = 1; back < _tCount; back++ )
		{
			var newer = TickIndex( back - 1 );
			var older = TickIndex( back );
			if ( _tTime[newer] > to ) continue;
			if ( _tTime[older] < from ) break;
			if ( !_tGround[newer] && !_tGround[older] && _tX[newer] == _tX[older] && _tY[newer] == _tY[older] && _tZ[newer] == _tZ[older] )
			{
				run += _tTime[newer] - _tTime[older];
				if ( run > longest ) longest = run;
			}
			else run = 0.0;
		}

		return longest;
	}

	/// <summary>
	/// Where the player was at <paramref name="time"/>, between the two ticks around it, into <see cref="SeekX"/> and
	/// the others; false (nothing set) when the time is older than the ring or newer than the last tick.
	/// </summary>
	public bool Seek( double time )
	{
		var back = TickAt( time );
		if ( back < 0 || (back == 0 && time > TickedAt) ) return false;
		var a = TickIndex( back );
		var b = back == 0 ? a : TickIndex( back - 1 );
		var span = _tTime[b] - _tTime[a];
		var f = span <= 0 ? 0f : (float)((time - _tTime[a]) / span);
		SeekX = _tX[a] + (_tX[b] - _tX[a]) * f;
		SeekY = _tY[a] + (_tY[b] - _tY[a]) * f;
		SeekZ = _tZ[a] + (_tZ[b] - _tZ[a]) * f;
		SeekPitch = _tPitch[a] + (_tPitch[b] - _tPitch[a]) * f;
		SeekYaw = _tYaw[a] + Turn( _tYaw[a], _tYaw[b] ) * f;
		return true;
	}

	/// <summary>The signed shortest turn from yaw <paramref name="from"/> to <paramref name="to"/> (degrees).</summary>
	public static float Turn( float from, float to )
	{
		var d = (to - from) % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d < -180f ) d += 360f;
		return d;
	}

	/// <summary>
	/// How far a point was from the player's body (an upright cylinder of <paramref name="radius"/> and
	/// <paramref name="height"/> standing on the recorded feet) at its closest between <paramref name="from"/> and
	/// <paramref name="to"/>: 0 when inside it at some tick, <see cref="NoGap"/> when no tick falls in the window.
	/// </summary>
	public double Gap( double from, double to, float x, float y, float z, float radius, float height )
	{
		var best = NoGap;
		for ( int back = 0; back < _tCount; back++ )
		{
			var at = TickIndex( back );
			if ( _tTime[at] > to ) continue;
			if ( _tTime[at] < from ) break;
			var gap = BodyGap( _tX[at], _tY[at], _tZ[at], x, y, z, radius, height );
			if ( gap < best ) best = gap;
			if ( best <= 0 ) break;
		}

		return best;
	}

	/// <summary>How many seconds before <paramref name="now"/> the point last touched the body (as in <see cref="Gap"/>), or -1 when never in the ring.</summary>
	public double TouchedAgo( double now, float x, float y, float z, float radius, float height )
	{
		for ( int back = 0; back < _tCount; back++ )
		{
			var at = TickIndex( back );
			if ( BodyGap( _tX[at], _tY[at], _tZ[at], x, y, z, radius, height ) <= 0 ) return now - _tTime[at];
		}

		return -1;
	}

	public const double NoGap = 1000000;

	/// <summary>The distance from a point to an upright cylinder standing at (fx, fy, fz); 0 inside.</summary>
	public static double BodyGap( float fx, float fy, float fz, float x, float y, float z, float radius, float height )
	{
		var across = Math.Max( 0.0, Math.Sqrt( (x - fx) * (x - fx) + (y - fy) * (y - fy) ) - radius );
		double up = 0.0;
		if ( z < fz ) up = fz - z;
		else if ( z > fz + height ) up = z - fz - height;
		return Math.Sqrt( across * across + up * up );
	}

	// ---- Fires, newest first

	public int Fires => _fCount;

	int FireIndex( int back ) => (_fNext - 1 - back + MostFires * 2) % MostFires;

	public double FireTime( int back ) => _fTime[FireIndex( back )];
	public bool FireHit( int back ) => _fHit[FireIndex( back )];
	public string FireWeapon( int back ) => _fWeapon[FireIndex( back )];
	public string FireVictim( int back ) => _fVictim[FireIndex( back )];
	public float FireOriginX( int back ) => _fOX[FireIndex( back )];
	public float FireOriginY( int back ) => _fOY[FireIndex( back )];
	public float FireOriginZ( int back ) => _fOZ[FireIndex( back )];
	public float FireDirX( int back ) => _fDX[FireIndex( back )];
	public float FireDirY( int back ) => _fDY[FireIndex( back )];
	public float FireDirZ( int back ) => _fDZ[FireIndex( back )];
	public float FireHitX( int back ) => _fHX[FireIndex( back )];
	public float FireHitY( int back ) => _fHY[FireIndex( back )];
	public float FireHitZ( int back ) => _fHZ[FireIndex( back )];
	public float FireDamage( int back ) => _fDamage[FireIndex( back )];
	public bool FireHead( int back ) => _fHead[FireIndex( back )];

	// ---- Evidence

	/// <summary>
	/// The trail for a flag: the last <paramref name="seconds"/> before <paramref name="now"/>, oldest first, times
	/// relative to now: {"seconds","samples":[[t,x,y,z,pitch,yaw],…],"shots":[[t,victim,distance],…]} (shots are the claimed hits).
	/// </summary>
	public JsonObject Bundle( double now, double seconds )
	{
		var samples = new JsonArray();
		for ( int i = 0; i < _sCount; i++ )
		{
			var at = (_sNext - _sCount + i + MostSamples) % MostSamples;
			var ago = _sTime[at] - now;
			if ( ago < -seconds ) continue;
			samples.Add( Row( ago, _sX[at], _sY[at], _sZ[at], _sPitch[at], _sYaw[at] ) );
		}

		var shots = new JsonArray();
		for ( int back = _fCount - 1; back >= 0; back-- )
		{
			var at = FireIndex( back );
			var ago = _fTime[at] - now;
			if ( ago < -seconds || !_fHit[at] ) continue;
			var row = new JsonArray();
			row.Add( JsonValue.Create( Round( ago, 100.0 ) ) );
			row.Add( JsonValue.Create( _fVictim[at] ) );
			row.Add( JsonValue.Create( Round( Length( _fHX[at] - _fOX[at], _fHY[at] - _fOY[at], _fHZ[at] - _fOZ[at] ), 10.0 ) ) );
			shots.Add( row );
		}

		var bundle = new JsonObject();
		bundle["seconds"] = JsonValue.Create( seconds );
		bundle["samples"] = samples;
		bundle["shots"] = shots;
		return bundle;
	}

	/// <summary>
	/// Every tick and fire between <paramref name="from"/> and <paramref name="to"/>, oldest first, times relative to
	/// <paramref name="to"/>: {"ticks":[[t,x,y,z,pitch,yaw,ground],…],"fires":[[t,hit,weapon,ox,oy,oz,dx,dy,dz,victim,hx,hy,hz,damage,head],…]}.
	/// </summary>
	public JsonObject Window( double from, double to )
	{
		var ticks = new JsonArray();
		for ( int back = _tCount - 1; back >= 0; back-- )
		{
			var at = TickIndex( back );
			if ( _tTime[at] < from || _tTime[at] > to ) continue;
			var row = Row( _tTime[at] - to, _tX[at], _tY[at], _tZ[at], _tPitch[at], _tYaw[at] );
			row.Add( JsonValue.Create( _tGround[at] ? 1 : 0 ) );
			ticks.Add( row );
		}

		var fires = new JsonArray();
		for ( int back = _fCount - 1; back >= 0; back-- )
		{
			var at = FireIndex( back );
			if ( _fTime[at] < from || _fTime[at] > to ) continue;
			fires.Add( FireRow( at, to ) );
		}

		var window = new JsonObject();
		window["ticks"] = ticks;
		window["fires"] = fires;
		return window;
	}

	JsonArray FireRow( int at, double to )
	{
		var row = new JsonArray();
		row.Add( JsonValue.Create( Round( _fTime[at] - to, 1000.0 ) ) );
		row.Add( JsonValue.Create( _fHit[at] ? 1 : 0 ) );
		row.Add( JsonValue.Create( _fWeapon[at] ) );
		row.Add( JsonValue.Create( Round( _fOX[at], 10.0 ) ) );
		row.Add( JsonValue.Create( Round( _fOY[at], 10.0 ) ) );
		row.Add( JsonValue.Create( Round( _fOZ[at], 10.0 ) ) );
		row.Add( JsonValue.Create( Round( _fDX[at], 10000.0 ) ) );
		row.Add( JsonValue.Create( Round( _fDY[at], 10000.0 ) ) );
		row.Add( JsonValue.Create( Round( _fDZ[at], 10000.0 ) ) );
		row.Add( JsonValue.Create( _fVictim[at] ) );
		row.Add( JsonValue.Create( Round( _fHX[at], 10.0 ) ) );
		row.Add( JsonValue.Create( Round( _fHY[at], 10.0 ) ) );
		row.Add( JsonValue.Create( Round( _fHZ[at], 10.0 ) ) );
		row.Add( JsonValue.Create( Round( _fDamage[at], 10.0 ) ) );
		row.Add( JsonValue.Create( _fHead[at] ? 1 : 0 ) );
		return row;
	}

	static JsonArray Row( double ago, float x, float y, float z, float pitch, float yaw )
	{
		var row = new JsonArray();
		row.Add( JsonValue.Create( Round( ago, 1000.0 ) ) );
		row.Add( JsonValue.Create( Round( x, 10.0 ) ) );
		row.Add( JsonValue.Create( Round( y, 10.0 ) ) );
		row.Add( JsonValue.Create( Round( z, 10.0 ) ) );
		row.Add( JsonValue.Create( Round( pitch, 10.0 ) ) );
		row.Add( JsonValue.Create( Round( yaw, 10.0 ) ) );
		return row;
	}

	public static double Length( double x, double y, double z ) => Math.Sqrt( x * x + y * y + z * z );

	static double Round( double value, double scale ) => Math.Round( value * scale ) / scale;
}

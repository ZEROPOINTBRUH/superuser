/// <summary>
/// Angles for the aim checks, in degrees, on the engine's axes (x forward, y left, z up; pitch positive looks down,
/// yaw turns left). Plain numbers in and out so every rule can be tested without the engine.
/// </summary>
public static class CAnticheatAim
{
	const double Radians = 0.017453292519943295;

	/// <summary>The angle between the views (pitch, yaw) <paramref name="p1"/>,<paramref name="y1"/> and <paramref name="p2"/>,<paramref name="y2"/>.</summary>
	public static double Between( double p1, double y1, double p2, double y2 )
	{
		var c1 = Math.Cos( p1 * Radians );
		var c2 = Math.Cos( p2 * Radians );
		var ax = c1 * Math.Cos( y1 * Radians );
		var ay = c1 * Math.Sin( y1 * Radians );
		var az = -Math.Sin( p1 * Radians );
		var bx = c2 * Math.Cos( y2 * Radians );
		var by = c2 * Math.Sin( y2 * Radians );
		var bz = -Math.Sin( p2 * Radians );
		return Gap( ax, ay, az, bx, by, bz );
	}

	/// <summary>The angle between two directions (any length, not zero).</summary>
	public static double Gap( double ax, double ay, double az, double bx, double by, double bz )
	{
		var cx = ay * bz - az * by;
		var cy = az * bx - ax * bz;
		var cz = ax * by - ay * bx;
		var cross = Math.Sqrt( cx * cx + cy * cy + cz * cz );
		var dot = ax * bx + ay * by + az * bz;
		return Math.Atan2( cross, dot ) / Radians;
	}

	/// <summary>The pitch that looks along the direction.</summary>
	public static double PitchOf( double x, double y, double z )
	{
		var flat = Math.Sqrt( x * x + y * y );
		return -Math.Atan2( z, flat ) / Radians;
	}

	/// <summary>The yaw that looks along the direction (0 when it is straight up or down).</summary>
	public static double YawOf( double x, double y ) => x == 0 && y == 0 ? 0 : Math.Atan2( y, x ) / Radians;

	/// <summary>
	/// The smallest angle from the view (<paramref name="p"/>, <paramref name="y"/>) to the turn from view 1 to view 2
	/// (the eyes passing between two samples): 0 when the eyes swept across it.
	/// </summary>
	public static double ToTurn( double p, double y, double p1, double y1, double p2, double y2 )
	{
		var cd = Math.Cos( p * Radians );
		var dx = cd * Math.Cos( y * Radians );
		var dy = cd * Math.Sin( y * Radians );
		var dz = -Math.Sin( p * Radians );
		var c1 = Math.Cos( p1 * Radians );
		var ax = c1 * Math.Cos( y1 * Radians );
		var ay = c1 * Math.Sin( y1 * Radians );
		var az = -Math.Sin( p1 * Radians );
		var c2 = Math.Cos( p2 * Radians );
		var ex = c2 * Math.Cos( y2 * Radians ) - ax;
		var ey = c2 * Math.Sin( y2 * Radians ) - ay;
		var ez = -Math.Sin( p2 * Radians ) - az;
		var length = ex * ex + ey * ey + ez * ez;
		var s = length <= 0 ? 0 : ((dx - ax) * ex + (dy - ay) * ey + (dz - az) * ez) / length;
		s = s < 0 ? 0 : (s > 1 ? 1 : s);
		return Gap( dx, dy, dz, ax + s * ex, ay + s * ey, az + s * ez );
	}

	/// <summary>
	/// How far (degrees) the view from the eye at (<paramref name="ex"/>, <paramref name="ey"/>, <paramref name="ez"/>)
	/// passes beside a standing body: an upright cylinder of <paramref name="radius"/> from the feet
	/// (<paramref name="fx"/>, <paramref name="fy"/>, <paramref name="fz"/>) up <paramref name="height"/> units. 0 when the
	/// view meets it, 180 when the body is behind the eye.
	/// </summary>
	public static double Beside( double ex, double ey, double ez, double p, double y, double fx, double fy, double fz, double radius, double height )
	{
		var cp = Math.Cos( p * Radians );
		var dx = cp * Math.Cos( y * Radians );
		var dy = cp * Math.Sin( y * Radians );
		var dz = -Math.Sin( p * Radians );
		var ox = fx - ex;
		var oy = fy - ey;
		// The body's axis point nearest the view, at the height the view crosses its horizontal distance
		var along = ox * dx + oy * dy;
		if ( along <= 0 ) return 180;
		var flat = Math.Sqrt( dx * dx + dy * dy );
		var reach = flat <= 0.000001 ? 0 : along / (flat * flat);
		var hz = ez + dz * reach - fz;
		hz = hz < 0 ? 0 : (hz > height ? height : hz);
		var tx = ox;
		var ty = oy;
		var tz = fz + hz - ez;
		var distance = Math.Sqrt( tx * tx + ty * ty + tz * tz );
		if ( distance <= radius ) return 0;
		var off = Gap( dx, dy, dz, tx, ty, tz );
		var half = Math.Asin( radius / distance ) / Radians;
		return off <= half ? 0 : off - half;
	}
}

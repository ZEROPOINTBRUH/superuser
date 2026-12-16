/// <summary>Box and polygon-slab tests for areas. Engine-free.</summary>
public static class SuperuserAreasShape
{
	public static bool Box( float x, float y, float z, float minX, float minY, float minZ, float maxX, float maxY, float maxZ )
		=> x >= minX && x <= maxX && y >= minY && y <= maxY && z >= minZ && z <= maxZ;

	/// <summary>Point in polygon on X/Y, and between <paramref name="z0"/> and <paramref name="z1"/>.</summary>
	public static bool Polygon( float x, float y, float z, float z0, float z1, List<float> xs, List<float> ys )
	{
		if ( z < z0 || z > z1 || xs is null || ys is null || xs.Count < 3 || xs.Count != ys.Count ) return false;
		var inside = false;
		for ( int i = 0, j = xs.Count - 1; i < xs.Count; j = i++ )
		{
			var intersect = ((ys[i] > y) != (ys[j] > y)) && (x < (xs[j] - xs[i]) * (y - ys[i]) / ((ys[j] - ys[i]) == 0f ? 0.0001f : (ys[j] - ys[i])) + xs[i]);
			if ( intersect ) inside = !inside;
		}
		return inside;
	}
}

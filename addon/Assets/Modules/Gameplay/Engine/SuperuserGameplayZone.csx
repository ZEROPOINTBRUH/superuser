/// <summary>A simple polygon extruded from just below its lowest point to Height above its highest.</summary>
public sealed class SuperuserGameplayZone
{
	public const int MaxPoints = 32;
	public string Name { get; set; }
	public string Colour { get; set; } = "#39DCAC";
	public int Height { get; set; } = 256;
	public List<Vector3> Points { get; private set; } = new List<Vector3>();
	public Vector3 Low { get; private set; }
	public Vector3 High { get; private set; }

	public void Bounds()
	{
		if ( Points.Count == 0 ) return;
		var low = Points[0];
		var high = low;
		foreach ( var p in Points )
		{
			low = new Vector3( MathF.Min( low.x, p.x ), MathF.Min( low.y, p.y ), MathF.Min( low.z, p.z ) );
			high = new Vector3( MathF.Max( high.x, p.x ), MathF.Max( high.y, p.y ), MathF.Max( high.z, p.z ) );
		}
		Low = low - Vector3.Up * 8f;
		High = high + Vector3.Up * Height;
	}

	static double Side( Vector3 a, Vector3 b, Vector3 c )
		=> (double)(b.x - a.x) * (c.y - a.y) - (double)(b.y - a.y) * (c.x - a.x);

	static bool Crosses( Vector3 a, Vector3 b, Vector3 c, Vector3 d )
	{
		if ( MathF.Max( a.x, b.x ) < MathF.Min( c.x, d.x ) || MathF.Min( a.x, b.x ) > MathF.Max( c.x, d.x ) ) return false;
		if ( MathF.Max( a.y, b.y ) < MathF.Min( c.y, d.y ) || MathF.Min( a.y, b.y ) > MathF.Max( c.y, d.y ) ) return false;
		return Side( a, b, c ) * Side( a, b, d ) <= 0.0 && Side( c, d, a ) * Side( c, d, b ) <= 0.0;
	}

	public string Problem()
	{
		var n = Points.Count;
		if ( n < 3 || n > MaxPoints ) return $"Place 3 to {MaxPoints} points.";
		for ( int i = 0; i < n; i++ )
		{
			var a = Points[i];
			var b = Points[(i + 1) % n];
			if ( Side( a, b, Points[(i + 2) % n] ) == 0.0 ) return "Remove duplicate points or corners on a straight line.";
			for ( int j = i + 2; j < n; j++ )
			{
				if ( i == 0 && j == n - 1 ) continue;
				if ( Crosses( a, b, Points[j], Points[(j + 1) % n] ) ) return "The outline crosses itself. Undo the last point and try again.";
			}
		}
		return null;
	}

	// Segment vs box on the two box axes and the segment normal. If no edge touches,
	// the entire box is inside or outside; test its bottom-left corner by ray crossing.
	public bool Overlaps( Vector3 min, Vector3 max )
	{
		if ( min.z > High.z || max.z < Low.z || min.x > High.x || max.x < Low.x || min.y > High.y || max.y < Low.y ) return false;
		var inside = false;
		var a = Points[Points.Count - 1];
		foreach ( var b in Points )
		{
			if ( (a.y > min.y) != (b.y > min.y) && (Side( a, b, min ) > 0.0) == (b.y > a.y) ) inside = !inside;
			if ( MathF.Max( a.x, b.x ) >= min.x && MathF.Min( a.x, b.x ) <= max.x && MathF.Max( a.y, b.y ) >= min.y && MathF.Min( a.y, b.y ) <= max.y )
			{
				var centre = (min + max) * 0.5f;
				var half = (max - min) * 0.5f;
				if ( Math.Abs( Side( a, b, centre ) ) <= MathF.Abs( b.x - a.x ) * half.y + MathF.Abs( b.y - a.y ) * half.x ) return true;
			}
			a = b;
		}
		return inside;
	}

	public JsonObject Pack()
	{
		var data = new JsonObject();
		data["name"] = JsonValue.Create( Name );
		data["colour"] = JsonValue.Create( Colour );
		data["height"] = JsonValue.Create( Height );
		var vertices = new JsonArray();
		foreach ( var p in Points )
		{
			vertices.Add( JsonValue.Create( (int)p.x ) );
			vertices.Add( JsonValue.Create( (int)p.y ) );
			vertices.Add( JsonValue.Create( (int)p.z ) );
		}
		data["points"] = vertices;
		return data;
	}

	public static SuperuserGameplayZone Read( JsonObject data )
	{
		var zone = new SuperuserGameplayZone();
		zone.Name = SuperuserJson.Text( data, "name", 32, "Zone" );
		zone.Colour = SuperuserJson.Text( data, "colour", 7, "Zone" );
		var height = SuperuserJson.Long( data, "height", "Zone" );
		if ( !SuperuserKey.IsValid( zone.Name ) || zone.Colour.Length != 7 || SuperuserPrefixColor.ParseHex( zone.Colour ) < 0.0 || height < 16 || height > 16384 ) throw new Exception( "Invalid zone settings." );
		zone.Height = (int)height;
		var values = SuperuserJson.Longs( data, "points", MaxPoints * 3, "Zone" );
		if ( values.Count % 3 != 0 ) throw new Exception( "Incomplete zone point." );
		for ( int i = 0; i < values.Count; i += 3 )
			zone.Points.Add( new Vector3( (float)values[i], (float)values[i + 1], (float)values[i + 2] ) );
		zone.Bounds();
		return zone;
	}
}

/// <summary>One player's independent live counts and placement bursts. A paste spends its entire cost at once.</summary>
public sealed class SuperuserGameplayBudget
{
	public const int Props = 0;
	public const int Entities = 1;
	public const int Blocks = 2;
	public const int Buttons = 3;
	public const int Ropes = 4;
	public const int Npcs = 5;
	public const int Vehicles = 6;
	public const int Lights = 7;
	public const int Kinds = 8;

	public int[] Live { get; private set; } = new int[Kinds];
	double[] _spent = new double[Kinds];
	double[] _last = new double[Kinds];

	public bool Fits( int kind, int count, int max ) => max < 0 || Live[kind] + count <= max;

	public bool Spend( int kind, int count, int rate, double now )
	{
		if ( rate < 0 || count == 0 ) return true;
		var elapsed = Math.Max( 0.0, now - _last[kind] );
		var cost = Math.Max( 0.0, _spent[kind] - elapsed * rate ) + count;
		if ( cost > rate ) return false;
		_spent[kind] = cost;
		_last[kind] = now;
		return true;
	}

	public void Track( int kind, int delta )
	{
		Live[kind] += delta;
		if ( kind == Buttons ) Live[Props] += delta;
	}

	/// <summary>Count serialized children too, before the engine expands prefabs. Reject excessive depth or malformed nodes.</summary>
	public static bool FitsDupe( JsonArray roots, int max )
	{
		if ( roots is null || roots.Count > max ) return false;
		var stack = new List<JsonArray> { roots };
		var remaining = max - roots.Count;
		while ( stack.Count > 0 )
		{
			var nodes = stack[stack.Count - 1];
			stack.RemoveAt( stack.Count - 1 );
			for ( int i = 0; i < nodes.Count; i++ )
			{
				var node = nodes[i] as JsonObject;
				if ( node is null ) return false;
				var children = node["Children"] as JsonArray;
				if ( children is null || children.Count == 0 ) continue;
				remaining -= children.Count;
				if ( remaining < 0 ) return false;
				stack.Add( children );
			}
		}
		return true;
	}
}

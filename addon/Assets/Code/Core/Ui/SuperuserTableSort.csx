/// <summary>
/// How a table orders its rows, engine-free: a stable bottom-up merge sort of row positions (at most
/// <see cref="SuperuserUiLimits.MostTableRows"/>) by one text key each, so rows with equal keys keep the owner's
/// order. Keys compare as numbers when both are whole numbers (with an optional minus), else as text ignoring case.
/// </summary>
public static class SuperuserTableSort
{
	/// <summary>The positions 0..keys.Count-1 in the order of their keys; <paramref name="descending"/> reverses it (ties keep the owner's order).</summary>
	public static List<int> Order( List<string> keys, bool descending )
	{
		var order = new List<int>();
		var count = Math.Min( keys.Count, SuperuserUiLimits.MostTableRows );
		for ( int i = 0; i < count; i++ ) order.Add( i );
		var scratch = new List<int>( order );
		// Bottom-up merge sort: runs of 1, 2, 4, … merged pairwise (no recursion; log2 of the most rows passes at most)
		for ( int width = 1; width < count; width *= 2 )
		{
			for ( int from = 0; from < count; from += width * 2 )
				Merge( keys, order, scratch, from, Math.Min( from + width, count ), Math.Min( from + width * 2, count ), descending );
		}
		return order;
	}

	// Merges the sorted runs order[from..middle) and order[middle..to) through scratch
	static void Merge( List<string> keys, List<int> order, List<int> scratch, int from, int middle, int to, bool descending )
	{
		var a = from;
		var b = middle;
		for ( int i = from; i < to; i++ )
		{
			var takeA = b >= to || (a < middle && Sign( Compare( keys[order[a]], keys[order[b]] ), descending ) <= 0);
			scratch[i] = takeA ? order[a++] : order[b++];
		}
		for ( int i = from; i < to; i++ ) order[i] = scratch[i];
	}

	static int Sign( int compared, bool descending ) => descending ? -compared : compared;

	/// <summary>Below 0 when <paramref name="a"/> sorts first, 0 when equal, above 0 when <paramref name="b"/> does.</summary>
	public static int Compare( string a, string b )
	{
		a = a ?? "";
		b = b ?? "";
		if ( IsWhole( a ) && IsWhole( b ) )
		{
			var negativeA = a[0] == '-';
			var negativeB = b[0] == '-';
			if ( negativeA != negativeB ) return negativeA ? -1 : 1;
			var digitsA = Digits( a );
			var digitsB = Digits( b );
			var byNumber = digitsA.Length != digitsB.Length ? digitsA.Length - digitsB.Length : string.CompareOrdinal( digitsA, digitsB );
			return negativeA ? -byNumber : byNumber;
		}
		return string.Compare( a, b, System.StringComparison.OrdinalIgnoreCase );
	}

	// The digits without a minus or leading zeros ("0" for zero)
	static string Digits( string text )
	{
		var start = text[0] == '-' ? 1 : 0;
		while ( start < text.Length - 1 && text[start] == '0' ) start++;
		return text.Substring( start );
	}

	static bool IsWhole( string text )
	{
		if ( text.Length == 0 || text.Length > 19 ) return false;
		var start = text[0] == '-' ? 1 : 0;
		if ( start == text.Length ) return false;
		for ( int i = start; i < text.Length; i++ )
			if ( text[i] < '0' || text[i] > '9' ) return false;
		return true;
	}
}

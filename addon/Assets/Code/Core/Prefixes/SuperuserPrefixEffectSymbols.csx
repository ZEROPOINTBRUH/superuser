/// <summary>
/// The named colours, the help for every input, output and placeholder, and "did you mean" suggestions. The checker,
/// the editor's help list and the reference page read from here, so they never disagree.
/// </summary>
public static class SuperuserPrefixEffectSymbols
{
	/// <summary>The World at War palette ^0 to ^7, then a few extra names.</summary>
	public const int ColorCount = 11;

	public static string ColorName( int index )
	{
		switch ( index )
		{
			case 0: return "black";
			case 1: return "red";
			case 2: return "green";
			case 3: return "yellow";
			case 4: return "blue";
			case 5: return "cyan";
			case 6: return "pink";
			case 7: return "white";
			case 8: return "orange";
			case 9: return "purple";
			default: return "gray";
		}
	}

	public static string ColorHex( int index )
	{
		switch ( index )
		{
			case 0: return "#000000";
			case 1: return "#FF3333";
			case 2: return "#00FF00";
			case 3: return "#FFFF00";
			case 4: return "#0000FF";
			case 5: return "#00FFFF";
			case 6: return "#FF5CFF";
			case 7: return "#FFFFFF";
			case 8: return "#FF8800";
			case 9: return "#9933FF";
			default: return "#888888";
		}
	}

	/// <summary>The packed colour with this name, or -1 when it isn't a colour name.</summary>
	public static double Color( string name )
	{
		for ( var index = 0; index < ColorCount; index++ )
			if ( ColorName( index ) == name ) return SuperuserPrefixColor.ParseHex( ColorHex( index ) );
		return -1;
	}

	/// <summary>The palette a prefix uses when it sets none: WaW's colour codes ^1 to ^5.</summary>
	public static List<string> DefaultPalette() => new List<string> { "#FF3333", "#00FF00", "#FFFF00", "#0000FF", "#00FFFF" };

	/// <summary>Inputs, outputs, placeholders and functions in the order the reference lists them (a new list).</summary>
	public static List<SuperuserPrefixEffectSymbol> All()
	{
		var all = new List<SuperuserPrefixEffectSymbol>
		{
			new SuperuserPrefixEffectSymbol( "input", "t", "Time in milliseconds. Every player sees the same value at the same moment.", "floor(t / 100)" ),
			new SuperuserPrefixEffectSymbol( "input", "i", "Which letter this is, starting at 0.", "i == 0" ),
			new SuperuserPrefixEffectSymbol( "input", "L", "How many letters this part has.", "i == L - 1" ),
			new SuperuserPrefixEffectSymbol( "input", "ch", "This letter, as text.", "ch == \"a\"" ),
			new SuperuserPrefixEffectSymbol( "input", "part", "Which part is drawing: \"tag\" or \"name\".", "part == \"name\"" ),
			new SuperuserPrefixEffectSymbol( "input", "text", "The whole text of this part.", "len(text)" ),
			new SuperuserPrefixEffectSymbol( "input", "palette", "The prefix's colors as a list. Indexes wrap around.", "palette[i]" ),
			new SuperuserPrefixEffectSymbol( "input", "seed", "A number fixed per player, for effects that differ between players.", "hash(i, seed)" ),
			new SuperuserPrefixEffectSymbol( "output", "color", "This letter's color. Starts white.", "color = red" ),
			new SuperuserPrefixEffectSymbol( "output", "alpha", "Opacity from 0 to 1. Starts at 1.", "alpha = wave(t, 1000)" ),
			new SuperuserPrefixEffectSymbol( "output", "char", "Replace this letter with other text.", "char = \"o\"" ),
			new SuperuserPrefixEffectSymbol( "output", "offset", "Push this letter, and every letter after it, right by this many letter widths.", "offset = 2" ),
			new SuperuserPrefixEffectSymbol( "output", "bold", "Draw this letter bold.", "bold = true" ),
			new SuperuserPrefixEffectSymbol( "output", "italic", "Draw this letter slanted.", "italic = i % 2 == 0" ),
			new SuperuserPrefixEffectSymbol( "output", "hidden", "Hide this letter.", "hidden = i > 3" ),
			new SuperuserPrefixEffectSymbol( "placeholder", "%name%", "The player's name.", "len(%name%)" ),
			new SuperuserPrefixEffectSymbol( "placeholder", "%prefix%", "The prefix's tag text.", "upper(%prefix%)" ),
		};
		for ( var id = 0; id < SuperuserPrefixEffectFunctions.Count; id++ )
			all.Add( new SuperuserPrefixEffectSymbol( "function", SuperuserPrefixEffectFunctions.Name( id ),
				SuperuserPrefixEffectFunctions.Help( id ), SuperuserPrefixEffectFunctions.Example( id ) ) );
		return all;
	}

	/// <summary>The closest candidate within two typos (a swapped pair counts as one), for "did you mean" hints; null if none.</summary>
	public static string Suggest( string name, List<string> candidates )
	{
		string best = null;
		var bestDistance = 3;
		foreach ( var candidate in candidates )
		{
			if ( Math.Abs( candidate.Length - name.Length ) >= bestDistance ) continue;
			var distance = Distance( name, candidate );
			if ( distance >= bestDistance ) continue;
			best = candidate;
			bestDistance = distance;
		}

		return best;
	}

	// Optimal string alignment distance, ignoring case. Callers keep the lengths within two of each other.
	static int Distance( string a, string b )
	{
		var table = new int[a.Length + 1, b.Length + 1];
		for ( var i = 0; i <= a.Length; i++ ) table[i, 0] = i;
		for ( var j = 0; j <= b.Length; j++ ) table[0, j] = j;
		for ( var i = 1; i <= a.Length; i++ )
		{
			for ( var j = 1; j <= b.Length; j++ )
			{
				var cost = Same( a[i - 1], b[j - 1] ) ? 0 : 1;
				table[i, j] = Math.Min( Math.Min( table[i - 1, j] + 1, table[i, j - 1] + 1 ), table[i - 1, j - 1] + cost );
				if ( i > 1 && j > 1 && Same( a[i - 1], b[j - 2] ) && Same( a[i - 2], b[j - 1] ) )
					table[i, j] = Math.Min( table[i, j], table[i - 2, j - 2] + 1 );
			}
		}

		return table[a.Length, b.Length];
	}

	static bool Same( char a, char b ) => char.ToLowerInvariant( a ) == char.ToLowerInvariant( b );
}

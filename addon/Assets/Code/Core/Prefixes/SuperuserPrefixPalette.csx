/// <summary>A prefix's colours as hex text and packed colours; scripts read it as <c>palette</c>. Empty means WaW's ^1 to ^5.</summary>
public sealed class SuperuserPrefixPalette
{
	public const int MaximumColors = 16;

	List<string> _hex = new List<string>();
	double[] _colors = new double[MaximumColors];

	/// <summary>How many colours scripts see (the default five when none were set).</summary>
	public int Count { get; private set; }

	/// <summary>
	/// Up to 16 hex colours (#rgb, #rrggbb, #rrggbbaa); stored lowercase as #rrggbb or #rrggbbaa. Throws on anything
	/// else. Null or empty gives the default palette.
	/// </summary>
	public SuperuserPrefixPalette( List<string> hex )
	{
		if ( hex is not null && hex.Count > MaximumColors ) throw new Exception( $"A palette holds at most {MaximumColors} colors." );
		var source = hex is null || hex.Count == 0 ? SuperuserPrefixEffectSymbols.DefaultPalette() : hex;
		foreach ( var text in source )
		{
			var color = SuperuserPrefixColor.ParseHex( text );
			if ( color < 0 ) throw new Exception( $"'{text}' isn't a hex color like #ff3333." );
			_colors[Count] = color;
			Count++;
			if ( hex is not null && hex.Count > 0 ) _hex.Add( SuperuserPrefixColor.ToHex( color ).ToLowerInvariant() );
		}
	}

	public double Color( int index ) => _colors[index];

	/// <summary>The colours as set (normalised), empty for the default palette (a copy).</summary>
	public List<string> Hex() => new List<string>( _hex );
}

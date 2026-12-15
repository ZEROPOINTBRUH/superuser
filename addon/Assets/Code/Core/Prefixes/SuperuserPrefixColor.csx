/// <summary>
/// Colours in effect scripts, packed into one double so a value is a number and copies without allocating: four
/// channels (red, green, blue, alpha) from 0 to 1, 13 bits each, far finer than any display. Never negative, so -1
/// can mean "not a colour".
/// </summary>
public static class SuperuserPrefixColor
{
	public const double Steps = 8191;
	public const double Base = 8192;

	/// <summary>Opaque white, every channel at 8191.</summary>
	public const double White = 4503599627370495.0;

	public static double Pack( double r, double g, double b, double a ) =>
		((Quantize( r ) * Base + Quantize( g )) * Base + Quantize( b )) * Base + Quantize( a );

	public static double Red( double color ) => Math.Floor( color / (Base * Base * Base) ) / Steps;

	public static double Green( double color ) => Math.Floor( color / (Base * Base) ) % Base / Steps;

	public static double Blue( double color ) => Math.Floor( color / Base ) % Base / Steps;

	public static double Alpha( double color ) => color % Base / Steps;

	/// <summary>#rgb, #rrggbb or #rrggbbaa (any case); -1 for anything else.</summary>
	public static double ParseHex( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text[0] != '#' ) return -1;
		var digits = text.Length - 1;
		if ( digits != 3 && digits != 6 && digits != 8 ) return -1;
		var bytes = new int[4];
		bytes[3] = 255;
		for ( var channel = 0; channel < (digits == 8 ? 4 : 3); channel++ )
		{
			var high = Digit( text, digits == 3 ? 1 + channel : 1 + channel * 2 );
			var low = digits == 3 ? high : Digit( text, 2 + channel * 2 );
			if ( high < 0 || low < 0 ) return -1;
			bytes[channel] = high * 16 + low;
		}

		return FromBytes( bytes[0], bytes[1], bytes[2], bytes[3] );
	}

	public static double FromBytes( double r, double g, double b, double a ) => Pack( r / 255, g / 255, b / 255, a / 255 );

	/// <summary>Hue in degrees (wraps), saturation and value from 0 to 1.</summary>
	public static double FromHsv( double hue, double saturation, double value )
	{
		hue = double.IsFinite( hue ) ? ((hue % 360) + 360) % 360 / 60 : 0;
		var v = Channel( value );
		var chroma = v * Channel( saturation );
		var x = chroma * (1 - Math.Abs( hue % 2 - 1 ));
		var m = v - chroma;
		var sector = (int)hue;
		if ( sector == 0 ) return Pack( chroma + m, x + m, m, 1 );
		if ( sector == 1 ) return Pack( x + m, chroma + m, m, 1 );
		if ( sector == 2 ) return Pack( m, chroma + m, x + m, 1 );
		if ( sector == 3 ) return Pack( m, x + m, chroma + m, 1 );
		if ( sector == 4 ) return Pack( x + m, m, chroma + m, 1 );
		return Pack( chroma + m, m, x + m, 1 );
	}

	/// <summary>Blends towards <c>other</c>: 0 keeps this colour, 1 gives the other.</summary>
	public static double Mix( double color, double other, double amount )
	{
		var t = Channel( amount );
		var r = Red( color );
		var g = Green( color );
		var b = Blue( color );
		var a = Alpha( color );
		return Pack( r + (Red( other ) - r) * t, g + (Green( other ) - g) * t, b + (Blue( other ) - b) * t, a + (Alpha( other ) - a) * t );
	}

	public static double WithAlpha( double color, double alpha ) => color - color % Base + Quantize( alpha );

	/// <summary>#RRGGBB, or #RRGGBBAA when not opaque.</summary>
	public static string ToHex( double color )
	{
		var rgb = "#" + Byte( Red( color ) ).ToString( "X2" ) + Byte( Green( color ) ).ToString( "X2" ) + Byte( Blue( color ) ).ToString( "X2" );
		return color % Base >= Steps ? rgb : rgb + Byte( Alpha( color ) ).ToString( "X2" );
	}

	/// <summary>One channel as a byte, 0 to 255.</summary>
	public static int Byte( double channel ) => (int)Math.Round( channel * 255 );

	/// <summary>A number made safe for a channel: not finite gives 0, then clamped to 0..1.</summary>
	public static double Channel( double value ) => Math.Clamp( double.IsFinite( value ) ? value : 0, 0.0, 1.0 );

	static double Quantize( double value ) => Math.Round( Channel( value ) * Steps );

	static int Digit( string text, int index )
	{
		var c = text[index];
		if ( c >= '0' && c <= '9' ) return c - '0';
		if ( c >= 'a' && c <= 'f' ) return c - 'a' + 10;
		if ( c >= 'A' && c <= 'F' ) return c - 'A' + 10;
		return -1;
	}
}

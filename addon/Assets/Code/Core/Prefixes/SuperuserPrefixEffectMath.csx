/// <summary>The number helpers behind the built-in functions and indexing.</summary>
public static class SuperuserPrefixEffectMath
{
	/// <summary>A remainder that is never negative, and 0 when dividing by 0.</summary>
	public static double Mod( double value, double divisor )
	{
		if ( divisor == 0 ) return 0;
		var remainder = value % divisor;
		return remainder < 0 ? remainder + Math.Abs( divisor ) : remainder;
	}

	/// <summary>An index into a sequence, wrapping in both directions.</summary>
	public static int Wrap( double index, int length ) => length == 0 ? 0 : (int)Mod( Math.Floor( index ), length );

	/// <summary>0, 1 ... count-1, count-1 ... 1, 0: the WaW bounce, which pauses one step at each end.</summary>
	public static double PingPong( double value, double count )
	{
		var steps = (int)Math.Floor( Math.Min( count, 1000000.0 ) );
		if ( steps <= 1 ) return 0;
		var phase = Wrap( value, steps * 2 );
		return phase < steps ? phase : steps * 2 - 1 - phase;
	}

	/// <summary>A fixed random-looking number from 0 to 1 for two numbers.</summary>
	public static double Hash( double a, double b )
	{
		var value = (ulong)(long)Math.Floor( a ) * 0x9E3779B97F4A7C15UL ^ (ulong)(long)Math.Floor( b ) * 0xC2B2AE3D27D4EB4FUL;
		value ^= value >> 33;
		value *= 0xFF51AFD7ED558CCDUL;
		value ^= value >> 33;
		return (value >> 11) / (double)(1UL << 53);
	}

	/// <summary>Rounds halves away from zero.</summary>
	public static double Round( double value )
	{
		var whole = Math.Floor( Math.Abs( value ) );
		var rounded = Math.Abs( value ) - whole >= 0.5 ? whole + 1 : whole;
		return value < 0 ? -rounded : rounded;
	}

	public static double Wave( double time, double length ) => length == 0 ? 0 : 0.5 - 0.5 * Math.Cos( 2 * Math.PI * time / length );

	/// <summary>Results that aren't finite become 0, so a script can never produce NaN or infinity.</summary>
	public static double Finite( double value ) => double.IsFinite( value ) ? value : 0;
}

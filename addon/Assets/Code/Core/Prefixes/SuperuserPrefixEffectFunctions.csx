/// <summary>
/// The 26 built-in functions. Each is described by one line: name, parameters (one letter each: n number, c colour,
/// t text, s text or list), fewest and most arguments, what it returns (n, c or t), help and an example. The checker,
/// the reference page and the editor all read from here. What each does is in <see cref="SuperuserPrefixEffectProgram"/>.
/// </summary>
public static class SuperuserPrefixEffectFunctions
{
	public const int Count = 26;
	public const int Floor = 0;
	public const int Ceil = 1;
	public const int Round = 2;
	public const int Abs = 3;
	public const int Sqrt = 4;
	public const int Pow = 5;
	public const int Sin = 6;
	public const int Cos = 7;
	public const int Tan = 8;
	public const int Min = 9;
	public const int Max = 10;
	public const int Clamp = 11;
	public const int Lerp = 12;
	public const int Mod = 13;
	public const int Sign = 14;
	public const int Rgb = 15;
	public const int Hsv = 16;
	public const int Mix = 17;
	public const int Fade = 18;
	public const int Len = 19;
	public const int Upper = 20;
	public const int Lower = 21;
	public const int At = 22;
	public const int PingPong = 23;
	public const int Wave = 24;
	public const int Hash = 25;

	static string Spec( int id )
	{
		switch ( id )
		{
			case Floor: return "floor|n|1|1|n|Round down.|floor(t / 100)";
			case Ceil: return "ceil|n|1|1|n|Round up.|ceil(L / 2)";
			case Round: return "round|n|1|1|n|Round to the nearest whole number.|round(1.6)";
			case Abs: return "abs|n|1|1|n|Remove the minus sign.|abs(sin(t))";
			case Sqrt: return "sqrt|n|1|1|n|Square root.|sqrt(i)";
			case Pow: return "pow|nn|2|2|n|Raise to a power.|pow(2, i)";
			case Sin: return "sin|n|1|1|n|Sine, in radians.|sin(t * 0.004)";
			case Cos: return "cos|n|1|1|n|Cosine, in radians.|cos(t * 0.004)";
			case Tan: return "tan|n|1|1|n|Tangent, in radians.|tan(t)";
			case Min: return "min|nn|2|2|n|The smaller of two numbers.|min(i, 3)";
			case Max: return "max|nn|2|2|n|The larger of two numbers.|max(i, 3)";
			case Clamp: return "clamp|nnn|3|3|n|Keep a number between a low and a high value.|clamp(i, 0, 5)";
			case Lerp: return "lerp|nnn|3|3|n|Blend two numbers; 0 gives the first, 1 the second.|lerp(0, 10, 0.5)";
			case Mod: return "mod|nn|2|2|n|Remainder that never goes negative.|mod(i - 1, L)";
			case Sign: return "sign|n|1|1|n|-1, 0 or 1 depending on the sign.|sign(sin(t))";
			case Rgb: return "rgb|nnnn|3|4|c|A color from red, green and blue (0-255), with optional alpha.|rgb(255, 128, 0)";
			case Hsv: return "hsv|nnn|3|3|c|A color from hue (degrees), saturation and value (0-1).|hsv(t / 10 + i * 30, 1, 1)";
			case Mix: return "mix|ccn|3|3|c|Blend two colors; 0 gives the first, 1 the second.|mix(red, blue, i / L)";
			case Fade: return "fade|cn|2|2|c|A color with a different opacity.|fade(red, 0.5)";
			case Len: return "len|s|1|1|n|How long some text or a list is.|len(palette)";
			case Upper: return "upper|t|1|1|t|Text in capitals.|upper(ch)";
			case Lower: return "lower|t|1|1|t|Text in small letters.|lower(ch)";
			case At: return "at|tn|2|2|t|The letter at a position in some text; positions wrap around.|at(%name%, i + 1)";
			case PingPong: return "pingpong|nn|2|2|n|Counts 0, 1 ... n-1 and back down, forever.|pingpong(t / 75, 4)";
			case Wave: return "wave|nn|2|2|n|A smooth 0 to 1 to 0 wave lasting the given milliseconds.|wave(t, 1000)";
			default: return "hash|nn|1|2|n|A fixed random-looking number from 0 to 1 for the inputs.|hash(i, seed)";
		}
	}

	/// <summary>The function's id, or -1 when there is none by that name.</summary>
	public static int Find( string name )
	{
		for ( var id = 0; id < Count; id++ )
			if ( Name( id ) == name ) return id;
		return -1;
	}

	public static string Name( int id ) => Part( id, 0 );

	public static string Parameters( int id ) => Part( id, 1 );

	public static int MinimumArguments( int id ) => Part( id, 2 )[0] - '0';

	public static int MaximumArguments( int id ) => Part( id, 3 )[0] - '0';

	public static int Returns( int id )
	{
		var kind = Part( id, 4 )[0];
		return kind == 'c' ? SuperuserPrefixEffectKind.Color : kind == 't' ? SuperuserPrefixEffectKind.Text : SuperuserPrefixEffectKind.Number;
	}

	public static string Help( int id ) => Part( id, 5 );

	public static string Example( int id ) => Part( id, 6 );

	/// <summary>Whether a parameter letter takes a value of this kind.</summary>
	public static bool Accepts( char parameter, int kind )
	{
		if ( parameter == 'n' ) return SuperuserPrefixEffectKind.IsNumeric( kind );
		if ( parameter == 'c' ) return kind == SuperuserPrefixEffectKind.Color;
		if ( parameter == 't' ) return kind == SuperuserPrefixEffectKind.Text;
		return kind == SuperuserPrefixEffectKind.Text || kind == SuperuserPrefixEffectKind.List;
	}

	public static string Describe( char parameter )
	{
		if ( parameter == 'n' ) return "a number";
		if ( parameter == 'c' ) return "a color";
		if ( parameter == 't' ) return "text";
		return "text or a list";
	}

	static string Part( int id, int index ) => Spec( id ).Split( '|' )[index];
}

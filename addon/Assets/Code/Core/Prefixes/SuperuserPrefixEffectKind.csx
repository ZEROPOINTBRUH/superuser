/// <summary>
/// The kinds of value an effect script works with. Kept as integers: values live in plain arrays (kind, number,
/// text), so running a script copies numbers instead of allocating objects. A colour's number is its packed
/// <see cref="SuperuserPrefixColor"/>, a list's number says which list it is.
/// </summary>
public static class SuperuserPrefixEffectKind
{
	/// <summary>Only known while running (a variable set to different kinds in different branches).</summary>
	public const int Unknown = -1;
	public const int Number = 0;
	public const int Bool = 1;
	public const int Text = 2;
	public const int Color = 3;
	public const int List = 4;

	public static bool IsNumeric( int kind ) => kind == Number || kind == Bool;

	public static string Describe( int kind )
	{
		switch ( kind )
		{
			case Number: return "a number";
			case Bool: return "true or false";
			case Text: return "text";
			case Color: return "a color";
			default: return "a list";
		}
	}

	/// <summary>Numbers other than zero, non-empty text, colours and non-empty lists count as true.</summary>
	public static bool IsTrue( int kind, double number, string text, int listCount )
	{
		if ( kind == Number || kind == Bool ) return number != 0;
		if ( kind == Text ) return text.Length > 0;
		if ( kind == List ) return listCount > 0;
		return true;
	}

	/// <summary>A number as scripts print it: invariant, shortest round-trip form.</summary>
	public static string FormatNumber( double number ) => number.ToString().Replace( ',', '.' );
}

/// <summary>Where each built-in input and output lives in a running effect; the script's own variables come after these.</summary>
public static class SuperuserPrefixEffectSlots
{
	public const int Time = 0;
	public const int Index = 1;
	public const int Count = 2;
	public const int Letter = 3;
	public const int Part = 4;
	public const int Text = 5;
	public const int Palette = 6;
	public const int Seed = 7;
	public const int Color = 8;
	public const int Alpha = 9;
	public const int Char = 10;
	public const int Offset = 11;
	public const int Bold = 12;
	public const int Italic = 13;
	public const int Hidden = 14;
	public const int Name = 15;
	public const int Prefix = 16;
	public const int Fixed = 17;

	public static string Label( int slot )
	{
		switch ( slot )
		{
			case Time: return "t";
			case Index: return "i";
			case Count: return "L";
			case Letter: return "ch";
			case Part: return "part";
			case Text: return "text";
			case Palette: return "palette";
			case Seed: return "seed";
			case Color: return "color";
			case Alpha: return "alpha";
			case Char: return "char";
			case Offset: return "offset";
			case Bold: return "bold";
			case Italic: return "italic";
			case Hidden: return "hidden";
			case Name: return "%name%";
			default: return "%prefix%";
		}
	}

	public static bool IsOutput( int slot ) => slot >= Color && slot <= Hidden;

	public static bool IsReadOnly( int slot ) => slot < Fixed && !IsOutput( slot );

	/// <summary>The kind a built-in slot always holds.</summary>
	public static int KindOf( int slot )
	{
		if ( slot == Time || slot == Index || slot == Count || slot == Seed || slot == Alpha || slot == Offset ) return SuperuserPrefixEffectKind.Number;
		if ( slot == Letter || slot == Part || slot == Text || slot == Char || slot == Name || slot == Prefix ) return SuperuserPrefixEffectKind.Text;
		if ( slot == Palette ) return SuperuserPrefixEffectKind.List;
		if ( slot == Color ) return SuperuserPrefixEffectKind.Color;
		return SuperuserPrefixEffectKind.Bool;
	}

	/// <summary>Why a value of <c>kind</c> can't go into an output, or null when it can (or can't be known yet).</summary>
	public static string OutputProblem( int slot, int kind )
	{
		if ( kind == SuperuserPrefixEffectKind.Unknown ) return null;
		var accepted = true;
		var wanted = "a number";
		if ( slot == Color )
		{
			accepted = kind == SuperuserPrefixEffectKind.Color;
			wanted = "a color, like red, #ff8800 or rgb(255, 136, 0)";
		}
		else if ( slot == Alpha || slot == Offset ) accepted = SuperuserPrefixEffectKind.IsNumeric( kind );
		else if ( slot == Char )
		{
			accepted = kind == SuperuserPrefixEffectKind.Text || kind == SuperuserPrefixEffectKind.Number;
			wanted = "text, like \"o\"";
		}

		return accepted ? null : $"{Label( slot )} needs {wanted}, but this is {SuperuserPrefixEffectKind.Describe( kind )}";
	}
}

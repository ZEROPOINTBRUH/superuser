/// <summary>
/// The instructions an effect script compiles to. They run in order on a value stack; jumps only go forwards (the
/// language has no loops), so a script runs each instruction at most once per letter.
/// </summary>
public static class SuperuserPrefixEffectOps
{
	public const int Const = 0;        // a: constant
	public const int Load = 1;         // a: slot
	public const int LoadName = 2;     // a: name, becomes Load once checked
	public const int Store = 3;        // a: slot of a variable
	public const int StoreName = 4;    // a: name, becomes Store or StoreOutput once checked
	public const int StoreOutput = 5;  // a: output slot
	public const int StoreLine = 6;    // a line that is only a value sets the colour; becomes StoreOutput
	public const int Neg = 7;
	public const int Not = 8;
	public const int Add = 9;
	public const int Sub = 10;
	public const int Mul = 11;
	public const int Div = 12;
	public const int Mod = 13;
	public const int Eq = 14;
	public const int Ne = 15;
	public const int Lt = 16;
	public const int Le = 17;
	public const int Gt = 18;
	public const int Ge = 19;
	public const int Index = 20;
	public const int List = 21;        // a: list, b: items
	public const int Call = 22;        // a: name, then function; b: arguments
	public const int AndJump = 23;     // a: target; false left side: push false and jump
	public const int OrJump = 24;      // a: target; true left side: push true and jump
	public const int ToBool = 25;
	public const int JumpIfFalse = 26; // a: target
	public const int Jump = 27;        // a: target, past an else
	public const int JoinJump = 28;    // a: target, past the second value of a ? b : c

	// Forms the checker picks when it proved the operands' kinds, so running skips the checks
	public const int NumAdd = 29;
	public const int NumSub = 30;
	public const int NumMul = 31;
	public const int NumDiv = 32;
	public const int NumMod = 33;
	public const int NumEq = 34;
	public const int NumNe = 35;
	public const int NumLt = 36;
	public const int NumLe = 37;
	public const int NumGt = 38;
	public const int NumGe = 39;
	public const int PickList = 40;    // a list and a number
	public const int CallChecked = 41; // a: function, b: arguments
	public const int StoreColor = 42;  // a colour into color

	/// <summary>The checked form of a binary instruction on two numbers.</summary>
	public static int Numeric( int op ) => op == Add ? NumAdd : op == Sub ? NumSub : op == Mul ? NumMul : op == Div ? NumDiv : op == Mod ? NumMod
		: op == Eq ? NumEq : op == Ne ? NumNe : op == Lt ? NumLt : op == Le ? NumLe : op == Gt ? NumGt : NumGe;

	public static bool IsJump( int op ) => op == AndJump || op == OrJump || op == JumpIfFalse || op == Jump || op == JoinJump;

	/// <summary>The operator text of a binary or unary instruction, as error messages name it.</summary>
	public static string Symbol( int op )
	{
		switch ( op )
		{
			case Neg: return "-";
			case Add: return "+";
			case Sub: return "-";
			case Mul: return "*";
			case Div: return "/";
			case Mod: return "%";
			case Lt: return "<";
			case Le: return "<=";
			case Gt: return ">";
			case Ge: return ">=";
			case Eq: return "==";
			case Ne: return "!=";
			default: return "not";
		}
	}
}

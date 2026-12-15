/// <summary>
/// A checked effect script, ready to run once per letter on a value stack. Jumps only go forwards and a script has at
/// most <see cref="MaximumInstructions"/> instructions, so a letter runs each at most once; at most
/// <see cref="SuperuserPrefixLetters.MaximumLetters"/> letters are drawn per part.
/// <para>
/// Every render is charged in work units (about 150 instructions each at most): each letter its overhead plus the
/// instructions it may run, and text building, list-to-text and colour functions by their size. A render stops at
/// <see cref="MaximumWork"/> units, or earlier at the caller's limit, so no effect can cost more than that per part.
/// </para>
/// Running never throws: a problem stops this frame, sets <see cref="LastError"/> and the caller draws the text plain.
/// Values live in plain arrays (kind, number, text), so a run allocates only when the script builds text. Not
/// thread-safe; render from one thread.
/// </summary>
public sealed class SuperuserPrefixEffectProgram
{
	public const int MaximumSourceLength = 2048;
	public const int MaximumTextLength = 256;
	public const int MaximumCharLength = 8;
	public const int MaximumInstructions = 512;

	/// <summary>Work units one render of a part may use: a whole frame's prefix budget (<see cref="SuperuserPrefixBudget.Frame"/>).</summary>
	public const int MaximumWork = 8192;

	/// <summary>Letters every compiled effect can draw within <see cref="MaximumWork"/>: the longest tag and Steam name.</summary>
	public const int PlannedLetters = 32;

	public const string TooCostly = "this effect does too much work to draw a 32-letter name; simplify it";

	/// <summary>Work units each letter costs before its instructions: setting it up and adding its glyph.</summary>
	public const int LetterWork = 4;

	public const string TooMuchWork = "this effect does too much work; simplify it";

	int[] _op;
	int[] _a;
	int[] _b;
	int[] _start;
	int[] _length;
	int[] _firstOperand;
	int[] _operandStart;
	int[] _operandLength;
	// Slots: inputs, outputs, the script's variables, then its constants (loaded like any slot, never stored to)
	int _variableEnd;
	int[] _slotKind;
	double[] _slotNum;
	string[] _slotText;

	// The value stack
	int[] _kind;
	double[] _num;
	string[] _text;

	// Lists: list 0 is the palette, then one per [ ] in the script, each with its own items
	int[] _listOffset;
	int[] _listSize;
	int[] _itemKind;
	double[] _itemNum;
	string[] _itemText;

	string[] _ascii = new string[128];
	int _letterWork;
	int _work;
	int _workLimit;
	int _described;
	string[] _parameters = new string[SuperuserPrefixEffectFunctions.Count];
	SuperuserPrefixEffectDiagnostic _error;

	public string Source { get; private set; }

	/// <summary>False for effects that look the same every frame (they never read <c>t</c>).</summary>
	public bool IsAnimated { get; private set; }

	/// <summary>Whether the look depends on the player (reads <c>seed</c> or <c>%name%</c>) beyond the text drawn.</summary>
	public bool UsesSeed { get; private set; }
	public bool UsesName { get; private set; }

	/// <summary>Instructions run per letter, at most.</summary>
	public int Cost => _op.Length;

	/// <summary>Why the most recent render stopped, or null when it finished.</summary>
	public SuperuserPrefixEffectDiagnostic LastError => _error;

	/// <summary>Work units the most recent render used.</summary>
	public int LastWork => _work;

	/// <summary>The most recent render stopped at the caller's limit (below <see cref="MaximumWork"/>): try again with more.</summary>
	public bool OutOfWork { get; private set; }

	/// <summary>Work units one letter costs at most, before text and list sizes.</summary>
	public int LetterCost => _letterWork;

	public SuperuserPrefixEffectProgram( string source, SuperuserPrefixEffectCode code, SuperuserPrefixEffectChecker checker )
	{
		Source = source;
		IsAnimated = checker.UsesTime;
		UsesSeed = checker.UsesSeed;
		UsesName = checker.UsesName;
		_op = code.Ops.ToArray();
		_a = code.A.ToArray();
		_b = code.B.ToArray();
		_start = code.Starts.ToArray();
		_length = code.Lengths.ToArray();
		_firstOperand = code.FirstOperand.ToArray();
		_operandStart = code.OperandStarts.ToArray();
		_operandLength = code.OperandLengths.ToArray();
		_variableEnd = checker.SlotCount;
		var slots = checker.SlotCount + code.ConstantKinds.Count;
		_slotKind = new int[slots];
		_slotNum = new double[slots];
		_slotText = new string[slots];
		for ( var constant = 0; constant < code.ConstantKinds.Count; constant++ )
			SetSlot( _variableEnd + constant, code.ConstantKinds[constant], code.ConstantNumbers[constant], code.ConstantTexts[constant] );
		_kind = new int[checker.MaximumStack + 1];
		_num = new double[checker.MaximumStack + 1];
		_text = new string[checker.MaximumStack + 1];
		for ( var c = 0; c < 128; c++ ) _ascii[c] = ((char)c).ToString();
		for ( var slot = 0; slot < SuperuserPrefixEffectSlots.Fixed; slot++ ) _slotKind[slot] = SuperuserPrefixEffectSlots.KindOf( slot );
		Lists( code );
		Link();
	}

	void Lists( SuperuserPrefixEffectCode code )
	{
		var count = code.ListSizes.Count;
		_listOffset = new int[count];
		_listSize = new int[count];
		var total = SuperuserPrefixPalette.MaximumColors;
		for ( var list = 1; list < count; list++ )
		{
			_listOffset[list] = total;
			_listSize[list] = code.ListSizes[list];
			total += code.ListSizes[list];
		}

		_itemKind = new int[total];
		_itemNum = new double[total];
		_itemText = new string[total];
	}

	// Checks the invariants the parser and checker guarantee (a broken one is a bug, so the program is refused) and
	// turns constants into loads of their slots
	void Link()
	{
		if ( _op.Length > MaximumInstructions ) throw new Exception( "An effect program is too long." );
		_letterWork = LetterWork;
		for ( var pc = 0; pc < _op.Length; pc++ )
		{
			var op = _op[pc];
			_letterWork += InstructionWork( op, _a[pc], _b[pc] );
			if ( SuperuserPrefixEffectOps.IsJump( op ) && (_a[pc] <= pc || _a[pc] > _op.Length) ) throw new Exception( "An effect program jumps backwards." );
			if ( op == SuperuserPrefixEffectOps.Call || op == SuperuserPrefixEffectOps.CallChecked ) _parameters[_a[pc]] = SuperuserPrefixEffectFunctions.Parameters( _a[pc] );
			if ( op != SuperuserPrefixEffectOps.Const ) continue;
			_op[pc] = SuperuserPrefixEffectOps.Load;
			_a[pc] += _variableEnd;
			if ( op == SuperuserPrefixEffectOps.LoadName || op == SuperuserPrefixEffectOps.StoreName || op == SuperuserPrefixEffectOps.StoreLine )
				throw new Exception( "An effect program wasn't checked." );
		}
	}

	// What an instruction costs at most, in work units, besides sizes charged while running
	static int InstructionWork( int op, int a, int b )
	{
		if ( op == SuperuserPrefixEffectOps.List ) return 1 + b / 2;
		if ( op != SuperuserPrefixEffectOps.Call && op != SuperuserPrefixEffectOps.CallChecked ) return 1;
		if ( a >= SuperuserPrefixEffectFunctions.Rgb && a <= SuperuserPrefixEffectFunctions.Fade ) return 4;
		if ( a == SuperuserPrefixEffectFunctions.Pow || a >= SuperuserPrefixEffectFunctions.PingPong ) return 2;
		return 1;
	}

	/// <summary>
	/// Styles one part letter by letter into <c>output</c>, using at most <c>workLimit</c> work units (never more than
	/// <see cref="MaximumWork"/>). Returns false (and an empty output) when the script failed or ran out of work this
	/// frame; <see cref="LastError"/> says why and <see cref="OutOfWork"/> whether more work would have helped.
	/// </summary>
	public bool Render( SuperuserPrefixLetters letters, string part, double time, int seed, SuperuserPrefixPalette palette,
		string name, string prefix, SuperuserPrefixGlyphs output, int workLimit )
	{
		_error = null;
		_work = 0;
		_workLimit = Math.Min( Math.Max( workLimit, 0 ), MaximumWork );
		OutOfWork = false;
		output.Clear();
		SetSlot( SuperuserPrefixEffectSlots.Time, SuperuserPrefixEffectKind.Number, time, null );
		SetSlot( SuperuserPrefixEffectSlots.Part, SuperuserPrefixEffectKind.Text, 0, part ?? "" );
		SetSlot( SuperuserPrefixEffectSlots.Text, SuperuserPrefixEffectKind.Text, 0, letters.Text );
		SetSlot( SuperuserPrefixEffectSlots.Palette, SuperuserPrefixEffectKind.List, 0, null );
		SetSlot( SuperuserPrefixEffectSlots.Seed, SuperuserPrefixEffectKind.Number, seed, null );
		SetSlot( SuperuserPrefixEffectSlots.Name, SuperuserPrefixEffectKind.Text, 0, name ?? "" );
		SetSlot( SuperuserPrefixEffectSlots.Prefix, SuperuserPrefixEffectKind.Text, 0, prefix ?? "" );
		SetSlot( SuperuserPrefixEffectSlots.Count, SuperuserPrefixEffectKind.Number, letters.Count, null );
		_listSize[0] = palette.Count;
		for ( var color = 0; color < palette.Count; color++ )
		{
			_itemKind[color] = SuperuserPrefixEffectKind.Color;
			_itemNum[color] = palette.Color( color );
		}

		for ( var index = 0; index < letters.Count; index++ )
		{
			StartLetter( index, letters.Letter( index ) );
			if ( !Charge( _letterWork ) || !RunLetter() )
			{
				output.Clear();
				return false;
			}

			var slots = _slotNum;
			if ( slots[SuperuserPrefixEffectSlots.Hidden] != 0 ) continue;
			var color = slots[SuperuserPrefixEffectSlots.Color];
			var alpha = slots[SuperuserPrefixEffectSlots.Alpha];
			if ( alpha < 1 ) color = SuperuserPrefixColor.WithAlpha( color, SuperuserPrefixColor.Alpha( color ) * Math.Max( alpha, 0.0 ) );
			var offset = slots[SuperuserPrefixEffectSlots.Offset];
			output.Add( _slotText[SuperuserPrefixEffectSlots.Char], color, offset < -64 ? -64 : offset > 64 ? 64 : offset,
				slots[SuperuserPrefixEffectSlots.Bold] != 0, slots[SuperuserPrefixEffectSlots.Italic] != 0 );
		}

		return true;
	}

	void SetSlot( int slot, int kind, double number, string text )
	{
		_slotKind[slot] = kind;
		_slotNum[slot] = number;
		_slotText[slot] = text;
	}

	void StartLetter( int index, string letter )
	{
		var kinds = _slotKind;
		var numbers = _slotNum;
		var texts = _slotText;
		numbers[SuperuserPrefixEffectSlots.Index] = index;
		texts[SuperuserPrefixEffectSlots.Letter] = letter;
		kinds[SuperuserPrefixEffectSlots.Letter] = SuperuserPrefixEffectKind.Text;
		numbers[SuperuserPrefixEffectSlots.Color] = SuperuserPrefixColor.White;
		numbers[SuperuserPrefixEffectSlots.Alpha] = 1;
		texts[SuperuserPrefixEffectSlots.Char] = letter;
		numbers[SuperuserPrefixEffectSlots.Offset] = 0;
		numbers[SuperuserPrefixEffectSlots.Bold] = 0;
		numbers[SuperuserPrefixEffectSlots.Italic] = 0;
		numbers[SuperuserPrefixEffectSlots.Hidden] = 0;
		for ( var slot = SuperuserPrefixEffectSlots.Fixed; slot < _variableEnd; slot++ )
		{
			kinds[slot] = SuperuserPrefixEffectKind.Number;
			numbers[slot] = 0;
			texts[slot] = null;
		}
	}

	// One letter: every instruction at most once, in order (jumps only go forwards). The checked forms run inline.
	bool RunLetter()
	{
		var op = _op;
		var a = _a;
		var kind = _kind;
		var num = _num;
		var text = _text;
		var sp = 0;
		for ( var pc = 0; pc < op.Length; pc++ )
		{
			var code = op[pc];
			switch ( code )
			{
				case SuperuserPrefixEffectOps.Load:
					kind[sp] = _slotKind[a[pc]];
					num[sp] = _slotNum[a[pc]];
					text[sp] = _slotText[a[pc]];
					sp++;
					break;
				case SuperuserPrefixEffectOps.Store:
					sp--;
					SetSlot( a[pc], kind[sp], num[sp], text[sp] );
					break;
				case SuperuserPrefixEffectOps.StoreColor:
					sp--;
					_slotNum[SuperuserPrefixEffectSlots.Color] = num[sp];
					break;
				case SuperuserPrefixEffectOps.CallChecked:
					sp = Apply( a[pc], _b[pc], sp );
					break;
				case SuperuserPrefixEffectOps.JumpIfFalse:
				case SuperuserPrefixEffectOps.AndJump:
				case SuperuserPrefixEffectOps.OrJump:
					var truth = kind[sp - 1] <= SuperuserPrefixEffectKind.Bool ? num[sp - 1] != 0 : IsTrue( sp - 1 );
					var taken = code == SuperuserPrefixEffectOps.OrJump ? truth : !truth;
					if ( code == SuperuserPrefixEffectOps.JumpIfFalse || !taken ) sp--;
					else SetBool( sp - 1, truth );
					if ( taken ) pc = a[pc] - 1;
					break;
				case SuperuserPrefixEffectOps.Jump:
				case SuperuserPrefixEffectOps.JoinJump:
					pc = a[pc] - 1;
					break;
				default:
					if ( code >= SuperuserPrefixEffectOps.NumAdd && code <= SuperuserPrefixEffectOps.NumGe )
					{
						sp--;
						num[sp - 1] = Numbers( code, num[sp - 1], num[sp] );
						kind[sp - 1] = code >= SuperuserPrefixEffectOps.NumEq ? SuperuserPrefixEffectKind.Bool : SuperuserPrefixEffectKind.Number;
						break;
					}

					sp = Operation( pc, sp );
					if ( sp < 0 ) return false;
					break;
			}
		}

		return true;
	}

	// The checked binary forms: two numbers in, a number or 1/0 out, never NaN or infinity
	static double Numbers( int op, double x, double y )
	{
		if ( op >= SuperuserPrefixEffectOps.NumEq )
		{
			var truth = op == SuperuserPrefixEffectOps.NumEq ? x == y : op == SuperuserPrefixEffectOps.NumNe ? x != y : op == SuperuserPrefixEffectOps.NumLt ? x < y
				: op == SuperuserPrefixEffectOps.NumLe ? x <= y : op == SuperuserPrefixEffectOps.NumGt ? x > y : x >= y;
			return truth ? 1 : 0;
		}

		var value = op == SuperuserPrefixEffectOps.NumAdd ? x + y : op == SuperuserPrefixEffectOps.NumSub ? x - y : op == SuperuserPrefixEffectOps.NumMul ? x * y
			: op == SuperuserPrefixEffectOps.NumDiv ? (y == 0 ? 0 : x / y) : SuperuserPrefixEffectMath.Mod( x, y );
		return value - value == 0 ? value : 0;
	}

	// Everything but loads, stores and jumps; returns the new stack size, or -1 when the script failed
	int Operation( int pc, int sp )
	{
		var op = _op[pc];
		if ( op >= SuperuserPrefixEffectOps.Add && op <= SuperuserPrefixEffectOps.Ge ) return Binary( pc, op, sp - 2 ) ? sp - 1 : -1;
		switch ( op )
		{
			case SuperuserPrefixEffectOps.StoreOutput: return Output( pc, sp - 1 ) ? sp - 1 : -1;
			case SuperuserPrefixEffectOps.Call: return Call( pc, sp );
			case SuperuserPrefixEffectOps.Index: return Index( pc, sp - 2 ) ? sp - 1 : -1;
			case SuperuserPrefixEffectOps.PickList: return Pick( pc, sp - 2 ) ? sp - 1 : -1;
			case SuperuserPrefixEffectOps.List: return List( pc, sp );
			case SuperuserPrefixEffectOps.Not:
			case SuperuserPrefixEffectOps.ToBool:
				SetBool( sp - 1, IsTrue( sp - 1 ) == (op == SuperuserPrefixEffectOps.ToBool) );
				return sp;
			default:
				if ( !Numeric( pc, 0, sp - 1, "-" ) ) return -1;
				Set( sp - 1, SuperuserPrefixEffectKind.Number, -_num[sp - 1], null );
				return sp;
		}
	}

	// The left value sits at <c>left</c>, the right one just above; the result replaces the left
	bool Binary( int pc, int op, int left )
	{
		var right = left + 1;
		if ( op == SuperuserPrefixEffectOps.Eq || op == SuperuserPrefixEffectOps.Ne )
		{
			SetBool( left, Equal( left, right ) == (op == SuperuserPrefixEffectOps.Eq) );
			return true;
		}

		if ( op == SuperuserPrefixEffectOps.Add && (_kind[left] == SuperuserPrefixEffectKind.Text || _kind[right] == SuperuserPrefixEffectKind.Text) )
		{
			_described = 0;
			var joined = Describe( left ) + Describe( right );
			if ( !Charge( 1 + joined.Length / 16 + _described ) ) return false;
			if ( joined.Length > MaximumTextLength ) return Fail( _start[pc], _length[pc], $"text can be at most {MaximumTextLength} letters long" );
			Set( left, SuperuserPrefixEffectKind.Text, 0, joined );
			return true;
		}

		var symbol = SuperuserPrefixEffectOps.Symbol( op );
		if ( !Numeric( pc, 0, left, symbol ) || !Numeric( pc, 1, right, symbol ) ) return false;
		var x = _num[left];
		var y = _num[right];
		if ( op == SuperuserPrefixEffectOps.Lt ) SetBool( left, x < y );
		else if ( op == SuperuserPrefixEffectOps.Le ) SetBool( left, x <= y );
		else if ( op == SuperuserPrefixEffectOps.Gt ) SetBool( left, x > y );
		else if ( op == SuperuserPrefixEffectOps.Ge ) SetBool( left, x >= y );
		else
		{
			var value = op == SuperuserPrefixEffectOps.Add ? x + y : op == SuperuserPrefixEffectOps.Sub ? x - y : op == SuperuserPrefixEffectOps.Mul ? x * y
				: op == SuperuserPrefixEffectOps.Div ? (y == 0 ? 0 : x / y) : SuperuserPrefixEffectMath.Mod( x, y );
			Set( left, SuperuserPrefixEffectKind.Number, SuperuserPrefixEffectMath.Finite( value ), null );
		}

		return true;
	}

	bool Equal( int left, int right )
	{
		var leftKind = _kind[left];
		var rightKind = _kind[right];
		if ( SuperuserPrefixEffectKind.IsNumeric( leftKind ) && SuperuserPrefixEffectKind.IsNumeric( rightKind ) ) return _num[left] == _num[right];
		if ( leftKind != rightKind ) return false;
		if ( leftKind == SuperuserPrefixEffectKind.Text ) return _text[left] == _text[right];
		return _num[left] == _num[right];
	}

	bool Output( int pc, int value )
	{
		var slot = _a[pc];
		var kind = _kind[value];
		var problem = SuperuserPrefixEffectSlots.OutputProblem( slot, kind );
		var operand = _firstOperand[pc];
		if ( problem is not null ) return Fail( _operandStart[operand], _operandLength[operand], problem );
		if ( slot == SuperuserPrefixEffectSlots.Char )
		{
			_described = 0;
			var letter = Describe( value );
			if ( !Charge( letter.Length / 16 + _described ) ) return false;
			SetSlot( slot, SuperuserPrefixEffectKind.Text, 0, letter.Length <= MaximumCharLength ? letter : letter.Substring( 0, MaximumCharLength ) );
		}
		else if ( slot == SuperuserPrefixEffectSlots.Bold || slot == SuperuserPrefixEffectSlots.Italic || slot == SuperuserPrefixEffectSlots.Hidden )
			SetSlot( slot, SuperuserPrefixEffectKind.Bool, IsTrue( value ) ? 1 : 0, null );
		else SetSlot( slot, kind == SuperuserPrefixEffectKind.Bool ? SuperuserPrefixEffectKind.Number : kind, _num[value], null );
		return true;
	}

	// The target sits at <c>target</c>, the position just above; the picked value replaces the target
	bool Index( int pc, int target )
	{
		if ( !Numeric( pc, 1, target + 1, "[ ]" ) ) return false;
		var position = _num[target + 1];
		var kind = _kind[target];
		if ( kind == SuperuserPrefixEffectKind.Text )
		{
			Set( target, SuperuserPrefixEffectKind.Text, 0, LetterOf( _text[target], position ) );
			return true;
		}

		if ( kind != SuperuserPrefixEffectKind.List )
			return Fail( _start[pc], _length[pc], $"[ ] picks from a list or text, but this is {SuperuserPrefixEffectKind.Describe( kind )}" );
		return Pick( pc, target );
	}

	// A list at <c>target</c>, a number just above it
	bool Pick( int pc, int target )
	{
		var list = (int)_num[target];
		var size = _listSize[list];
		if ( size == 0 ) return Fail( _start[pc], _length[pc], "this list is empty, so nothing can be picked from it" );
		var item = _listOffset[list] + SuperuserPrefixEffectMath.Wrap( _num[target + 1], size );
		Set( target, _itemKind[item], _itemNum[item], _itemText[item] );
		return true;
	}

	// The list instruction owns its items: each run of it overwrites them, as values stay plain numbers
	int List( int pc, int sp )
	{
		var list = _a[pc];
		var count = _b[pc];
		var first = sp - count;
		var offset = _listOffset[list];
		for ( var item = 0; item < count; item++ )
		{
			_itemKind[offset + item] = _kind[first + item];
			_itemNum[offset + item] = _num[first + item];
			_itemText[offset + item] = _text[first + item];
		}

		Set( first, SuperuserPrefixEffectKind.List, list, null );
		return first + 1;
	}

	int Call( int pc, int sp )
	{
		var function = _a[pc];
		var count = _b[pc];
		var first = sp - count;
		var parameters = _parameters[function];
		for ( var argument = 0; argument < count; argument++ )
		{
			if ( SuperuserPrefixEffectFunctions.Accepts( parameters[argument], _kind[first + argument] ) ) continue;
			var operand = _firstOperand[pc] + argument;
			Fail( _operandStart[operand], _operandLength[operand], $"{SuperuserPrefixEffectFunctions.Name( function )} needs "
				+ $"{SuperuserPrefixEffectFunctions.Describe( parameters[argument] )} here, but got {SuperuserPrefixEffectKind.Describe( _kind[first + argument] )}" );
			return -1;
		}

		return Apply( function, count, sp );
	}

	// Runs a built-in on the top <c>count</c> values (already checked) and leaves its result in their place
	int Apply( int function, int count, int sp )
	{
		var first = sp - count;
		if ( function >= SuperuserPrefixEffectFunctions.Rgb && function <= SuperuserPrefixEffectFunctions.Fade ) Set( first, SuperuserPrefixEffectKind.Color, ColorFunction( function, first, count ), null );
		else if ( function >= SuperuserPrefixEffectFunctions.Upper && function <= SuperuserPrefixEffectFunctions.At ) Set( first, SuperuserPrefixEffectKind.Text, 0, TextFunction( function, first ) );
		else Set( first, SuperuserPrefixEffectKind.Number, SuperuserPrefixEffectMath.Finite( NumberFunction( function, first, count ) ), null );
		return first + 1;
	}

	double NumberFunction( int function, int first, int count )
	{
		var x = _num[first];
		var y = count > 1 ? _num[first + 1] : 0;
		switch ( function )
		{
			case SuperuserPrefixEffectFunctions.Floor: return Math.Floor( x );
			case SuperuserPrefixEffectFunctions.Ceil: return Math.Ceiling( x );
			case SuperuserPrefixEffectFunctions.Round: return SuperuserPrefixEffectMath.Round( x );
			case SuperuserPrefixEffectFunctions.Abs: return Math.Abs( x );
			case SuperuserPrefixEffectFunctions.Sqrt: return x > 0 ? Math.Sqrt( x ) : 0;
			case SuperuserPrefixEffectFunctions.Pow: return Math.Pow( x, y );
			case SuperuserPrefixEffectFunctions.Sin: return Math.Sin( x );
			case SuperuserPrefixEffectFunctions.Cos: return Math.Cos( x );
			case SuperuserPrefixEffectFunctions.Tan: return Math.Tan( x );
			case SuperuserPrefixEffectFunctions.Min: return Math.Min( x, y );
			case SuperuserPrefixEffectFunctions.Max: return Math.Max( x, y );
			case SuperuserPrefixEffectFunctions.Clamp: return Math.Max( y, Math.Min( _num[first + 2], x ) );
			case SuperuserPrefixEffectFunctions.Lerp: return x + (y - x) * _num[first + 2];
			case SuperuserPrefixEffectFunctions.Mod: return SuperuserPrefixEffectMath.Mod( x, y );
			case SuperuserPrefixEffectFunctions.Sign: return Math.Sign( x );
			case SuperuserPrefixEffectFunctions.Len:
				return _kind[first] == SuperuserPrefixEffectKind.List ? _listSize[(int)x] : _text[first].Length;
			case SuperuserPrefixEffectFunctions.PingPong: return SuperuserPrefixEffectMath.PingPong( x, y );
			case SuperuserPrefixEffectFunctions.Wave: return SuperuserPrefixEffectMath.Wave( x, y );
			default: return SuperuserPrefixEffectMath.Hash( x, y );
		}
	}

	double ColorFunction( int function, int first, int count )
	{
		var x = _num[first];
		var y = _num[first + 1];
		if ( function == SuperuserPrefixEffectFunctions.Rgb ) return SuperuserPrefixColor.FromBytes( x, y, _num[first + 2], count > 3 ? _num[first + 3] : 255 );
		if ( function == SuperuserPrefixEffectFunctions.Hsv ) return SuperuserPrefixColor.FromHsv( x, y, _num[first + 2] );
		if ( function == SuperuserPrefixEffectFunctions.Mix ) return SuperuserPrefixColor.Mix( x, y, _num[first + 2] );
		return SuperuserPrefixColor.WithAlpha( x, y );
	}

	string TextFunction( int function, int first )
	{
		if ( function == SuperuserPrefixEffectFunctions.Upper ) return _text[first].ToUpperInvariant();
		if ( function == SuperuserPrefixEffectFunctions.Lower ) return _text[first].ToLowerInvariant();
		return LetterOf( _text[first], _num[first + 1] );
	}

	string LetterOf( string text, double position )
	{
		if ( text.Length == 0 ) return "";
		var c = text[SuperuserPrefixEffectMath.Wrap( position, text.Length )];
		return c < 128 ? _ascii[c] : c.ToString();
	}

	bool IsTrue( int value )
	{
		var kind = _kind[value];
		if ( kind == SuperuserPrefixEffectKind.List ) return _listSize[(int)_num[value]] > 0;
		return SuperuserPrefixEffectKind.IsTrue( kind, _num[value], _text[value], 0 );
	}

	// A value as text, for joining with + and for char
	string Describe( int value )
	{
		var kind = _kind[value];
		var number = _num[value];
		if ( kind == SuperuserPrefixEffectKind.Text ) return _text[value];
		if ( kind == SuperuserPrefixEffectKind.Number ) return SuperuserPrefixEffectKind.FormatNumber( number );
		if ( kind == SuperuserPrefixEffectKind.Bool ) return number != 0 ? "true" : "false";
		if ( kind == SuperuserPrefixEffectKind.Color ) return SuperuserPrefixColor.ToHex( number );
		return DescribeList( (int)number );
	}

	// "[a, b, [c]]" without recursion: an explicit stack of open lists, stopping once longer than any text may be.
	// Each item adds 2 to the work the caller charges.
	string DescribeList( int list )
	{
		var builder = new StringBuilder();
		var lists = new List<int> { list };
		var next = new List<int> { 0 };
		builder.Append( "[" );
		while ( lists.Count > 0 && builder.Length <= MaximumTextLength )
		{
			var top = lists.Count - 1;
			var current = lists[top];
			if ( next[top] >= _listSize[current] )
			{
				builder.Append( "]" );
				lists.RemoveAt( top );
				next.RemoveAt( top );
				continue;
			}

			var item = _listOffset[current] + next[top];
			_described += 2;
			if ( next[top] > 0 ) builder.Append( ", " );
			next[top]++;
			if ( _itemKind[item] != SuperuserPrefixEffectKind.List )
			{
				builder.Append( DescribeItem( item ) );
				continue;
			}

			builder.Append( "[" );
			lists.Add( (int)_itemNum[item] );
			next.Add( 0 );
		}

		return builder.ToString();
	}

	string DescribeItem( int item )
	{
		var kind = _itemKind[item];
		var number = _itemNum[item];
		if ( kind == SuperuserPrefixEffectKind.Text ) return _itemText[item];
		if ( kind == SuperuserPrefixEffectKind.Number ) return SuperuserPrefixEffectKind.FormatNumber( number );
		if ( kind == SuperuserPrefixEffectKind.Bool ) return number != 0 ? "true" : "false";
		return SuperuserPrefixColor.ToHex( number );
	}

	bool Numeric( int pc, int operand, int value, string operation )
	{
		if ( SuperuserPrefixEffectKind.IsNumeric( _kind[value] ) ) return true;
		var span = _firstOperand[pc] + operand;
		return Fail( _operandStart[span], _operandLength[span], $"{operation} works on numbers, but this is {SuperuserPrefixEffectKind.Describe( _kind[value] )}" );
	}

	void Set( int value, int kind, double number, string text )
	{
		_kind[value] = kind;
		_num[value] = number;
		_text[value] = text;
	}

	void SetBool( int value, bool truth ) => Set( value, SuperuserPrefixEffectKind.Bool, truth ? 1 : 0, null );

	// Spends work units; past the limit the render fails (the caller draws plain, or retries with more)
	bool Charge( int units )
	{
		if ( _work + units <= _workLimit )
		{
			_work += units;
			return true;
		}

		OutOfWork = _workLimit < MaximumWork;
		return Fail( 0, 1, TooMuchWork );
	}

	bool Fail( int start, int length, string message )
	{
		_error ??= new SuperuserPrefixEffectDiagnostic( message, start, Math.Max( 1, length ) );
		return false;
	}
}

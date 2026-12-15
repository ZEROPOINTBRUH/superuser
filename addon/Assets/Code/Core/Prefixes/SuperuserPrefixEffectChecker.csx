/// <summary>
/// Checks names, argument counts and value kinds before a script runs, gives every variable its slot and resolves
/// names to slots and functions. Walks the instructions once with a stack of kinds (no recursion). Kinds it can't
/// know yet (a variable set to different kinds in different branches) are checked again while running.
/// </summary>
public sealed class SuperuserPrefixEffectChecker
{
	public const int MaximumListItems = 64;

	/// <summary>The checker stops reporting after this many problems.</summary>
	public const int MaximumDiagnostics = 64;

	/// <summary>"Did you mean" stops for names longer than this, and after this much edit-distance work per compile.</summary>
	public const int MaximumSuggestedName = 32;
	public const int MaximumSuggestionCells = 20000;

	SuperuserPrefixEffectCode _code;
	List<SuperuserPrefixEffectDiagnostic> _diagnostics;
	List<string> _slotNames = new List<string>();
	List<int> _slotKinds = new List<int>();
	List<int> _slotItems = new List<int>();
	List<int> _kinds = new List<int>();
	List<int> _items = new List<int>();
	List<int> _joins = new List<int>();
	int _furthestJump;
	int _cells = MaximumSuggestionCells;

	public int SlotCount => _slotNames.Count;

	/// <summary>The most values the script ever has on its stack.</summary>
	public int MaximumStack { get; private set; }

	/// <summary>Which inputs the script reads, so callers can tell when its look can change.</summary>
	public bool UsesTime { get; private set; }
	public bool UsesSeed { get; private set; }
	public bool UsesName { get; private set; }

	public static SuperuserPrefixEffectChecker Check( SuperuserPrefixEffectCode code, List<SuperuserPrefixEffectDiagnostic> diagnostics )
	{
		var checker = new SuperuserPrefixEffectChecker();
		checker._code = code;
		checker._diagnostics = diagnostics;
		for ( var slot = 0; slot < SuperuserPrefixEffectSlots.Fixed; slot++ )
		{
			checker._slotNames.Add( SuperuserPrefixEffectSlots.Label( slot ) );
			checker._slotKinds.Add( SuperuserPrefixEffectSlots.KindOf( slot ) );
			checker._slotItems.Add( slot == SuperuserPrefixEffectSlots.Palette ? SuperuserPrefixEffectKind.Color : SuperuserPrefixEffectKind.Unknown );
		}

		for ( var index = 0; index < code.Count; index++ )
		{
			checker.Joins( index );
			if ( SuperuserPrefixEffectOps.IsJump( code.Ops[index] ) ) checker._furthestJump = Math.Max( checker._furthestJump, code.A[index] );
			checker.Instruction( index );
			checker.MaximumStack = Math.Max( checker.MaximumStack, checker._kinds.Count );
		}

		checker.Joins( code.Count );
		return checker;
	}

	void Instruction( int index )
	{
		var op = _code.Ops[index];
		if ( op == SuperuserPrefixEffectOps.Const ) Push( _code.ConstantKinds[_code.A[index]], SuperuserPrefixEffectKind.Unknown );
		else if ( op == SuperuserPrefixEffectOps.LoadName ) Load( index );
		else if ( op == SuperuserPrefixEffectOps.StoreName ) Assign( index );
		else if ( op == SuperuserPrefixEffectOps.StoreLine ) Line( index );
		else if ( op == SuperuserPrefixEffectOps.Neg )
		{
			RequireNumber( _code.Starts[index], _code.Lengths[index], Pop(), "-" );
			Push( SuperuserPrefixEffectKind.Number, SuperuserPrefixEffectKind.Unknown );
		}
		else if ( op == SuperuserPrefixEffectOps.Not || op == SuperuserPrefixEffectOps.ToBool )
		{
			Pop();
			Push( SuperuserPrefixEffectKind.Bool, SuperuserPrefixEffectKind.Unknown );
		}
		else if ( op >= SuperuserPrefixEffectOps.Add && op <= SuperuserPrefixEffectOps.Ge ) Binary( index, op );
		else if ( op == SuperuserPrefixEffectOps.Index ) Index( index );
		else if ( op == SuperuserPrefixEffectOps.List ) List( index );
		else if ( op == SuperuserPrefixEffectOps.Call ) Call( index );
		else if ( op == SuperuserPrefixEffectOps.AndJump || op == SuperuserPrefixEffectOps.OrJump || op == SuperuserPrefixEffectOps.JumpIfFalse ) Pop();
		else if ( op == SuperuserPrefixEffectOps.JoinJump ) _joins.Add( _code.A[index] );
	}

	// Where both values of a ? b : c meet, the result is what the two have in common
	void Joins( int index )
	{
		while ( _joins.Count > 0 && _joins[_joins.Count - 1] == index )
		{
			_joins.RemoveAt( _joins.Count - 1 );
			var falseItem = _items[_items.Count - 1];
			var falseKind = Pop();
			var trueItem = _items[_items.Count - 1];
			var trueKind = Pop();
			PushMerged( trueKind, trueItem, falseKind, falseItem );
		}
	}

	void Load( int index )
	{
		var name = _code.Names[_code.A[index]];
		var slot = _slotNames.IndexOf( name );
		if ( slot >= 0 )
		{
			_code.Ops[index] = SuperuserPrefixEffectOps.Load;
			_code.A[index] = slot;
			if ( slot == SuperuserPrefixEffectSlots.Time ) UsesTime = true;
			if ( slot == SuperuserPrefixEffectSlots.Seed ) UsesSeed = true;
			if ( slot == SuperuserPrefixEffectSlots.Name ) UsesName = true;
			Push( _slotKinds[slot], _slotItems[slot] );
			return;
		}

		string suggestion = null;
		if ( Suggesting( name ) )
		{
			var candidates = new List<string>( _slotNames );
			for ( var color = 0; color < SuperuserPrefixEffectSymbols.ColorCount; color++ ) candidates.Add( SuperuserPrefixEffectSymbols.ColorName( color ) );
			suggestion = Suggestion( name, candidates );
		}

		Error( _code.Starts[index], _code.Lengths[index], suggestion is null
			? $"\"{name}\" isn't defined yet; set it first, like  {name} = 0"
			: $"\"{name}\" isn't defined; did you mean {suggestion}?" );
		Push( SuperuserPrefixEffectKind.Unknown, SuperuserPrefixEffectKind.Unknown );
	}

	void Assign( int index )
	{
		var item = _items[_items.Count - 1];
		var kind = Pop();
		var name = _code.Names[_code.A[index]];
		var start = _code.Starts[index];
		var length = _code.Lengths[index];
		if ( SuperuserPrefixEffectFunctions.Find( name ) >= 0 ) Error( start, length, $"{name} is a built-in function; pick another name" );
		else if ( SuperuserPrefixEffectSymbols.Color( name ) >= 0 ) Error( start, length, $"{name} is a built-in color; pick another name" );
		else
		{
			var slot = _slotNames.IndexOf( name );
			if ( slot < 0 ) NewVariable( name, kind, item, _furthestJump > index );
			else if ( SuperuserPrefixEffectSlots.IsReadOnly( slot ) )
				Error( start, length, $"{name} is an input and can't be changed; store the value under a new name instead" );
			else if ( SuperuserPrefixEffectSlots.IsOutput( slot ) )
			{
				var problem = SuperuserPrefixEffectSlots.OutputProblem( slot, kind );
				var operand = _code.FirstOperand[index];
				if ( problem is not null ) Error( _code.OperandStarts[operand], _code.OperandLengths[operand], problem );
			}
			else Merge( slot, kind, item );

			slot = _slotNames.IndexOf( name );
			if ( slot < 0 ) return;
			_code.Ops[index] = SuperuserPrefixEffectSlots.IsOutput( slot ) ? SuperuserPrefixEffectOps.StoreOutput : SuperuserPrefixEffectOps.Store;
			if ( slot == SuperuserPrefixEffectSlots.Color && kind == SuperuserPrefixEffectKind.Color ) _code.Ops[index] = SuperuserPrefixEffectOps.StoreColor;
			_code.A[index] = slot;
		}
	}

	// A variable first set inside an if may still hold its starting 0 on other letters, so it is only known as a
	// number when the value is one; otherwise its kind is checked while running
	void NewVariable( string name, int kind, int item, bool conditional )
	{
		_slotNames.Add( name );
		if ( conditional ) PushMerged( kind, item, SuperuserPrefixEffectKind.Number, SuperuserPrefixEffectKind.Unknown );
		else Push( kind, item );
		_slotItems.Add( _items[_items.Count - 1] );
		_slotKinds.Add( Pop() );
	}

	bool Suggesting( string name ) => _diagnostics.Count < MaximumDiagnostics && name.Length <= MaximumSuggestedName && _cells > 0;

	// A "did you mean" within this compile's remaining edit-distance work, or null
	string Suggestion( string name, List<string> candidates )
	{
		var cells = 0;
		foreach ( var candidate in candidates )
			if ( Math.Abs( candidate.Length - name.Length ) < 3 ) cells += (name.Length + 1) * (candidate.Length + 1);
		if ( cells > _cells ) return null;
		_cells -= cells;
		return SuperuserPrefixEffectSymbols.Suggest( name, candidates );
	}

	void Merge( int slot, int kind, int item )
	{
		PushMerged( _slotKinds[slot], _slotItems[slot], kind, item );
		_slotItems[slot] = _items[_items.Count - 1];
		_slotKinds[slot] = Pop();
	}

	void Line( int index )
	{
		var kind = Pop();
		_code.Ops[index] = kind == SuperuserPrefixEffectKind.Color ? SuperuserPrefixEffectOps.StoreColor : SuperuserPrefixEffectOps.StoreOutput;
		if ( kind == SuperuserPrefixEffectKind.Unknown || kind == SuperuserPrefixEffectKind.Color ) return;
		Error( _code.Starts[index], _code.Lengths[index],
			$"a line on its own sets the color, but this is {SuperuserPrefixEffectKind.Describe( kind )}; write  name = ...  to keep it in a variable" );
	}

	void Binary( int index, int op )
	{
		var right = Pop();
		var left = Pop();
		var start = _code.Starts[index];
		var length = _code.Lengths[index];
		var unknown = SuperuserPrefixEffectKind.Unknown;
		var numbers = SuperuserPrefixEffectKind.IsNumeric( left ) && SuperuserPrefixEffectKind.IsNumeric( right );
		if ( numbers ) _code.Ops[index] = SuperuserPrefixEffectOps.Numeric( op );
		if ( op == SuperuserPrefixEffectOps.Eq || op == SuperuserPrefixEffectOps.Ne )
		{
			Push( SuperuserPrefixEffectKind.Bool, unknown );
			return;
		}

		if ( op == SuperuserPrefixEffectOps.Add )
		{
			if ( left == SuperuserPrefixEffectKind.Text || right == SuperuserPrefixEffectKind.Text )
			{
				Push( SuperuserPrefixEffectKind.Text, unknown );
				return;
			}

			if ( left == SuperuserPrefixEffectKind.Color || right == SuperuserPrefixEffectKind.Color )
				Error( start, length, "colors can't be added; use mix(first, second, amount) to blend them" );
			if ( left == SuperuserPrefixEffectKind.Color || right == SuperuserPrefixEffectKind.Color || left == unknown || right == unknown )
			{
				Push( unknown, unknown );
				return;
			}
		}

		var operand = _code.FirstOperand[index];
		var symbol = SuperuserPrefixEffectOps.Symbol( op );
		RequireNumber( _code.OperandStarts[operand], _code.OperandLengths[operand], left, symbol );
		RequireNumber( _code.OperandStarts[operand + 1], _code.OperandLengths[operand + 1], right, symbol );
		var compares = op >= SuperuserPrefixEffectOps.Lt && op <= SuperuserPrefixEffectOps.Ge;
		Push( compares ? SuperuserPrefixEffectKind.Bool : SuperuserPrefixEffectKind.Number, unknown );
	}

	void Index( int index )
	{
		var position = Pop();
		var item = _items[_items.Count - 1];
		var target = Pop();
		var operand = _code.FirstOperand[index] + 1;
		RequireNumber( _code.OperandStarts[operand], _code.OperandLengths[operand], position, "[ ]" );
		var unknown = SuperuserPrefixEffectKind.Unknown;
		if ( target == SuperuserPrefixEffectKind.List && SuperuserPrefixEffectKind.IsNumeric( position ) ) _code.Ops[index] = SuperuserPrefixEffectOps.PickList;
		if ( target == SuperuserPrefixEffectKind.List ) Push( item, unknown );
		else if ( target == SuperuserPrefixEffectKind.Text ) Push( SuperuserPrefixEffectKind.Text, unknown );
		else
		{
			if ( target != unknown )
				Error( _code.Starts[index], _code.Lengths[index], $"[ ] picks from a list or text, but this is {SuperuserPrefixEffectKind.Describe( target )}" );
			Push( unknown, unknown );
		}
	}

	void List( int index )
	{
		var count = _code.B[index];
		if ( count > MaximumListItems ) Error( _code.Starts[index], _code.Lengths[index], $"a list can hold at most {MaximumListItems} values" );
		var first = _kinds.Count - count;
		var kind = count == 0 ? SuperuserPrefixEffectKind.Unknown : _kinds[first];
		var item = count == 0 ? SuperuserPrefixEffectKind.Unknown : _items[first];
		for ( var value = first + 1; value < _kinds.Count; value++ )
		{
			PushMerged( kind, item, _kinds[value], _items[value] );
			item = _items[_items.Count - 1];
			kind = Pop();
		}

		_kinds.RemoveRange( first, count );
		_items.RemoveRange( first, count );
		Push( SuperuserPrefixEffectKind.List, kind );
	}

	void Call( int index )
	{
		var count = _code.B[index];
		var first = _kinds.Count - count;
		var name = _code.Names[_code.A[index]];
		var function = SuperuserPrefixEffectFunctions.Find( name );
		var start = _code.Starts[index];
		var length = _code.Lengths[index];
		if ( function < 0 ) CallUnknown( name, start, length );
		else if ( count < SuperuserPrefixEffectFunctions.MinimumArguments( function ) || count > SuperuserPrefixEffectFunctions.MaximumArguments( function ) )
			CallCount( function, count, start, length );
		else
		{
			var parameters = SuperuserPrefixEffectFunctions.Parameters( function );
			_code.Ops[index] = SuperuserPrefixEffectOps.CallChecked;
			for ( var argument = 0; argument < count; argument++ )
			{
				var kind = _kinds[first + argument];
				if ( kind == SuperuserPrefixEffectKind.Unknown ) _code.Ops[index] = SuperuserPrefixEffectOps.Call;
				if ( kind == SuperuserPrefixEffectKind.Unknown || SuperuserPrefixEffectFunctions.Accepts( parameters[argument], kind ) ) continue;
				var operand = _code.FirstOperand[index] + argument;
				Error( _code.OperandStarts[operand], _code.OperandLengths[operand],
					$"{name} needs {SuperuserPrefixEffectFunctions.Describe( parameters[argument] )} here, but this is {SuperuserPrefixEffectKind.Describe( kind )}" );
			}
		}

		_kinds.RemoveRange( first, count );
		_items.RemoveRange( first, count );
		_code.A[index] = function;
		Push( function < 0 ? SuperuserPrefixEffectKind.Unknown : SuperuserPrefixEffectFunctions.Returns( function ), SuperuserPrefixEffectKind.Unknown );
	}

	void CallUnknown( string name, int start, int length )
	{
		string suggestion = null;
		if ( Suggesting( name ) )
		{
			var names = new List<string>();
			for ( var id = 0; id < SuperuserPrefixEffectFunctions.Count; id++ ) names.Add( SuperuserPrefixEffectFunctions.Name( id ) );
			suggestion = Suggestion( name, names );
		}

		Error( start, length, $"there is no function called {name}" + (suggestion is null ? "" : $"; did you mean {suggestion}?") );
	}

	void CallCount( int function, int count, int start, int length )
	{
		var minimum = SuperuserPrefixEffectFunctions.MinimumArguments( function );
		var maximum = SuperuserPrefixEffectFunctions.MaximumArguments( function );
		var expected = minimum == maximum ? $"{minimum}" : $"{minimum} or {maximum}";
		Error( start, length, $"{SuperuserPrefixEffectFunctions.Name( function )} takes {expected} value{(maximum == 1 ? "" : "s")}, but got {count}; for example  {SuperuserPrefixEffectFunctions.Example( function )}" );
	}

	void RequireNumber( int start, int length, int kind, string operation )
	{
		if ( kind == SuperuserPrefixEffectKind.Unknown || SuperuserPrefixEffectKind.IsNumeric( kind ) ) return;
		Error( start, length, $"{operation} works on numbers, but this is {SuperuserPrefixEffectKind.Describe( kind )}" );
	}

	// Same kinds stay; two numeric kinds give a number; anything else is only known while running
	void PushMerged( int kind, int item, int otherKind, int otherItem )
	{
		if ( kind == otherKind && item == otherItem ) Push( kind, item );
		else if ( SuperuserPrefixEffectKind.IsNumeric( kind ) && SuperuserPrefixEffectKind.IsNumeric( otherKind ) ) Push( SuperuserPrefixEffectKind.Number, SuperuserPrefixEffectKind.Unknown );
		else Push( SuperuserPrefixEffectKind.Unknown, SuperuserPrefixEffectKind.Unknown );
	}

	void Push( int kind, int item )
	{
		_kinds.Add( kind );
		_items.Add( item );
	}

	int Pop()
	{
		var top = _kinds.Count - 1;
		var kind = _kinds[top];
		_kinds.RemoveAt( top );
		_items.RemoveAt( top );
		return kind;
	}

	void Error( int start, int length, string message )
	{
		if ( _diagnostics.Count >= MaximumDiagnostics ) return;
		_diagnostics.Add( new SuperuserPrefixEffectDiagnostic( message, start, Math.Max( 1, length ) ) );
	}
}

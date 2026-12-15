/// <summary>
/// Turns tokens into instructions. Statements go one per line (or are separated by ;). On a mistake it records one
/// diagnostic, drops the statement, skips to the next line and keeps going, so the editor shows every error at once.
/// No recursion: blocks and expressions are parsed with explicit stacks (operator precedence), each bounded by
/// <see cref="MaximumDepth"/>, and every loop by the token count.
/// </summary>
public sealed class SuperuserPrefixEffectParser
{
	public const int MaximumDepth = 48;
	public const int MaximumDiagnostics = 16;

	// Expression frames: what an open bracket or ?: waits for
	const int RootFrame = 0;
	const int ParenFrame = 1;
	const int ListFrame = 2;
	const int CallFrame = 3;
	const int IndexFrame = 4;
	const int TrueFrame = 5;
	const int FalseFrame = 6;

	// What a step of the expression loop leads to
	const int Failed = -1;
	const int WantOperator = 0;
	const int WantOperand = 1;
	const int Done = 2;

	string _source;
	List<SuperuserPrefixEffectDiagnostic> _diagnostics;
	SuperuserPrefixEffectCode _code = new SuperuserPrefixEffectCode();
	List<SuperuserPrefixEffectTokenKind> _kinds = new List<SuperuserPrefixEffectTokenKind>();
	List<string> _texts = new List<string>();
	List<int> _starts = new List<int>();
	List<int> _lengths = new List<int>();
	int _position;
	bool _failed;

	// Open blocks of if/else chains
	List<int> _blockOpen = new List<int>();
	List<int> _blockBegin = new List<int>();
	List<int> _blockCode = new List<int>();
	List<int> _blockJump = new List<int>();
	List<int> _blockElse = new List<int>();
	List<int> _blockEndJumps = new List<int>();
	List<int> _endJumps = new List<int>();

	// Expression state: frames, pending operators and the spans of finished operands
	List<int> _frameKind = new List<int>();
	List<int> _frameOpen = new List<int>();
	List<int> _frameOperators = new List<int>();
	List<int> _frameItems = new List<int>();
	List<int> _frameJump = new List<int>();
	List<int> _frameSpanStart = new List<int>();
	List<int> _frameSpanLength = new List<int>();
	List<int> _operatorOp = new List<int>();
	List<int> _operatorToken = new List<int>();
	List<int> _operatorJump = new List<int>();
	List<int> _spanStart = new List<int>();
	List<int> _spanLength = new List<int>();
	int _prefixPending;

	public static SuperuserPrefixEffectCode Parse( string source, SuperuserPrefixEffectTokens tokens, List<SuperuserPrefixEffectDiagnostic> diagnostics )
	{
		var parser = new SuperuserPrefixEffectParser();
		parser._source = source;
		parser._diagnostics = diagnostics;
		for ( var index = 0; index < tokens.Count; index++ )
		{
			if ( tokens.Kind( index ) == SuperuserPrefixEffectTokenKind.Comment ) continue;
			parser._kinds.Add( tokens.Kind( index ) );
			parser._texts.Add( tokens.Text( index ) );
			parser._starts.Add( tokens.Start( index ) );
			parser._lengths.Add( tokens.Length( index ) );
		}

		parser.Statements();
		return parser._code;
	}

	// Each pass consumes a token or closes a block, so the token count (times a small factor) bounds it
	void Statements()
	{
		var limit = _kinds.Count * 4 + 8;
		for ( var pass = 0; pass < limit && _diagnostics.Count < MaximumDiagnostics; pass++ )
		{
			if ( AtEnd() && _blockOpen.Count == 0 ) return;
			if ( _blockOpen.Count > 0 && (AtEnd() || Is( "}" )) )
			{
				CloseBlock();
				continue;
			}

			if ( Is( ";" ) )
			{
				_position++;
				continue;
			}

			Statement();
		}
	}

	void Statement()
	{
		var begin = _position;
		var codeBegin = _code.Count;
		_failed = false;
		if ( Is( "if" ) )
		{
			IfHead( begin, codeBegin, _endJumps.Count );
			if ( _failed ) Finish( begin, codeBegin );
			return;
		}

		if ( Is( "else" ) ) Fail( _position, "this else has no if before it" );
		else if ( _kinds[_position] == SuperuserPrefixEffectTokenKind.Identifier && IsAt( _position + 1, "=" ) ) Assignment();
		else if ( Expression() )
		{
			var start = _spanStart[0];
			var length = _spanLength[0];
			_code.Emit( SuperuserPrefixEffectOps.StoreLine, SuperuserPrefixEffectSlots.Color, 0, start, length );
			_code.Operand( start, length );
		}

		Finish( begin, codeBegin );
	}

	void Assignment()
	{
		var name = _position;
		_position += 2;
		if ( AtEnd() || !SameLine() )
		{
			Fail( name + 1, $"a value is missing after {_texts[name]} =" );
			return;
		}

		if ( !Expression() ) return;
		_code.Emit( SuperuserPrefixEffectOps.StoreName, _code.Name( _texts[name] ), 0, _starts[name], _lengths[name] );
		_code.Operand( _spanStart[0], _spanLength[0] );
	}

	// A whole statement was read (or failed): check it ends its line, else drop it and skip the rest of the line
	void Finish( int begin, int codeBegin )
	{
		if ( !_failed ) RequireStatementEnd();
		if ( !_failed ) return;
		_code.Truncate( codeBegin );
		Synchronize( begin );
	}

	void IfHead( int begin, int codeBegin, int endJumps )
	{
		var keyword = _position;
		_position++;
		if ( !Expression() ) return;
		if ( !OpenBlock( "if" ) ) return;
		var jump = _code.Emit( SuperuserPrefixEffectOps.JumpIfFalse, -1, 0, _starts[keyword], _lengths[keyword] );
		_blockOpen.Add( _position );
		_blockBegin.Add( begin );
		_blockCode.Add( codeBegin );
		_blockJump.Add( jump );
		_blockElse.Add( 0 );
		_blockEndJumps.Add( endJumps );
		_position++;
	}

	// Checks a { follows and that blocks don't nest too deeply; doesn't consume it
	bool OpenBlock( string owner )
	{
		if ( !Is( "{" ) )
		{
			Fail( AtEnd() ? _position - 1 : _position, $"put the {owner} lines inside {{ and }}" );
			return false;
		}

		if ( _blockOpen.Count + 1 <= MaximumDepth ) return true;
		Fail( _position, "this is nested too deeply; split it into variables" );
		return false;
	}

	void CloseBlock()
	{
		var top = _blockOpen.Count - 1;
		var begin = _blockBegin[top];
		var codeBegin = _blockCode[top];
		var endJumps = _blockEndJumps[top];
		var inElse = _blockElse[top] == 1;
		var jump = _blockJump[top];
		var open = _blockOpen[top];
		PopBlock();
		_failed = false;
		if ( AtEnd() ) Fail( open, "this { is never closed; add a } after its lines" );
		else
		{
			_position++;
			if ( !inElse && Is( "else" ) )
			{
				Else( begin, codeBegin, endJumps, jump );
				if ( !_failed ) return;
			}
			else
			{
				if ( !inElse ) _code.A[jump] = _code.Count;
				for ( var index = endJumps; index < _endJumps.Count; index++ ) _code.A[_endJumps[index]] = _code.Count;
			}
		}

		_endJumps.RemoveRange( endJumps, _endJumps.Count - endJumps );
		Finish( begin, codeBegin );
	}

	// After the } of an if body: "else if ..." continues the chain, "else { ... }" opens its last block
	void Else( int begin, int codeBegin, int endJumps, int jump )
	{
		_position++;
		var isIf = Is( "if" );
		if ( !isIf && !OpenBlock( "else" ) ) return;
		_endJumps.Add( _code.Emit( SuperuserPrefixEffectOps.Jump, -1, 0, _starts[_position - 1], _lengths[_position - 1] ) );
		_code.A[jump] = _code.Count;
		if ( isIf )
		{
			IfHead( begin, codeBegin, endJumps );
			return;
		}

		_blockOpen.Add( _position );
		_blockBegin.Add( begin );
		_blockCode.Add( codeBegin );
		_blockJump.Add( -1 );
		_blockElse.Add( 1 );
		_blockEndJumps.Add( endJumps );
		_position++;
	}

	void PopBlock()
	{
		var top = _blockOpen.Count - 1;
		_blockOpen.RemoveAt( top );
		_blockBegin.RemoveAt( top );
		_blockCode.RemoveAt( top );
		_blockJump.RemoveAt( top );
		_blockElse.RemoveAt( top );
		_blockEndJumps.RemoveAt( top );
	}

	void RequireStatementEnd()
	{
		if ( AtEnd() || Is( ";" ) || Is( "}" ) || !SameLine() ) return;
		Fail( _position, Is( "=" ) ? "only a name can go before =, like  color = red" : "put each line on its own line, or separate them with ;" );
	}

	// Skips the rest of the broken line, stopping at the end of the block it is in
	void Synchronize( int begin )
	{
		if ( Is( "}" ) && _blockOpen.Count == 0 )
		{
			_position++;
			return;
		}

		if ( _position == begin && !AtEnd() ) _position++;
		while ( !AtEnd() && !Is( "}" ) && !Is( ";" ) && SameLine() ) _position++;
	}

	/// <summary>
	/// Parses one expression at the current token and emits its instructions. On success the expression's span is
	/// the only one left in <c>_spanStart</c>/<c>_spanLength</c>.
	/// </summary>
	bool Expression()
	{
		_frameKind.Clear();
		_frameOpen.Clear();
		_frameOperators.Clear();
		_frameItems.Clear();
		_frameJump.Clear();
		_frameSpanStart.Clear();
		_frameSpanLength.Clear();
		_operatorOp.Clear();
		_operatorToken.Clear();
		_operatorJump.Clear();
		_spanStart.Clear();
		_spanLength.Clear();
		_prefixPending = 0;
		if ( !PushFrame( RootFrame, _position, _position ) ) return false;
		var state = WantOperand;
		var limit = (_kinds.Count - _position) * 3 + 8;
		for ( var step = 0; step < limit; step++ )
		{
			state = state == WantOperand ? Operand() : Operator();
			if ( state == Failed ) return false;
			if ( state == Done ) return true;
		}

		Fail( _position, "this is nested too deeply; split it into variables" );
		return false;
	}

	int Operand()
	{
		var token = _position;
		var text = _texts[token];
		var kind = _kinds[token];
		if ( kind == SuperuserPrefixEffectTokenKind.Operator && text == "-" ) return Prefix( SuperuserPrefixEffectOps.Neg );
		if ( (kind == SuperuserPrefixEffectTokenKind.Keyword && text == "not") || (kind == SuperuserPrefixEffectTokenKind.Operator && text == "!") )
			return NotMisplaced() ? Error( token, $"\"{text}\" can't start a value here" ) : Prefix( SuperuserPrefixEffectOps.Not );
		if ( kind == SuperuserPrefixEffectTokenKind.Identifier ) return Identifier( token );
		if ( kind == SuperuserPrefixEffectTokenKind.Operator && (text == "(" || text == "[") ) return Open( token );
		if ( kind == SuperuserPrefixEffectTokenKind.End ) return Error( token - 1, "something is missing after this" );
		_position++;
		if ( kind == SuperuserPrefixEffectTokenKind.Number )
		{
			var number = ParseNumber( text );
			if ( number < 0 ) return Error( token, $"\"{text}\" is not a number" );
			return Constant( token, SuperuserPrefixEffectKind.Number, number, null );
		}

		if ( kind == SuperuserPrefixEffectTokenKind.Text ) return Constant( token, SuperuserPrefixEffectKind.Text, 0, SuperuserPrefixEffectLexer.Unquote( text ) );
		if ( kind == SuperuserPrefixEffectTokenKind.Color ) return Constant( token, SuperuserPrefixEffectKind.Color, SuperuserPrefixColor.ParseHex( text ), null );
		if ( kind == SuperuserPrefixEffectTokenKind.Keyword && (text == "true" || text == "false") )
			return Constant( token, SuperuserPrefixEffectKind.Bool, text == "true" ? 1 : 0, null );
		if ( kind == SuperuserPrefixEffectTokenKind.Placeholder )
		{
			if ( text != "%name%" && text != "%prefix%" ) return Error( token, $"{text} is not a placeholder; use %name% or %prefix%" );
			return Value( SuperuserPrefixEffectOps.LoadName, _code.Name( text ), token );
		}

		if ( kind == SuperuserPrefixEffectTokenKind.Invalid )
		{
			// The lexer already explained this token
			_failed = true;
			return Failed;
		}

		return Error( token, $"\"{text}\" can't start a value here" );
	}

	// "not" may only start a value where a condition can start: not right after a comparison or arithmetic operator
	bool NotMisplaced()
	{
		var top = _operatorOp.Count - 1;
		if ( top < _frameOperators[_frameOperators.Count - 1] ) return false;
		var op = _operatorOp[top];
		return op != SuperuserPrefixEffectOps.AndJump && op != SuperuserPrefixEffectOps.OrJump && op != SuperuserPrefixEffectOps.Not;
	}

	int Prefix( int op )
	{
		if ( !Enter( _position, 1 ) ) return Failed;
		_prefixPending++;
		PushOperator( op, _position, -1 );
		_position++;
		return WantOperand;
	}

	int Constant( int token, int kind, double number, string text ) =>
		Value( SuperuserPrefixEffectOps.Const, _code.Constant( kind, number, text ), token );

	int Value( int op, int a, int token )
	{
		_code.Emit( op, a, 0, _starts[token], _lengths[token] );
		PushSpan( _starts[token], _lengths[token] );
		return WantOperator;
	}

	int Identifier( int token )
	{
		_position++;
		if ( Is( "(" ) && SameLine() )
		{
			var open = _position;
			_position++;
			if ( !PushFrame( CallFrame, open, token ) ) return Failed;
			if ( !Is( ")" ) ) return WantOperand;
			_position++;
			return CloseCall();
		}

		var color = SuperuserPrefixEffectSymbols.Color( _texts[token] );
		if ( color >= 0 ) return Constant( token, SuperuserPrefixEffectKind.Color, color, null );
		return Value( SuperuserPrefixEffectOps.LoadName, _code.Name( _texts[token] ), token );
	}

	int Open( int token )
	{
		_position++;
		var list = _texts[token] == "[";
		if ( !PushFrame( list ? ListFrame : ParenFrame, token, token ) ) return Failed;
		if ( !list || !Is( "]" ) ) return WantOperand;
		_position++;
		return CloseList();
	}

	int Operator()
	{
		var token = _position;
		if ( Is( "[" ) && SameLine() )
		{
			_position++;
			return PushFrame( IndexFrame, token, token ) ? WantOperand : Failed;
		}

		var op = BinaryOp( token );
		if ( op >= 0 ) return Binary( op, token );
		var frame = _frameKind[_frameKind.Count - 1];
		if ( Is( "?" ) ) return Question( token );
		if ( Is( ":" ) && frame == TrueFrame ) return Colon( token );
		if ( Is( "," ) && (frame == ListFrame || frame == CallFrame) )
		{
			ReduceFrame();
			_frameItems[_frameItems.Count - 1]++;
			_position++;
			return WantOperand;
		}

		if ( Is( ")" ) && frame == ParenFrame )
		{
			ReduceFrame();
			PopFrame();
			_position++;
			return WantOperator;
		}

		if ( Is( ")" ) && frame == CallFrame ) return CloseItems( CallFrame );
		if ( Is( "]" ) && frame == ListFrame ) return CloseItems( ListFrame );
		if ( Is( "]" ) && frame == IndexFrame ) return CloseIndex();
		return EndFrame( token );
	}

	int Binary( int op, int token )
	{
		var precedence = Precedence( op );
		if ( precedence == 4 && ComparisonPending() ) return EndFrame( token );
		Reduce( precedence );
		var jump = -1;
		if ( op == SuperuserPrefixEffectOps.AndJump || op == SuperuserPrefixEffectOps.OrJump )
			jump = _code.Emit( op, -1, 0, _spanStart[_spanStart.Count - 1], _spanLength[_spanLength.Count - 1] );
		PushOperator( op, token, jump );
		_position++;
		return WantOperand;
	}

	int Question( int token )
	{
		ReduceFrame();
		var condition = _spanStart.Count - 1;
		var start = _spanStart[condition];
		var length = _spanLength[condition];
		PopSpan();
		var jump = _code.Emit( SuperuserPrefixEffectOps.JumpIfFalse, -1, 0, _starts[token], _lengths[token] );
		_position++;
		if ( !PushFrame( TrueFrame, token, token ) ) return Failed;
		var top = _frameKind.Count - 1;
		_frameJump[top] = jump;
		_frameSpanStart[top] = start;
		_frameSpanLength[top] = length;
		return WantOperand;
	}

	int Colon( int token )
	{
		ReduceFrame();
		PopSpan();
		var top = _frameKind.Count - 1;
		var join = _code.Emit( SuperuserPrefixEffectOps.JoinJump, -1, 0, _frameSpanStart[top], _frameSpanLength[top] );
		_code.A[_frameJump[top]] = _code.Count;
		_frameKind[top] = FalseFrame;
		_frameJump[top] = join;
		_position++;
		return Enter( _position, 0 ) ? WantOperand : Failed;
	}

	int CloseItems( int frame )
	{
		ReduceFrame();
		_frameItems[_frameItems.Count - 1]++;
		_position++;
		return frame == CallFrame ? CloseCall() : CloseList();
	}

	int CloseCall()
	{
		var top = _frameKind.Count - 1;
		var count = _frameItems[top];
		var name = _frameSpanStart[top];
		PopFrame();
		_code.Emit( SuperuserPrefixEffectOps.Call, _code.Name( _texts[name] ), count, _starts[name], _lengths[name] );
		PopOperands( count );
		PushSpan( _starts[name], _lengths[name] );
		return WantOperator;
	}

	int CloseList()
	{
		var top = _frameKind.Count - 1;
		var count = _frameItems[top];
		var open = _frameOpen[top];
		PopFrame();
		var list = _code.NewList( count );
		if ( list < 0 ) return Error( open, "this effect has too many lists; use fewer [ ]" );
		_code.Emit( SuperuserPrefixEffectOps.List, list, count, _starts[open], _lengths[open] );
		PopOperands( count );
		PushSpan( _starts[open], _lengths[open] );
		return WantOperator;
	}

	int CloseIndex()
	{
		ReduceFrame();
		var open = _frameOpen[_frameOpen.Count - 1];
		PopFrame();
		_position++;
		_code.Emit( SuperuserPrefixEffectOps.Index, 0, 0, _starts[open], _lengths[open] );
		PopOperands( 2 );
		PushSpan( _starts[open], _lengths[open] );
		return WantOperator;
	}

	// The token can't continue the innermost frame: finish it, or explain what it was waiting for
	int EndFrame( int token )
	{
		var top = _frameKind.Count - 1;
		var frame = _frameKind[top];
		var open = _frameOpen[top];
		if ( frame == RootFrame || frame == FalseFrame ) ReduceFrame();
		if ( frame == RootFrame ) return Done;
		if ( frame == FalseFrame )
		{
			_code.A[_frameJump[top]] = _code.Count;
			PopSpan();
			PushSpan( _frameSpanStart[top], _frameSpanLength[top] );
			PopFrame();
			return WantOperator;
		}

		var ended = _kinds[token] == SuperuserPrefixEffectTokenKind.End;
		if ( frame == TrueFrame ) Fail( token, "a ? needs a : with the value to use otherwise, like  i == 0 ? red : blue" );
		else if ( frame == ParenFrame ) Fail( open, "this ( is never closed; add a )" );
		else if ( frame == IndexFrame ) Fail( open, "this [ is never closed; add a ]" );
		else if ( frame == ListFrame ) Fail( ended ? open : token, ended ? "this [ is never closed; add a ]" : "expected , or ] here" );
		else Fail( ended ? open : token, ended ? "this ( is never closed; add a )" : "expected , or ) here" );
		return Failed;
	}

	// A second comparison right after one ends the expression, as in "a < b < c"
	bool ComparisonPending()
	{
		var floor = _frameOperators[_frameOperators.Count - 1];
		for ( var index = _operatorOp.Count - 1; index >= floor; index-- )
		{
			var precedence = Precedence( _operatorOp[index] );
			if ( precedence == 4 ) return true;
			if ( precedence < 4 ) return false;
		}

		return false;
	}

	void ReduceFrame() => Reduce( 0 );

	// Emits every pending operator of the innermost frame that binds at least as tightly as <c>precedence</c>
	void Reduce( int precedence )
	{
		var floor = _frameOperators[_frameOperators.Count - 1];
		while ( _operatorOp.Count > floor && Precedence( _operatorOp[_operatorOp.Count - 1] ) >= precedence )
		{
			var top = _operatorOp.Count - 1;
			var op = _operatorOp[top];
			var token = _operatorToken[top];
			var jump = _operatorJump[top];
			_operatorOp.RemoveAt( top );
			_operatorToken.RemoveAt( top );
			_operatorJump.RemoveAt( top );
			if ( op == SuperuserPrefixEffectOps.AndJump || op == SuperuserPrefixEffectOps.OrJump )
			{
				PopSpan();
				var left = _spanStart.Count - 1;
				_code.Emit( SuperuserPrefixEffectOps.ToBool, 0, 0, _spanStart[left], _spanLength[left] );
				_code.A[jump] = _code.Count;
				continue;
			}

			var unary = op == SuperuserPrefixEffectOps.Neg || op == SuperuserPrefixEffectOps.Not;
			if ( unary ) _prefixPending--;
			_code.Emit( op, 0, 0, _starts[token], _lengths[token] );
			PopOperands( unary ? 1 : 2 );
			PushSpan( _starts[token], _lengths[token] );
		}
	}

	// Moves the last <c>count</c> operand spans onto the last instruction, in order
	void PopOperands( int count )
	{
		var first = _spanStart.Count - count;
		for ( var index = first; index < _spanStart.Count; index++ ) _code.Operand( _spanStart[index], _spanLength[index] );
		_spanStart.RemoveRange( first, count );
		_spanLength.RemoveRange( first, count );
	}

	bool PushFrame( int kind, int open, int spanToken )
	{
		_frameKind.Add( kind );
		_frameOpen.Add( open );
		_frameOperators.Add( _operatorOp.Count );
		_frameItems.Add( 0 );
		_frameJump.Add( -1 );
		_frameSpanStart.Add( spanToken );
		_frameSpanLength.Add( 0 );
		return Enter( _position, 0 );
	}

	void PopFrame()
	{
		var top = _frameKind.Count - 1;
		_frameKind.RemoveAt( top );
		_frameOpen.RemoveAt( top );
		_frameOperators.RemoveAt( top );
		_frameItems.RemoveAt( top );
		_frameJump.RemoveAt( top );
		_frameSpanStart.RemoveAt( top );
		_frameSpanLength.RemoveAt( top );
	}

	void PushOperator( int op, int token, int jump )
	{
		_operatorOp.Add( op );
		_operatorToken.Add( token );
		_operatorJump.Add( jump );
	}

	void PushSpan( int start, int length )
	{
		_spanStart.Add( start );
		_spanLength.Add( length );
	}

	void PopSpan()
	{
		_spanStart.RemoveAt( _spanStart.Count - 1 );
		_spanLength.RemoveAt( _spanLength.Count - 1 );
	}

	// Open blocks, open expression frames and pending prefix operators all count towards the depth
	bool Enter( int token, int extra )
	{
		if ( _blockOpen.Count + _frameKind.Count + _prefixPending + extra <= MaximumDepth ) return true;
		Fail( Math.Min( token, _kinds.Count - 1 ), "this is nested too deeply; split it into variables" );
		return false;
	}

	int BinaryOp( int token )
	{
		var kind = _kinds[token];
		if ( kind != SuperuserPrefixEffectTokenKind.Operator && kind != SuperuserPrefixEffectTokenKind.Keyword ) return -1;
		string text = _texts[token];
		switch ( text )
		{
			case "or": return SuperuserPrefixEffectOps.OrJump;
			case "||": return SuperuserPrefixEffectOps.OrJump;
			case "and": return SuperuserPrefixEffectOps.AndJump;
			case "&&": return SuperuserPrefixEffectOps.AndJump;
			case "==": return SuperuserPrefixEffectOps.Eq;
			case "!=": return SuperuserPrefixEffectOps.Ne;
			case "<": return SuperuserPrefixEffectOps.Lt;
			case "<=": return SuperuserPrefixEffectOps.Le;
			case ">": return SuperuserPrefixEffectOps.Gt;
			case ">=": return SuperuserPrefixEffectOps.Ge;
			case "+": return SuperuserPrefixEffectOps.Add;
			case "-": return SuperuserPrefixEffectOps.Sub;
			case "*": return SuperuserPrefixEffectOps.Mul;
			case "/": return SuperuserPrefixEffectOps.Div;
			case "%": return SuperuserPrefixEffectOps.Mod;
			default: return -1;
		}
	}

	// or 1, and 2, not 3, comparisons 4, + - 5, * / % 6, unary minus 7
	static int Precedence( int op )
	{
		if ( op == SuperuserPrefixEffectOps.OrJump ) return 1;
		if ( op == SuperuserPrefixEffectOps.AndJump ) return 2;
		if ( op == SuperuserPrefixEffectOps.Not ) return 3;
		if ( op >= SuperuserPrefixEffectOps.Eq && op <= SuperuserPrefixEffectOps.Ge ) return 4;
		if ( op == SuperuserPrefixEffectOps.Add || op == SuperuserPrefixEffectOps.Sub ) return 5;
		if ( op == SuperuserPrefixEffectOps.Neg ) return 7;
		return 6;
	}

	/// <summary>Digits with at most one decimal point; -1 when it isn't a number.</summary>
	static double ParseNumber( string text )
	{
		double digits = 0;
		var decimals = -1;
		foreach ( var c in text )
		{
			if ( c == '.' )
			{
				if ( decimals >= 0 ) return -1;
				decimals = 0;
				continue;
			}

			digits = digits * 10 + (c - '0');
			if ( decimals >= 0 ) decimals++;
		}

		return decimals > 0 ? digits / Math.Pow( 10, decimals ) : digits;
	}

	bool AtEnd() => _kinds[_position] == SuperuserPrefixEffectTokenKind.End;

	bool Is( string text ) => IsAt( _position, text );

	bool IsAt( int index, string text )
	{
		var kind = _kinds[Math.Min( index, _kinds.Count - 1 )];
		return (kind == SuperuserPrefixEffectTokenKind.Operator || kind == SuperuserPrefixEffectTokenKind.Keyword) && _texts[Math.Min( index, _kinds.Count - 1 )] == text;
	}

	// True when nothing but spaces separates the previous token from the current one
	bool SameLine()
	{
		if ( _position == 0 ) return true;
		var end = _starts[_position - 1] + _lengths[_position - 1];
		return _source.IndexOf( '\n', end, Math.Max( 0, _starts[_position] - end ) ) < 0;
	}

	void Fail( int token, string message )
	{
		_failed = true;
		token = Math.Max( 0, token );
		_diagnostics.Add( new SuperuserPrefixEffectDiagnostic( message, Math.Min( _starts[token], _source.Length ), Math.Max( 1, _lengths[token] ) ) );
	}

	int Error( int token, string message )
	{
		Fail( token, message );
		return Failed;
	}
}

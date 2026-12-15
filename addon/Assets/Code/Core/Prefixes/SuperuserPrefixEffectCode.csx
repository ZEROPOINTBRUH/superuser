/// <summary>
/// A compiled effect script: instructions with the source span of the piece each came from (for messages), the
/// spans of each instruction's operands, constants, names and list sizes. Built by the parser, resolved by the
/// checker, then run by <see cref="SuperuserPrefixEffectProgram"/>.
/// </summary>
public sealed class SuperuserPrefixEffectCode
{
	/// <summary>Lists in a script, the palette (list 0) included.</summary>
	public const int MaximumLists = 512;

	public List<int> Ops { get; private set; } = new List<int>();
	public List<int> A { get; private set; } = new List<int>();
	public List<int> B { get; private set; } = new List<int>();
	public List<int> Starts { get; private set; } = new List<int>();
	public List<int> Lengths { get; private set; } = new List<int>();

	/// <summary>Where each instruction's operand spans begin in <see cref="OperandStarts"/>.</summary>
	public List<int> FirstOperand { get; private set; } = new List<int>();
	public List<int> OperandStarts { get; private set; } = new List<int>();
	public List<int> OperandLengths { get; private set; } = new List<int>();

	public List<int> ConstantKinds { get; private set; } = new List<int>();
	public List<double> ConstantNumbers { get; private set; } = new List<double>();
	public List<string> ConstantTexts { get; private set; } = new List<string>();
	public List<string> Names { get; private set; } = new List<string>();

	/// <summary>Items in each list; list 0 is the palette, sized when the script runs.</summary>
	public List<int> ListSizes { get; private set; } = new List<int> { 0 };

	public int Count => Ops.Count;

	public int Emit( int op, int a, int b, int start, int length )
	{
		Ops.Add( op );
		A.Add( a );
		B.Add( b );
		Starts.Add( start );
		Lengths.Add( length );
		FirstOperand.Add( OperandStarts.Count );
		return Ops.Count - 1;
	}

	/// <summary>Records the span of the next operand of the last instruction.</summary>
	public void Operand( int start, int length )
	{
		OperandStarts.Add( start );
		OperandLengths.Add( length );
	}

	public int Constant( int kind, double number, string text )
	{
		ConstantKinds.Add( kind );
		ConstantNumbers.Add( number );
		ConstantTexts.Add( text );
		return ConstantKinds.Count - 1;
	}

	public int Name( string name )
	{
		var index = Names.IndexOf( name );
		if ( index >= 0 ) return index;
		Names.Add( name );
		return Names.Count - 1;
	}

	/// <summary>A new list of this many items, or -1 when the script has too many lists.</summary>
	public int NewList( int size )
	{
		if ( ListSizes.Count >= MaximumLists ) return -1;
		ListSizes.Add( size );
		return ListSizes.Count - 1;
	}

	/// <summary>Drops instructions from <c>count</c> on, after a statement failed to parse.</summary>
	public void Truncate( int count )
	{
		if ( count >= Ops.Count ) return;
		var operands = FirstOperand[count];
		OperandStarts.RemoveRange( operands, OperandStarts.Count - operands );
		OperandLengths.RemoveRange( operands, OperandLengths.Count - operands );
		var extra = Ops.Count - count;
		Ops.RemoveRange( count, extra );
		A.RemoveRange( count, extra );
		B.RemoveRange( count, extra );
		Starts.RemoveRange( count, extra );
		Lengths.RemoveRange( count, extra );
		FirstOperand.RemoveRange( count, extra );
	}
}

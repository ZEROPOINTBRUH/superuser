/// <summary>
/// The letters of one part as an effect draws them this frame: text, colour (packed, alpha included), offset in
/// letter widths, bold and italic. A reusable buffer, so drawing allocates nothing.
/// </summary>
public sealed class SuperuserPrefixGlyphs
{
	string[] _text = new string[SuperuserPrefixLetters.MaximumLetters];
	double[] _color = new double[SuperuserPrefixLetters.MaximumLetters];
	double[] _offset = new double[SuperuserPrefixLetters.MaximumLetters];
	bool[] _bold = new bool[SuperuserPrefixLetters.MaximumLetters];
	bool[] _italic = new bool[SuperuserPrefixLetters.MaximumLetters];

	public int Count { get; private set; }

	public string Text( int index ) => _text[index];
	public double Color( int index ) => _color[index];
	public double Offset( int index ) => _offset[index];
	public bool Bold( int index ) => _bold[index];
	public bool Italic( int index ) => _italic[index];

	public void Clear() => Count = 0;

	public void Add( string text, double color, double offset, bool bold, bool italic )
	{
		if ( Count >= SuperuserPrefixLetters.MaximumLetters ) return;
		_text[Count] = text;
		_color[Count] = color;
		_offset[Count] = offset;
		_bold[Count] = bold;
		_italic[Count] = italic;
		Count++;
	}

	/// <summary>Every letter of the text, plain white: how a part draws when its effect is missing or failed.</summary>
	public void Plain( SuperuserPrefixLetters letters )
	{
		Count = 0;
		for ( var index = 0; index < letters.Count; index++ ) Add( letters.Letter( index ), SuperuserPrefixColor.White, 0, false, false );
	}
}

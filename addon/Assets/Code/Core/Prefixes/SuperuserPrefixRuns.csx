/// <summary>
/// A prefixed name as drawn this frame: stretches of text in one style, with empty space (in letter widths) before
/// each. Neighbouring letters in the same style share a run. Filled letter by letter without allocating; a run's text
/// is joined only when asked for.
/// </summary>
public sealed class SuperuserPrefixRuns
{
	public const int MaximumGlyphs = 2 * SuperuserPrefixLetters.MaximumLetters + 32;

	string[] _glyph = new string[MaximumGlyphs];
	int[] _first = new int[MaximumGlyphs + 1];
	double[] _color = new double[MaximumGlyphs];
	double[] _gap = new double[MaximumGlyphs];
	bool[] _bold = new bool[MaximumGlyphs];
	bool[] _italic = new bool[MaximumGlyphs];
	int _glyphs;

	/// <summary>How many runs.</summary>
	public int Count { get; private set; }

	public double Color( int run ) => _color[run];
	public double Gap( int run ) => _gap[run];
	public bool Bold( int run ) => _bold[run];
	public bool Italic( int run ) => _italic[run];

	/// <summary>The run's text (joined from its letters).</summary>
	public string Text( int run )
	{
		var first = _first[run];
		var end = run + 1 < Count ? _first[run + 1] : _glyphs;
		if ( end - first == 1 ) return _glyph[first];
		var text = new StringBuilder();
		for ( var glyph = first; glyph < end; glyph++ ) text.Append( _glyph[glyph] );
		return text.ToString();
	}

	public void Clear()
	{
		Count = 0;
		_glyphs = 0;
	}

	public void Add( string text, double color, double gap, bool bold, bool italic )
	{
		if ( (text.Length == 0 && gap == 0) || _glyphs >= MaximumGlyphs ) return;
		var last = Count - 1;
		var joins = last >= 0 && gap == 0 && _color[last] == color && _bold[last] == bold && _italic[last] == italic;
		if ( !joins )
		{
			_first[Count] = _glyphs;
			_color[Count] = color;
			_gap[Count] = gap;
			_bold[Count] = bold;
			_italic[Count] = italic;
			Count++;
		}

		_glyph[_glyphs] = text;
		_glyphs++;
	}

	/// <summary>The line as drawn, without styling (gaps as spaces).</summary>
	public string Plain()
	{
		var text = new StringBuilder();
		for ( var run = 0; run < Count; run++ )
		{
			for ( var space = Spaces( run ); space > 0; space-- ) text.Append( " " );
			text.Append( Text( run ) );
		}

		return text.ToString();
	}

	/// <summary>Inline HTML for a rich label: a span per run, every piece of text escaped.</summary>
	public string Markup()
	{
		var markup = new StringBuilder();
		for ( var run = 0; run < Count; run++ )
		{
			for ( var space = Spaces( run ); space > 0; space-- ) markup.Append( "&nbsp;" );
			var color = _color[run];
			var alpha = SuperuserPrefixColor.Alpha( color );
			markup.Append( "<span style=\"color: " ).Append( SuperuserPrefixColor.ToHex( SuperuserPrefixColor.WithAlpha( color, 1 ) ) );
			if ( alpha < 1 ) markup.Append( "; opacity: " ).Append( SuperuserPrefixEffectKind.FormatNumber( Math.Round( alpha, 2 ) ) );
			if ( _bold[run] ) markup.Append( "; font-weight: bold" );
			if ( _italic[run] ) markup.Append( "; font-style: italic" );
			markup.Append( "\">" ).Append( Escape( Text( run ) ) ).Append( "</span>" );
		}

		return markup.ToString();
	}

	int Spaces( int run ) => (int)Math.Round( _gap[run] );

	static string Escape( string text ) =>
		text.Replace( "&", "&amp;" ).Replace( "<", "&lt;" ).Replace( ">", "&gt;" ).Replace( "\"", "&quot;" ).Replace( "'", "&#39;" );
}

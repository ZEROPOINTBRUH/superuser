/// <summary>
/// One part of a prefix (a tag or a name, with its effect, palette and player inputs) sampled into keyframes, so the
/// UI can play it without running the script every frame.
/// <para>
/// Preparing (<see cref="Prepare"/>, a little each frame within a <see cref="SuperuserPrefixBudget"/>) samples the
/// effect every <see cref="SampleMilliseconds"/> over a window of <see cref="Window"/> samples, keeps each distinct
/// frame once and finds the shortest loop that reproduces the window: at most 5% of samples off, never more than
/// <see cref="MaximumMissRun"/> in a row (so effects whose true period isn't a whole number of samples, like a cosine
/// sweep, still loop). A loop is kept only if the effect, probed after the window (every 980 ms for about a minute, so
/// a short blink every 30 or 60 s is seen at any phase, then at moments up to six hours on), shows nothing the loop
/// doesn't: an effect that changes slowly, rarely or only later isn't frozen. An effect that reads <c>t</c> but looked
/// the same everywhere it was sampled isn't proven still, so it stays live. Effects that don't read <c>t</c> need one
/// sample.
/// </para>
/// <para>
/// Until it is ready a part draws as plain text. Without a loop it stays live: the script runs again at most every
/// <see cref="LiveMilliseconds"/>, once for everyone sharing this object, and only when the frame's budget allows
/// (otherwise the last drawing stays).
/// </para>
/// An effect that can't draw this text within one render's work (<see cref="SuperuserPrefixEffectProgram.MaximumWork"/>)
/// settles as plain text for good, so it never costs a whole frame again.
/// Callers compare <see cref="Key"/> between frames and redraw only when it changed.
/// </summary>
public sealed class SuperuserPrefixKeyframes
{
	public const double SampleMilliseconds = 20;
	public const double LiveMilliseconds = 50;
	public const int Window = 400;
	public const int MaximumMissRun = 2;
	public const int DenseProbes = 64;
	public const int DenseProbeSamples = 49;
	public const int FarProbes = 8;
	public const int Probes = DenseProbes + FarProbes;

	/// <summary>The key of a part drawn as plain text (while it is prepared).</summary>
	public const long PlainKey = -9000000000000000000L;

	/// <summary>Loop-search comparisons that cost about one work unit.</summary>
	public const int ComparisonsPerUnit = 8;

	/// <summary>
	/// The window starts at the UTC day's first sample, so every client that prepares an effect that day loops it in
	/// step (exactly for effects whose period is a whole number of samples, which covers the stepped presets).
	/// </summary>
	public const double AlignSamples = 4320000;

	SuperuserPrefixEffectProgram _program;
	SuperuserPrefixLetters _letters;
	string _part;
	SuperuserPrefixPalette _palette;
	int _seed;
	string _name;
	string _prefix;
	double _first;
	int _samples;
	int _candidate = 1;
	bool _tooCostly;
	SuperuserPrefixGlyphs _scratch = new SuperuserPrefixGlyphs();
	SuperuserPrefixGlyphs _live = new SuperuserPrefixGlyphs();

	// Per sample: its frame and that frame's signature; per frame: where its glyphs start and how many
	int[] _sequence = new int[Window];
	long[] _signature = new long[Window + Probes];
	Dictionary<long, int> _frameOf = new Dictionary<long, int>();
	List<int> _frameStart = new List<int>();
	List<int> _frameCount = new List<int>();
	List<string> _text = new List<string>();
	List<double> _color = new List<double>();
	List<double> _offset = new List<double>();
	List<int> _style = new List<int>();
	long _liveKey = PlainKey;
	SuperuserPrefixRuns _runs = new SuperuserPrefixRuns();
	Dictionary<long, string> _markup = new Dictionary<long, string>();
	Dictionary<long, string> _plain = new Dictionary<long, string>();

	/// <summary>True once preparing finished: the part loops (or is still), or is live.</summary>
	public bool Ready { get; private set; }

	/// <summary>Ready but no loop was found: drawn by running the script at most every <see cref="LiveMilliseconds"/>.</summary>
	public bool Live { get; private set; }

	/// <summary>Samples in the loop: 1 for a still part.</summary>
	public int Period { get; private set; }

	public int FrameCount => _frameStart.Count;

	/// <summary>When the sampled window starts, in shared-clock milliseconds.</summary>
	public double Start => _first * SampleMilliseconds;

	/// <summary>
	/// A part to sample. <c>program</c> may be null (drawn plain). <c>now</c> is the shared clock in milliseconds; the
	/// window starts at that day's first sample.
	/// </summary>
	public SuperuserPrefixKeyframes( SuperuserPrefixEffectProgram program, SuperuserPrefixLetters letters, string part, SuperuserPrefixPalette palette,
		int seed, string name, string prefix, double now )
	{
		if ( letters is null || palette is null ) throw new Exception( "Keyframes need letters and a palette." );
		_program = program;
		_letters = letters;
		_part = part;
		_palette = palette;
		_seed = seed;
		_name = name;
		_prefix = prefix;
		var sample = Math.Floor( (double.IsFinite( now ) ? Math.Max( now, 0.0 ) : 0) / SampleMilliseconds );
		_first = sample - SuperuserPrefixEffectMath.Mod( sample, AlignSamples );
	}

	/// <summary>
	/// One step of preparing; call it once a frame until <see cref="Ready"/>. Spends at most what <c>budget</c> has
	/// left: a sample that doesn't fit is dropped and run again next time.
	/// </summary>
	public void Prepare( SuperuserPrefixBudget budget )
	{
		if ( Ready ) return;
		var animated = _program is not null && _program.IsAnimated;
		var wanted = animated ? Window + Probes : 1;
		while ( _samples < wanted && budget.Remaining > 0 )
		{
			if ( !Draw( SampleTime( _samples ), _scratch, budget ) ) return;
			if ( _tooCostly )
			{
				Settle();
				return;
			}

			if ( _samples < Window ) Record( _samples );
			else _signature[_samples] = Signature( _scratch );
			_samples++;
		}

		if ( _samples < wanted ) return;
		if ( !animated )
		{
			Period = 1;
			Ready = true;
			return;
		}

		FindPeriod( budget );
	}

	// The window's samples, then a probe every 980 ms for about a minute, then about 9 s, 17 s, 31 s, 1 min, 2 min,
	// 10 min, 1 h and 6 h on
	double SampleTime( int sample )
	{
		if ( sample < Window ) return (_first + sample) * SampleMilliseconds;
		var dense = sample - Window;
		if ( dense < DenseProbes ) return (_first + Window + dense * DenseProbeSamples) * SampleMilliseconds;
		var offset = dense - DenseProbes;
		var later = offset == 0 ? 451 : offset == 1 ? 852 : offset == 2 ? 1553 : offset == 3 ? 3057 : offset == 4 ? 6363
			: offset == 5 ? 30065 : offset == 6 ? 180368 : 1080071;
		return (_first + later) * SampleMilliseconds;
	}

	void Record( int sample )
	{
		var signature = Signature( _scratch );
		_signature[sample] = signature;
		if ( _frameOf.ContainsKey( signature ) )
		{
			_sequence[sample] = _frameOf[signature];
			return;
		}

		var frame = _frameStart.Count;
		_frameOf[signature] = frame;
		_sequence[sample] = frame;
		_frameStart.Add( _text.Count );
		_frameCount.Add( _scratch.Count );
		for ( var glyph = 0; glyph < _scratch.Count; glyph++ )
		{
			_text.Add( _scratch.Text( glyph ) );
			_color.Add( _scratch.Color( glyph ) );
			_offset.Add( _scratch.Offset( glyph ) );
			_style.Add( (_scratch.Bold( glyph ) ? 2 : 0) + (_scratch.Italic( glyph ) ? 1 : 0) );
		}
	}

	// Runs the script within the budget; false when it ran out (nothing drawn). A failing script draws plain.
	bool Draw( double time, SuperuserPrefixGlyphs output, SuperuserPrefixBudget budget )
	{
		if ( _program is null )
		{
			budget.Spend( 1 );
			output.Plain( _letters );
			return true;
		}

		var drawn = _program.Render( _letters, _part, time, _seed, _palette, _name, _prefix, output, budget.Remaining );
		budget.Spend( _program.LastWork );
		if ( drawn ) return true;
		if ( _program.OutOfWork ) return false;
		_tooCostly = _program.LastError.Message == SuperuserPrefixEffectProgram.TooMuchWork;
		output.Plain( _letters );
		return true;
	}

	// The effect is too costly for this text: one plain frame, still, for good
	void Settle()
	{
		_frameOf.Clear();
		_frameStart.Clear();
		_frameCount.Clear();
		_text.Clear();
		_color.Clear();
		_offset.Clear();
		_style.Clear();
		_markup.Clear();
		_plain.Clear();
		_scratch.Plain( _letters );
		Record( 0 );
		Period = 1;
		Live = false;
		Ready = true;
	}

	// Tries loop lengths from the shortest up (continuing where the last call stopped) until one matches the window
	// and the far probes; none up to half the window means live
	void FindPeriod( SuperuserPrefixBudget budget )
	{
		while ( _candidate <= Window / 2 && budget.Remaining > 0 )
		{
			var tried = Matches( _candidate );
			budget.Spend( 1 + Math.Abs( tried ) / ComparisonsPerUnit );
			if ( tried > 0 )
			{
				Period = _candidate;
				Live = FrameCount == 1 || !ProbesInLoop();
				Ready = true;
				return;
			}

			_candidate++;
		}

		if ( _candidate <= Window / 2 ) return;
		Live = true;
		Ready = true;
	}

	// Compares every sample with the same moment of the first loop: the comparisons made, negative when it failed
	int Matches( int period )
	{
		var allowed = Window / 20;
		var misses = 0;
		var run = 0;
		for ( var sample = period; sample < Window; sample++ )
		{
			if ( _signature[sample] == _signature[sample % period] )
			{
				run = 0;
				continue;
			}

			misses++;
			run++;
			if ( run > MaximumMissRun || misses > allowed ) return -(sample - period + 1);
		}

		return Window - period;
	}

	// Whether every far probe shows a frame the loop plays
	bool ProbesInLoop()
	{
		for ( var probe = Window; probe < Window + Probes; probe++ )
		{
			if ( !_frameOf.ContainsKey( _signature[probe] ) ) return false;
			var frame = _frameOf[_signature[probe]];
			var found = false;
			for ( var sample = 0; sample < Period && !found; sample++ ) found = _sequence[sample] == frame;
			if ( !found ) return false;
		}

		return true;
	}

	// What the eye sees of a frame: colours to the byte, offsets to a hundredth of a letter, text, bold, italic
	static long Signature( SuperuserPrefixGlyphs glyphs )
	{
		long hash = glyphs.Count + 1469598103934665603L;
		for ( var glyph = 0; glyph < glyphs.Count; glyph++ )
		{
			var color = glyphs.Color( glyph );
			var bytes = ((SuperuserPrefixColor.Byte( SuperuserPrefixColor.Red( color ) ) * 256L + SuperuserPrefixColor.Byte( SuperuserPrefixColor.Green( color ) )) * 256L
				+ SuperuserPrefixColor.Byte( SuperuserPrefixColor.Blue( color ) )) * 256L + SuperuserPrefixColor.Byte( SuperuserPrefixColor.Alpha( color ) );
			hash = Mix( hash, bytes );
			hash = Mix( hash, (long)Math.Round( glyphs.Offset( glyph ) * 100 ) * 4 + (glyphs.Bold( glyph ) ? 2 : 0) + (glyphs.Italic( glyph ) ? 1 : 0) );
			hash = Mix( hash, glyphs.Text( glyph ).GetHashCode() );
		}

		return hash;
	}

	static long Mix( long hash, long value )
	{
		var mixed = (ulong)(hash ^ value) * 0x9E3779B97F4A7C15UL;
		return (long)(mixed ^ (mixed >> 29));
	}

	/// <summary>
	/// What the part shows at <c>time</c>: <see cref="PlainKey"/> until ready, the frame number while looping or
	/// still, otherwise a negative number that changes every <see cref="LiveMilliseconds"/>. Equal keys draw equal
	/// letters. A live key may need <see cref="Ensure"/> before it is drawn.
	/// </summary>
	public long Key( double time )
	{
		if ( !Ready ) return PlainKey;
		time = double.IsFinite( time ) ? Math.Max( time, 0.0 ) : 0;
		if ( Live ) return -1 - (long)Math.Floor( time / LiveMilliseconds );
		return _sequence[(int)SuperuserPrefixEffectMath.Mod( Math.Floor( time / SampleMilliseconds ) - _first, Period )];
	}

	/// <summary>
	/// Makes a key drawable: for a live key, runs the script within <c>budget</c> (once, shared by every caller).
	/// False when the budget ran out: keep drawing the previous key and try next frame.
	/// </summary>
	public bool Ensure( long key, SuperuserPrefixBudget budget )
	{
		if ( key >= 0 || key == PlainKey || key == _liveKey || !Live ) return true;
		if ( !Draw( (-1 - key) * LiveMilliseconds, _live, budget ) ) return false;
		if ( _tooCostly ) Settle();
		_liveKey = key;
		return true;
	}

	/// <summary>The part's letters for a key as rich-label markup, built once per frame (and once per live drawing).</summary>
	public string Markup( long key )
	{
		if ( !_markup.ContainsKey( key ) ) _markup[Remember( _markup, key )] = _runs.Markup();
		return _markup[key];
	}

	/// <summary>The part's letters for a key as plain text (offsets as spaces).</summary>
	public string Plain( long key )
	{
		if ( !_plain.ContainsKey( key ) ) _plain[Remember( _plain, key )] = _runs.Plain();
		return _plain[key];
	}

	// Fills the scratch runs for a key about to be cached; live keys never come back, so only the latest is kept
	long Remember( Dictionary<long, string> cache, long key )
	{
		if ( (key < 0 && key != PlainKey) || cache.Count > Window ) cache.Clear();
		_runs.Clear();
		Append( key, _runs );
		return key;
	}

	/// <summary>
	/// Adds the part's letters for a key from <see cref="Key"/> to <c>runs</c>; never runs the script (a live key
	/// draws what <see cref="Ensure"/> last made). An offset pushes its letter right and every later letter along
	/// with it, like typing spaces before it.
	/// </summary>
	public void Append( long key, SuperuserPrefixRuns runs )
	{
		if ( key == PlainKey )
		{
			for ( var letter = 0; letter < _letters.Count; letter++ ) runs.Add( _letters.Letter( letter ), SuperuserPrefixColor.White, 0, false, false );
			return;
		}

		var shift = 0.0;
		if ( key < 0 )
		{
			for ( var glyph = 0; glyph < _live.Count; glyph++ )
			{
				var target = Math.Max( shift, _live.Offset( glyph ) );
				runs.Add( _live.Text( glyph ), _live.Color( glyph ), target - shift, _live.Bold( glyph ), _live.Italic( glyph ) );
				shift = target;
			}

			return;
		}

		var start = _frameStart[(int)key];
		var end = start + _frameCount[(int)key];
		for ( var glyph = start; glyph < end; glyph++ )
		{
			var target = Math.Max( shift, _offset[glyph] );
			var style = _style[glyph];
			runs.Add( _text[glyph], _color[glyph], target - shift, style >= 2, style % 2 == 1 );
			shift = target;
		}
	}
}

/// <summary>
/// Sampling finds each effect's loop: exact for stepped effects (rain), close for a cosine sweep whose period isn't a
/// whole number of samples (cyln), one frame for a still colour, and live for an effect that never repeats or changes
/// only rarely. Played back, the frames match running the script.
/// </summary>
public static class SuperuserPrefixKeyframesTests
{
	// Prepares four effects in one go and replays each against the script; the game spreads preparing over frames
	public const int Budget = 40000000;

	const double Now = 1796000000000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var palette = new SuperuserPrefixPalette( null );
		var rain = Frames( SuperuserPrefixEffectPresets.Find( "rain" ).Source, "[OWNER]", palette );
		var steps = 0;
		while ( !rain.Ready && steps < 20 )
		{
			rain.Prepare( new SuperuserPrefixBudget( SuperuserPrefixBudget.Frame ) );
			steps++;
		}

		Check( failures, $"rain is prepared in budgeted steps ({steps})", rain.Ready && steps > 1 );
		Check( failures, $"rain loops every 500 ms over 5 frames ({rain.Period}, {rain.FrameCount})", !rain.Live && rain.Period == 25 && rain.FrameCount == 5 );
		Check( failures, "rain plays back exactly", Agreement( rain, SuperuserPrefixEffectPresets.Find( "rain" ).Source, "[OWNER]", palette, Now + 3600000 ) == 100 );

		var cyln = Prepared( SuperuserPrefixEffectPresets.Find( "cyln" ).Source, "[ADMIN]", palette );
		var close = Agreement( cyln, SuperuserPrefixEffectPresets.Find( "cyln" ).Source, "[ADMIN]", palette, cyln.Start + 2000 );
		Check( failures, $"cyln loops closely ({cyln.Period} samples, {close}% of frames exact)", !cyln.Live && cyln.Period > 0 && close >= 90 );

		var still = Frames( "cyan", "[MOD]", palette );
		still.Prepare( new SuperuserPrefixBudget( SuperuserPrefixBudget.Frame ) );
		Check( failures, "a still effect needs one sample", still.Ready && still.Period == 1 && still.Key( Now ) == still.Key( Now + 12345 ) );

		var blink = "color = floor(t / 1000) % 30 == 29 ? red : blue";
		var rare = Prepared( blink, "[MOD]", palette );
		var second29 = rare.Start + 29500;
		Check( failures, "a 1 s blink every 30 s isn't frozen out", rare.Live && Agreement( rare, blink, "[MOD]", palette, second29 - 1850 ) == 100 );

		var noise = "color = hash(floor(t / 50), i) < 0.5 ? red : blue";
		var live = Prepared( noise, "[VIP]", palette );
		Check( failures, "an effect that never repeats stays live", live.Live && live.Key( Now ) != live.Key( Now + 50 )
			&& Agreement( live, noise, "[VIP]", palette, Now ) == 100 );
		return failures;
	}

	static SuperuserPrefixKeyframes Frames( string source, string text, SuperuserPrefixPalette palette ) =>
		new SuperuserPrefixKeyframes( SuperuserPrefixEffectCompiler.Compile( source ).Program, new SuperuserPrefixLetters( text ), "tag", palette, 7, "Bob", text, Now );

	static SuperuserPrefixKeyframes Prepared( string source, string text, SuperuserPrefixPalette palette )
	{
		var frames = Frames( source, text, palette );
		var budget = new SuperuserPrefixBudget( 1000000 );
		for ( var step = 0; step < 4 && !frames.Ready; step++ ) frames.Prepare( budget );
		return frames;
	}

	// Percent of 100 moments (every 37 ms from <c>from</c>) where the keyframe looks exactly like running the script at its sample
	static int Agreement( SuperuserPrefixKeyframes frames, string source, string text, SuperuserPrefixPalette palette, double from )
	{
		var program = SuperuserPrefixEffectCompiler.Compile( source ).Program;
		var letters = new SuperuserPrefixLetters( text );
		var glyphs = new SuperuserPrefixGlyphs();
		var runs = new SuperuserPrefixRuns();
		var expected = new SuperuserPrefixRuns();
		var same = 0;
		for ( var moment = 0; moment < 100; moment++ )
		{
			var time = from + moment * 37;
			runs.Clear();
			var key = frames.Key( time );
			frames.Ensure( key, new SuperuserPrefixBudget( SuperuserPrefixEffectProgram.MaximumWork ) );
			frames.Append( key, runs );
			var step = frames.Live ? SuperuserPrefixKeyframes.LiveMilliseconds : SuperuserPrefixKeyframes.SampleMilliseconds;
			program.Render( letters, "tag", Math.Floor( time / step ) * step, 7, palette, "Bob", text, glyphs, SuperuserPrefixEffectProgram.MaximumWork );
			expected.Clear();
			for ( var glyph = 0; glyph < glyphs.Count; glyph++ ) expected.Add( glyphs.Text( glyph ), glyphs.Color( glyph ), glyphs.Offset( glyph ), glyphs.Bold( glyph ), glyphs.Italic( glyph ) );
			if ( runs.Markup() == expected.Markup() ) same++;
		}

		return same;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PrefixKeyframes: " + what );
	}
}

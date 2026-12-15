public sealed class SuperuserPrefixFrameBudgetState
{
	public List<SuperuserPrefixLine> Lines = new List<SuperuserPrefixLine>();
	public List<SuperuserPrefixKeyframes> Pending = new List<SuperuserPrefixKeyframes>();
	public List<SuperuserPrefixKeyframes> Names = new List<SuperuserPrefixKeyframes>();
	public SuperuserPrefixFrame Frame = new SuperuserPrefixFrame();
	public List<int> Changed = new List<int>();
	public double Time = 1796000000000;
	public int Played;
	public int Preparing;
	public string Costliest = "";
}

/// <summary>
/// 64 players wearing an animated tag (rain, shared) and an animated name (rainbow, one per player), plus two players
/// whose tags carry the costliest effects that compile (the most arithmetic a 32-letter tag allows, drawn live; lists
/// turned into text) and whose 64-letter names can't fit the work cap, are drawn every frame within one frame's budget:
/// while keyframes are prepared (parts draw plain meanwhile, live parts still get their turn), then while they play.
/// Frames are 16 ms apart, as at 60 fps.
/// </summary>
public static class SuperuserPrefixFrameBudgetTests
{
	// What a frame may cost here (s&box allows 10M per entry)
	public const int StepBudget = 1500000;

	public static SuperuserPrefixFrameBudgetState Prepare()
	{
		var state = new SuperuserPrefixFrameBudgetState();
		var prefix = Prefix( "owner", "[OWNER]", SuperuserPrefixEffectPresets.Find( "rain" ).Source, SuperuserPrefixEffectPresets.Templates()[2].Source );
		var tag = Frames( state, prefix.TagStyle, prefix.Tag, "tag", prefix, 0 );
		for ( var player = 0; player < 64; player++ )
		{
			var name = "PlayerName" + (10 + player);
			var frames = Frames( state, prefix.NameStyle, name, "name", prefix, player );
			state.Names.Add( frames );
			Line( state, prefix, tag, frames, name );
		}

		// The longest sum that still compiles, then the most list-to-text joins
		var terms = 130;
		while ( terms > 0 && !SuperuserPrefixEffectCompiler.Compile( Sum( terms ) ).Succeeded ) terms--;
		var sum = Sum( terms );
		var lists = "x = [" + string.Join( ",", Enumerable.Repeat( "1", 64 ) ) + "]\n" + string.Concat( Enumerable.Repeat( "a=\"\"+x\n", 30 ) ) + "color = hsv(t, 1, 1)";
		foreach ( var source in new List<string> { sum, lists } )
		{
			if ( !SuperuserPrefixEffectCompiler.Compile( source ).Succeeded ) throw new Exception( "A costliest effect doesn't compile." );
			var worst = Prefix( "worst", new string( 'W', 32 ), source, source );
			var name = new string( 'w', 64 );
			Line( state, worst, Frames( state, worst.TagStyle, worst.Tag, "tag", worst, 0 ), Frames( state, worst.NameStyle, name, "name", worst, 1 ), name );
		}

		return state;
	}

	public static bool Step( SuperuserPrefixFrameBudgetState state )
	{
		if ( state.Pending.Count > 0 ) state.Preparing++;
		else state.Played++;
		state.Time += 16;
		state.Frame.Draw( state.Lines, state.Pending, state.Time, state.Changed );
		foreach ( var line in state.Changed )
		{
			var markup = state.Lines[line].Markup();
			if ( line == 64 ) state.Costliest = markup;
		}

		return state.Played >= 300;
	}

	public static List<string> Run( SuperuserPrefixFrameBudgetState state )
	{
		var failures = new List<string>();
		if ( state.Names.Any( frames => frames.Live || frames.Period != 90 ) ) failures.Add( "FrameBudget: every rainbow name loops every 1.8 s" );
		if ( !state.Costliest.StartsWith( "<span style=\"color: #FF3333\">WWW" ) ) failures.Add( "FrameBudget: the costliest live tag is drawn: " + state.Costliest );
		return failures;
	}

	static string Sum( int terms ) => "a = t" + string.Concat( Enumerable.Repeat( "+i", terms ) ) + "\ncolor = a > 0 ? red : blue";

	static SuperuserPrefix Prefix( string id, string tag, string tagSource, string nameSource ) => new SuperuserPrefix( id, id, tag, null,
		new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Script, tagSource ), new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Script, nameSource ), null );

	static SuperuserPrefixKeyframes Frames( SuperuserPrefixFrameBudgetState state, SuperuserPrefixStyle style, string text, string part, SuperuserPrefix prefix, int seed )
	{
		var program = SuperuserPrefixEffectCompiler.Compile( style.Source ).Program;
		var frames = new SuperuserPrefixKeyframes( program, new SuperuserPrefixLetters( text ), part, prefix.Palette, seed, text, prefix.Tag, state.Time );
		state.Pending.Add( frames );
		return frames;
	}

	static void Line( SuperuserPrefixFrameBudgetState state, SuperuserPrefix prefix, SuperuserPrefixKeyframes tag, SuperuserPrefixKeyframes name, string text )
	{
		var line = new SuperuserPrefixLine();
		line.Set( prefix, tag, name, text );
		state.Lines.Add( line );
	}
}

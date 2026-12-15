/// <summary>
/// A moderator who is also a VIP wears the moderator prefix (highest immunity), its rain tag colours each letter from
/// the palette on the shared clock, and a script that fails while running draws its part plain instead of hiding it.
/// </summary>
public static class SuperuserPrefixLineTests
{
	const string Bob = "76561199000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var catalog = new SuperuserPrefixCatalog();
		var rain = new SuperuserPrefixStyle( SuperuserPrefixStyleKind.Preset, "rain" );
		catalog.Save( new SuperuserPrefix( "vip", "VIP", "[VIP]", null, null, null, null ) );
		catalog.Save( new SuperuserPrefix( "mod", "Moderator", "[MOD]", "%prefix% | %name%", rain,
			SuperuserPrefixStyle.Parse( "x = i == 0 ? 1 : \"a\"; color = x" ), new List<string> { "#f00", "#00ff00", "#0000FF" } ) );
		catalog.AssignGroup( "vip", "vip" );
		catalog.AssignGroup( "moderator", "mod" );
		var groups = new Dictionary<string, int> { ["vip"] = 10, ["moderator"] = 50, ["player"] = 0 };
		var prefix = catalog.Resolve( Bob, groups );
		Check( failures, "highest immunity wins", prefix is not null && prefix.Id == "mod" );
		catalog.AssignUser( Bob, "vip" );
		Check( failures, "the player's own prefix wins", catalog.Resolve( Bob, groups ).Id == "vip" );

		// t = 250 ms: rain starts each letter floor(250 / 100) = 2 palette colours along
		var tag = Frames( prefix.TagStyle, prefix.Tag, "tag", prefix );
		var name = Frames( prefix.NameStyle, "Bob", "name", prefix );
		var line = new SuperuserPrefixLine();
		line.Set( prefix, tag, name, "Bob" );
		var budget = new SuperuserPrefixBudget( SuperuserPrefixBudget.Frame );
		Check( failures, "first update draws", line.Update( 250, budget ) && !line.Update( 251, budget ) );
		var runs = new SuperuserPrefixRuns();
		line.Fill( runs );
		Check( failures, "tag letters cycle the palette: " + Describe( runs ), runs.Count == 6 && runs.Text( 0 ) == "[" && Hex( runs, 0 ) == "#0000FF"
			&& Hex( runs, 1 ) == "#FF0000" && runs.Text( 3 ) == "D" && Hex( runs, 4 ) == "#FF0000" );
		Check( failures, "a failing name draws plain", runs.Text( 5 ) == " | Bob" && Hex( runs, 5 ) == "#FFFFFF" && line.Plain() == "[MOD] | Bob" );
		var program = SuperuserPrefixEffectCompiler.Compile( prefix.NameStyle.Source ).Program;
		program.Render( new SuperuserPrefixLetters( "Bob" ), "name", 0, 0, prefix.Palette, "Bob", "[MOD]", new SuperuserPrefixGlyphs(), SuperuserPrefixEffectProgram.MaximumWork );
		Check( failures, "the run-time problem is explained", program.LastError is not null
			&& program.LastError.Message == "color needs a color, like red, #ff8800 or rgb(255, 136, 0), but this is a number" );
		Check( failures, "markup", line.Markup().StartsWith( "<span style=\"color: #0000FF\">[</span><span style=\"color: #FF0000\">M</span>" )
			&& line.Markup().EndsWith( "<span style=\"color: #FFFFFF\"> | </span><span style=\"color: #FFFFFF\">Bob</span>" ) );
		return failures;
	}

	static SuperuserPrefixKeyframes Frames( SuperuserPrefixStyle style, string text, string part, SuperuserPrefix prefix )
	{
		var program = SuperuserPrefixEffectCompiler.Compile( style.Source ).Program;
		var frames = new SuperuserPrefixKeyframes( program, new SuperuserPrefixLetters( text ), part, prefix.Palette, SuperuserPrefixSeed.Of( Bob ), "Bob", prefix.Tag, 0 );
		var budget = new SuperuserPrefixBudget( 1000000 );
		for ( var step = 0; step < 4 && !frames.Ready; step++ ) frames.Prepare( budget );
		return frames;
	}

	static string Hex( SuperuserPrefixRuns runs, int run ) => SuperuserPrefixColor.ToHex( runs.Color( run ) );

	static string Describe( SuperuserPrefixRuns runs )
	{
		var text = "";
		for ( var run = 0; run < runs.Count; run++ ) text += $"{runs.Text( run )}={Hex( runs, run )} ";
		return text;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PrefixLine: " + what );
	}
}

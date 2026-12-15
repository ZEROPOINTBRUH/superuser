using System.Reflection;

// Compiles every Superuser .csx under Assets/ (and Fixtures/ with --fixtures) the way the s&box editor publishes them:
// the installed s&box's Breen, the engine's own script resolver over the engine and Sandbox game types the game
// context exposes, the engine's networking code generation and type checks, one module, one batch (SuperuserEngine,
// SuperuserCompiler). A host whose scripts fail to compile disconnects every client, so this must be clean before
// anything ships. Then what publishes but fails when the line runs: names nothing declares, method bodies that don't
// compile, instance members the engine's script access list refuses (SuperuserMembers), and the Breen traps of
// SuperuserLint.
// Prints `error|lint|warning path(line,column): CODE message`; exits 1 on any error or lint finding (warnings are
// house rules that don't reproduce as failures, see SuperuserLint.HouseRules).
// The engine comes from SUPERUSER_SANDBOX_MANAGED (s&box's bin/managed folder), else the usual Steam install; the
// Sandbox game from SUPERUSER_SANDBOX_GAME, else the package the install built under addons/sandbox/.bin (required: the
// check refuses to run without it).
// Usage: dotnet run [-- [--fixtures] [--no-lint] [extra .csx files or folders]]
//        dotnet run -- --calibrate   (the tool against the failures in Calibration/, after changing it)

var managed = SuperuserEngine.FindManaged();
if ( managed is null )
{
	Console.WriteLine( "s&box not found: set SUPERUSER_SANDBOX_MANAGED to its bin/managed folder." );
	return 2;
}
AppDomain.CurrentDomain.AssemblyResolve += ( s, e ) =>
{
	var wanted = Path.Combine( managed, new AssemblyName( e.Name ).Name + ".dll" );
	return File.Exists( wanted ) ? Assembly.LoadFrom( wanted ) : null;
};
// Everything that names an engine type runs after the resolver above is in place
return Check.Run( managed, args );

static class Check
{
	public static int Run( string managed, string[] args )
	{
		var root = FindRoot( Directory.GetCurrentDirectory() );
		if ( root is null )
		{
			Console.WriteLine( "superuser.sbproj not found above the current directory." );
			return 2;
		}

		// Without the game every Sandbox type would count as unavailable: refuse to check rather than report noise
		var game = SuperuserEngine.FindGame( managed );
		if ( game is null )
		{
			Console.WriteLine( $"The Sandbox game (package.facepunch.sandbox.dll) wasn't found under {Path.GetFullPath( Path.Combine( managed, "..", "..", "addons", "sandbox", ".bin" ) )}: open the Sandbox game once in the installed editor so it builds it, or set SUPERUSER_SANDBOX_GAME to the dll." );
			return 2;
		}
		var engine = SuperuserEngine.Load( managed, game );
		var breen = typeof( Breen.ScriptModule ).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split( '+' )[0];
		if ( args.Contains( "--calibrate" ) ) return Calibrate( engine, Path.Combine( root, "Tools", "SuperuserCompile", "Calibration" ) );

		var lint = !args.Contains( "--no-lint" );
		var folders = new List<string> { Path.Combine( root, "Assets" ) };
		if ( args.Contains( "--fixtures" ) ) folders.Add( Path.Combine( root, "Fixtures" ) );
		folders.AddRange( args.Where( a => !a.StartsWith( "--" ) ).Select( Path.GetFullPath ) );
		var sources = Sources( root, folders, out var locations );
		Console.WriteLine( $"{sources.Count} scripts, Breen {breen}, game {Path.GetRelativePath( Path.Combine( managed, "..", ".." ), game )} ({File.GetLastWriteTimeUtc( game ):yyyy-MM-dd HH:mm} UTC)" );

		var (errors, findings, warnings) = Problems( engine, sources, lint );
		foreach ( var p in Sort( errors ) ) Console.WriteLine( $"error {Where( p, locations )}: {p.Code} {p.Message}" );
		foreach ( var p in Sort( findings ) ) Console.WriteLine( $"lint {Where( p, locations )}: {p.Code} {p.Message}" );
		foreach ( var p in Sort( warnings ) ) Console.WriteLine( $"warning {Where( p, locations )}: {p.Code} {p.Message}" );
		var failed = errors.Count + findings.Count;
		Console.WriteLine( failed == 0 ? $"Compiles clean, nothing to lint ({warnings.Count} house-rule warning(s))." : $"{errors.Count} error(s), {findings.Count} lint finding(s), {warnings.Count} house-rule warning(s)." );
		return failed == 0 ? 0 : 1;
	}

	// Keyed like the editor's resource scan: the lowercase path under Assets/ (other folders: under the repository). The
	// key decides the publication order; reports use the real path.
	static Dictionary<string, string> Sources( string root, List<string> folders, out Dictionary<string, string> locations )
	{
		var assets = Path.Combine( root, "Assets" ) + Path.DirectorySeparatorChar;
		var sources = new Dictionary<string, string>( StringComparer.Ordinal );
		locations = new Dictionary<string, string>( StringComparer.Ordinal );
		foreach ( var folder in folders )
			foreach ( var file in File.Exists( folder ) ? new[] { folder } : Directory.Exists( folder ) ? Directory.GetFiles( folder, "*.csx", SearchOption.AllDirectories ) : Array.Empty<string>() )
			{
				var key = (file.StartsWith( assets ) ? file[assets.Length..] : Path.GetRelativePath( root, file )).Replace( '\\', '/' ).ToLowerInvariant();
				if ( sources.TryAdd( key, File.ReadAllText( file ) ) ) locations[key] = Path.GetRelativePath( root, file ).Replace( '\\', '/' );
			}
		return sources;
	}

	static (List<CompileProblem> Errors, List<CompileProblem> Findings, List<CompileProblem> Warnings) Problems( SuperuserEngine engine, Dictionary<string, string> sources, bool lint )
	{
		var errors = SuperuserCompiler.Compile( engine, sources );
		errors.AddRange( SuperuserMembers.Run( engine, sources ) );
		var found = lint ? SuperuserLint.Run( engine, sources ) : new List<CompileProblem>();
		return (errors, found.Where( p => !SuperuserLint.HouseRules.Contains( p.Code ) ).ToList(), found.Where( p => SuperuserLint.HouseRules.Contains( p.Code ) ).ToList());
	}

	// Run failures seen in the editor or on the VM, kept as small script sets (Calibration/<case>/*.csx): each case is
	// checked on its own and must report exactly the lines marked `// expect CODE`, no more. Run after changing the tool.
	static int Calibrate( SuperuserEngine engine, string folder )
	{
		var failures = 0;
		foreach ( var dir in Directory.GetDirectories( folder ).OrderBy( d => d, StringComparer.Ordinal ) )
		{
			var sources = Sources( dir, new List<string> { dir }, out var locations );
			var expected = new HashSet<(string, int, string)>();
			foreach ( var (key, text) in sources )
			{
				var lines = text.Split( '\n' );
				for ( var i = 0; i < lines.Length; i++ )
					foreach ( System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches( lines[i], @"// expect (\w+)" ) )
						expected.Add( (key, i + 1, m.Groups[1].Value) );
			}
			var (errors, findings, _) = Problems( engine, sources, lint: true );
			var actual = errors.Concat( findings ).Select( p => (p.File, p.Line, p.Code) ).ToHashSet();
			var missed = expected.Except( actual ).ToList();
			var extra = actual.Except( expected ).ToList();
			foreach ( var (file, line, code) in missed ) Console.WriteLine( $"missed {Path.GetFileName( dir )}/{locations.GetValueOrDefault( file, file )}({line}): {code}" );
			foreach ( var (file, line, code) in extra ) Console.WriteLine( $"extra {Path.GetFileName( dir )}/{locations.GetValueOrDefault( file, file )}({line}): {code}" );
			Console.WriteLine( $"{(missed.Count + extra.Count == 0 ? "ok" : "FAIL")} {Path.GetFileName( dir )}: {expected.Count} expected" );
			failures += missed.Count + extra.Count;
		}
		return failures == 0 ? 0 : 1;
	}

	static IEnumerable<CompileProblem> Sort( List<CompileProblem> problems ) =>
		problems.Distinct().OrderBy( p => p.File, StringComparer.Ordinal ).ThenBy( p => p.Line ).ThenBy( p => p.Column );

	// path(line,column) relative to the repository
	static string Where( CompileProblem p, Dictionary<string, string> locations ) =>
		$"{(locations.TryGetValue( p.File ?? "", out var path ) ? path : p.File)}({p.Line},{p.Column})";

	static string FindRoot( string from )
	{
		for ( var dir = new DirectoryInfo( from ); dir is not null; dir = dir.Parent )
			if ( File.Exists( Path.Combine( dir.FullName, "superuser.sbproj" ) ) ) return dir.FullName;
		return null;
	}
}

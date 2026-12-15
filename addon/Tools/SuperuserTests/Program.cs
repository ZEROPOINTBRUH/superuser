using System.Reflection;
using Breen;

// Runs Superuser's engine-free tests with Breen alone (no engine): loads every .csx under Assets/Code/Core/**,
// Assets/Modules/*/Core/** and Tests/** into one script module, then calls each test class's
// `public static List<string> Run()` (a Tests/<Area>/<Name>Tests.csx file declares class <Name>Tests) and prints the
// failures it returns.
// Names resolve as in s&box minus the engine (SuperuserTestResolver): the System types and members s&box's TypeLibrary
// lets scripts reach, plus the intrinsic math types from Sandbox.System.dll. A file that declares anything with another
// type (GameObject, Json, TimeSpan, ...) doesn't compile here and is left out, and every file left out counts as a
// problem: Core must stay engine-free (the layering check). Breen binds names inside method bodies only when they run,
// so a body is checked when a test reaches it. Exit code 0 only when that holds and every test passes.
// Breen.dll and Sandbox.System.dll come from the installed s&box: SUPERUSER_SANDBOX_MANAGED (its bin/managed folder),
// else the usual Steam install.

// Instructions a test may run: s&box's limit per script entry, so a test that passes here also fits in the game.
// A test class that really needs more declares `public const int Budget = …;` and says why.
const int GameBudget = 10_000_000;

// Only for a test's Prepare(): building large fixtures, which isn't game code
const int Budget = 2_000_000_000;
const int MaximumSteps = 10_000;

var root = FindRoot( Directory.GetCurrentDirectory() );
if ( root is null )
{
	Console.WriteLine( "Run this inside the addon (no superuser.sbproj found above the current folder)." );
	return 2;
}

var sandboxSystem = FindSandboxSystem();
if ( sandboxSystem is null )
{
	Console.WriteLine( "Sandbox.System.dll not found: set SUPERUSER_SANDBOX_MANAGED to s&box's bin/managed folder." );
	return 2;
}

var files = new List<string>();
AddAll( files, Path.Combine( root, "Assets", "Code", "Core" ) );
var modules = Path.Combine( root, "Assets", "Modules" );
if ( Directory.Exists( modules ) )
	foreach ( var moduleFolder in Directory.GetDirectories( modules ).OrderBy( x => x, StringComparer.Ordinal ) )
		AddAll( files, Path.Combine( moduleFolder, "Core" ) );
var tests = new List<string>();
AddAll( tests, Path.Combine( root, "Tests" ) );
files.AddRange( tests );

var resolver = new SuperuserTestResolver( sandboxSystem );
var extensions = new List<Type> { typeof( Enumerable ) };
foreach ( var name in new[] { "Sandbox.SandboxSystemExtensions", "MathX" } )
{
	var type = sandboxSystem.GetType( name );
	if ( type is not null ) extensions.Add( type );
}

var system = new ScriptSystem( new ScriptSystemOptions { Resolver = resolver, ExtensionTypes = extensions } );
var dropped = new Dictionary<string, string>();
ScriptModule module = null;

// Leave out the files that don't compile until the rest does (a file may fail only because one it uses was left out)
for ( int round = 0; round <= files.Count; round++ )
{
	module?.Dispose();
	module = new ScriptModule( system, Budget, null, null, new ScriptAssemblyOptions { Name = "superuser_tests" }, "superuser_tests" );
	var changes = files.Where( f => !dropped.ContainsKey( f ) ).Select( f => ScriptFileChange.Add( ScriptDocument.Parse( File.ReadAllText( f ), f ) ) ).ToList();
	if ( changes.Count == 0 ) break;
	string thrown = null;
	string thrownFile = null;
	try
	{
		module.ApplyBatch( changes, default );
	}
	catch ( Exception e )
	{
		// A compile error throws before any diagnostics exist; its script frame names the file to leave out
		var frame = ScriptStackTrace.GetFrames( e ).FirstOrDefault( x => files.Contains( x.FilePath ) );
		thrownFile = frame?.FilePath;
		thrown = frame is null ? e.Message : $"({frame.Line},{frame.Column}): {(e as ScriptException)?.Code} {e.Message}";
	}

	var broken = module.Diagnostics.Where( d => d.Severity == Severity.Error && d.FilePath is not null ).GroupBy( d => d.FilePath ).ToList();
	if ( broken.Count == 0 )
	{
		if ( thrown is null ) break;
		if ( thrownFile is null || dropped.ContainsKey( thrownFile ) )
		{
			Console.WriteLine( "Loading failed: " + thrown );
			return 2;
		}

		dropped[thrownFile] = thrown;
		continue;
	}

	foreach ( var file in broken )
	{
		var first = file.First();
		dropped[file.Key] = $"({first.Line},{first.Column}): {first.Code} {first.Message}";
	}
}

var problems = dropped.Count;
foreach ( var pair in dropped.OrderBy( x => x.Key, StringComparer.Ordinal ) )
	Console.WriteLine( $"NOT ENGINE-FREE {Path.GetRelativePath( root, pair.Key )}{pair.Value}" );

// Breen turns each script method into IL the first time it runs, one at a time: most of a run's time. Compile them all
// on spare cores meanwhile (a method a test reaches first is compiled by the test, the same Lazy, once).
var warming = new CancellationTokenSource();
var bodies = MethodBodies( module );
var warmup = Task.Run( () => WarmMethods( bodies, warming.Token ) );

foreach ( var test in tests )
{
	var name = Path.GetFileNameWithoutExtension( test );
	if ( !name.EndsWith( "Tests" ) ) continue;
	if ( dropped.ContainsKey( test ) )
	{
		Console.WriteLine( $"FAIL {name}: didn't compile" );
		continue;
	}

	var started = System.Diagnostics.Stopwatch.StartNew();
	try
	{
		var source = File.ReadAllText( test );
		var budget = source.Contains( "public const int Budget" ) ? module.Run<int>( $"return {name}.Budget;", null, GameBudget ) : GameBudget;

		// A staged test: `State Prepare()` builds fixtures (not game code, so the large budget), then `bool Step( State s )`
		// runs once per simulated frame within s&box's limit (or the test's tighter StepBudget) until it returns true, and
		// `Run( State s )` checks the outcome. The state lives between frames as a script object, like a component's fields.
		var staged = source.Contains( " Prepare()" ) && source.Contains( " Step( " );
		Dictionary<string, object> inputs = null;
		if ( staged )
		{
			inputs = new Dictionary<string, object> { ["State"] = module.Run<object>( $"return {name}.Prepare();", null, Budget ) };
			var stepBudget = source.Contains( "public const int StepBudget" ) ? module.Run<int>( $"return {name}.StepBudget;", null, GameBudget ) : GameBudget;
			var finished = false;
			for ( var frame = 0; frame < MaximumSteps && !finished; frame++ )
			{
				try
				{
					finished = module.Run<bool>( $"return {name}.Step( State );", inputs, stepBudget );
				}
				catch ( Exception e )
				{
					throw new Exception( $"frame {frame + 1}: {e.Message}" );
				}
			}

			if ( !finished ) throw new Exception( $"Step() didn't finish within {MaximumSteps} frames." );
		}

		var call = staged ? $"{name}.Run( State )" : $"{name}.Run()";
		var report = module.Run<string>( $"var f = {call};\nreturn f.Count + \"\\n\" + string.Join( \"\\n\", f );", inputs, budget );
		var lines = report.Split( '\n' );
		var count = int.Parse( lines[0] );
		if ( count == 0 )
		{
			Console.WriteLine( $"pass {name} ({started.ElapsedMilliseconds} ms)" );
			continue;
		}

		problems++;
		Console.WriteLine( $"FAIL {name}: {count} failure(s)" );
		foreach ( var line in lines.Skip( 1 ) ) Console.WriteLine( "    " + line );
	}
	catch ( Exception e )
	{
		problems++;
		Console.WriteLine( $"FAIL {name}: {e.Message}" );
	}
}

warming.Cancel();
warmup.Wait();
Console.WriteLine( problems == 0 ? "All passed." : $"{problems} problem(s)." );
return problems == 0 ? 0 : 1;

static string FindRoot( string from )
{
	for ( var dir = new DirectoryInfo( from ); dir is not null; dir = dir.Parent )
		if ( File.Exists( Path.Combine( dir.FullName, "superuser.sbproj" ) ) ) return dir.FullName;
	return null;
}

// Every method body factory of the module's IL cache, read before any test runs (running a test adds to the cache).
// Reaches into Breen's private cache, so it gives up quietly if a Breen version names it differently: the tests then
// compile as they go.
static List<object> MethodBodies( ScriptModule module )
{
	const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
	var factories = new List<object>();
	var cache = typeof( ScriptModule ).GetField( "compilationCache", flags )?.GetValue( module );
	if ( cache?.GetType().GetField( "bodies", flags )?.GetValue( cache ) is not System.Collections.IDictionary bodies ) return factories;
	foreach ( var body in bodies.Values )
		if ( body.GetType().GetProperty( "Factory" )?.GetValue( body ) is { } factory ) factories.Add( factory );
	return factories.Distinct().ToList();
}

// Compiles the bodies on up to 8 threads (Breen's own WarmupAsync uses one)
static void WarmMethods( List<object> factories, CancellationToken token )
{
	try
	{
		var threads = Math.Clamp( Environment.ProcessorCount - 2, 1, 8 );
		Parallel.ForEach( factories, new ParallelOptions { MaxDegreeOfParallelism = threads, CancellationToken = token }, factory =>
		{
			// A body that fails to compile reports it when a test calls it
			try { factory.GetType().GetProperty( "Value" ).GetValue( factory ); } catch ( TargetInvocationException ) { }
		} );
	}
	catch ( OperationCanceledException ) { }
}

static Assembly FindSandboxSystem()
{
	var home = Environment.GetFolderPath( Environment.SpecialFolder.UserProfile );
	var folders = new[]
	{
		Environment.GetEnvironmentVariable( "SUPERUSER_SANDBOX_MANAGED" ),
		Path.Combine( home, ".local/share/Steam/steamapps/common/sbox/bin/managed" ),
		@"C:\Program Files (x86)\Steam\steamapps\common\sbox\bin\managed",
	};

	foreach ( var folder in folders )
	{
		if ( string.IsNullOrEmpty( folder ) ) continue;
		var path = Path.Combine( folder, "Sandbox.System.dll" );
		if ( !File.Exists( path ) ) continue;
		AppDomain.CurrentDomain.AssemblyResolve += ( s, e ) =>
		{
			var wanted = Path.Combine( folder, new AssemblyName( e.Name ).Name + ".dll" );
			return File.Exists( wanted ) ? Assembly.LoadFrom( wanted ) : null;
		};
		return Assembly.LoadFrom( path );
	}

	return null;
}

static void AddAll( List<string> into, string folder )
{
	if ( !Directory.Exists( folder ) ) return;
	into.AddRange( Directory.GetFiles( folder, "*.csx", SearchOption.AllDirectories ).OrderBy( x => x, StringComparer.Ordinal ) );
}

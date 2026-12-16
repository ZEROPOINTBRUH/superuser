using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Reflection;
using Breen;

record CompileProblem( string File, int Line, int Column, string Code, string Message );

// Publishes the scripts into one Breen module as the editor's ScriptSystem.LoadResourceFiles does: networking code
// generation, one batch of every file, and on failure the failing file left out and the rest tried again (so one bad
// file doesn't hide the others). Then the checks for what publishes but fails when it runs: names Breen leaves to be
// looked up at run time that nothing defines, and method bodies that don't compile (Breen compiles a body the first
// time it runs).
static class SuperuserCompiler
{
	const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
	static readonly System.Text.RegularExpressions.Regex DependencyType = new( @"(?:requires unavailable type|depends on pending declaration) '([^']+)'" );

	public static List<CompileProblem> Compile( SuperuserEngine engine, Dictionary<string, string> sources )
	{
		var declarations = Declarations( sources, out var topLevel );
		var problems = new List<CompileProblem>();
		var remaining = new Dictionary<string, string>( sources, StringComparer.Ordinal );
		var droppedTypes = new HashSet<string>( StringComparer.Ordinal );
		for ( int round = 0; round <= sources.Count && remaining.Count > 0; round++ )
		{
			var found = new List<CompileProblem>();
			var generated = engine.GenerateFiles( remaining, found );
			if ( generated != null && Publish( engine, generated, declarations, found ) is { } code )
			{
				problems.AddRange( found );
				// Names of the types in dropped files are missing because of those files' own errors
				var known = new HashSet<string>( topLevel, StringComparer.Ordinal );
				known.UnionWith( droppedTypes );
				problems.AddRange( UnresolvedNames( code.Module, code.Code, known ) );
				problems.AddRange( BrokenBodies( code.Module ) );
				return problems;
			}

			// Like the editor, leave the failing files out and publish the rest. A file whose only errors are needing
			// another script type that isn't ready waits for the next round (its cause is elsewhere), unless it needs a
			// type already left out (then it goes too, unreported: the cause was reported). With causes only in such
			// cycles, the first failing file goes, as the editor drops one file a round.
			problems.AddRange( found.Where( p => string.IsNullOrEmpty( p.File ) ) );
			var failing = found.Where( p => remaining.ContainsKey( p.File ?? "" ) ).ToList();
			if ( failing.Count == 0 ) return problems;
			string Needs( CompileProblem p ) => p.Code == "SCR_DEPENDENCY" && DependencyType.Match( p.Message ) is { Success: true } m
				? declarations.Keys.FirstOrDefault( t => System.Text.RegularExpressions.Regex.IsMatch( m.Groups[1].Value, $@"\b{t}\b" ) ) : null;
			var byFile = failing.GroupBy( p => p.File ).ToList();
			var causes = byFile.Where( g => g.Any( p => Needs( p ) is null ) ).Select( g => g.Key ).ToList();
			var consequences = byFile.Where( g => g.All( p => Needs( p ) is { } t && droppedTypes.Contains( t ) ) ).Select( g => g.Key ).ToList();
			if ( causes.Count == 0 && consequences.Count == 0 ) causes.Add( failing[0].File );
			problems.AddRange( failing.Where( p => causes.Contains( p.File ) ) );
			foreach ( var file in causes.Concat( consequences ) )
			{
				remaining.Remove( file );
				droppedTypes.UnionWith( declarations.Where( d => d.Value == file ).Select( d => d.Key ) );
			}
		}
		return problems;
	}

	// Each script type's file, and the names declared at the top level of any file (module variables)
	static Dictionary<string, string> Declarations( Dictionary<string, string> sources, out HashSet<string> topLevel )
	{
		var options = new CSharpParseOptions( LanguageVersion.CSharp14, Microsoft.CodeAnalysis.DocumentationMode.None, Microsoft.CodeAnalysis.SourceCodeKind.Script );
		var types = new Dictionary<string, string>( StringComparer.Ordinal );
		topLevel = new HashSet<string>( StringComparer.Ordinal );
		foreach ( var (file, text) in sources )
		{
			var root = (CompilationUnitSyntax)CSharpSyntaxTree.ParseText( text, options, file ).GetRoot();
			foreach ( var type in root.Members.OfType<BaseTypeDeclarationSyntax>() ) types.TryAdd( type.Identifier.ValueText, file );
			foreach ( var field in root.Members.OfType<FieldDeclarationSyntax>() )
				foreach ( var v in field.Declaration.Variables ) topLevel.Add( v.Identifier.ValueText );
			foreach ( var statement in root.Members.OfType<GlobalStatementSyntax>() )
				if ( statement.Statement is LocalDeclarationStatementSyntax local )
					foreach ( var v in local.Declaration.Variables ) topLevel.Add( v.Identifier.ValueText );
		}
		return types;
	}

	sealed record Published( ScriptModule Module, object Code );

	// The published module, or null when publication failed (its errors added to `errors`)
	static Published Publish( SuperuserEngine engine, Dictionary<string, string> sources, Dictionary<string, string> declarations, List<CompileProblem> errors )
	{
		var invalid = new List<(Type Type, string Message)>();
		var module = new ScriptModule( engine.Scripts, null, null, new ScriptAssemblyOptions
		{
			Name = "Sandbox.Game.Scripts",
		}, "Sandbox.Game.Scripts" );
		var changes = sources.OrderBy( p => p.Key, StringComparer.Ordinal ).Select( p => ScriptFileChange.Add( ScriptDocument.Parse( p.Value, p.Key ) ) ).ToList();

		object code = null;
		try
		{
			// ApplyBatch in its two steps, so the prepared code stays reachable for the name check
			using var update = module.PrepareBatch( changes, default );
			code = Get( Get( update, "State" ), "Code" );
			try { typeof( ScriptModule ).GetMethod( "ApplyUpdate", Instance ).Invoke( module, new object[] { update, default( CancellationToken ) } ); }
			catch ( TargetInvocationException e ) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture( e.InnerException ).Throw(); }
		}
		catch ( Exception e )
		{
			var frames = ScriptStackTrace.GetFrames( e );
			var codeName = (e as ScriptException)?.Code ?? "SCR_LOAD";
			// A type check names a type, not a place: put it on the type's file
			foreach ( var (type, message) in invalid ) errors.Add( new CompileProblem( declarations.GetValueOrDefault( type.Name, "" ), 1, 1, "SCR_LOAD", message ) );
			if ( invalid.Count == 0 )
			{
				if ( frames.Count == 0 ) errors.Add( new CompileProblem( "", 0, 0, codeName, e.Message ) );
				foreach ( var frame in frames ) errors.Add( new CompileProblem( frame.FilePath, frame.Line, frame.Column, codeName, e.Message ) );
			}
			// A publication failure usually hides its cause: a declaration left out because a type it names is unavailable
			try
			{
				foreach ( var d in PendingDeclarations( module, changes ) )
					if ( d.Message.Contains( "requires unavailable" ) ) errors.Add( From( d ) );
			}
			catch ( Exception pending )
			{
				errors.Add( new CompileProblem( "", 0, 0, "SCR_TOOL", pending.GetType().Name + " while reading pending declarations: " + pending.Message ) );
			}
			errors.AddRange( module.Diagnostics.Where( d => d.Severity == Severity.Error ).Select( From ) );
			return null;
		}

		var problems = module.Diagnostics.Where( d => d.Severity == Severity.Error ).Select( From ).ToList();
		if ( problems.Count > 0 ) { errors.AddRange( problems ); return null; }
		invalid.AddRange( engine.ValidateTypes( module.Types ) );
		foreach ( var (type, message) in invalid ) errors.Add( new CompileProblem( declarations.GetValueOrDefault( type.Name, "" ), 1, 1, "SCR_LOAD", message ) );
		if ( invalid.Count > 0 ) return null;
		return new Published( module, code );
	}

	static CompileProblem From( Diagnostic d ) => new( d.FilePath, d.Line, d.Column, d.Code, d.Message );

	// Declarations Breen couldn't make ready, with the reason (ScriptModule.FindReadyDeclarations over every type)
	static List<Diagnostic> PendingDeclarations( ScriptModule module, List<ScriptFileChange> changes )
	{
		var moduleType = typeof( ScriptModule );
		var sourceType = moduleType.GetNestedType( "TypeSource", BindingFlags.NonPublic );
		var declarations = (System.Collections.IDictionary)Activator.CreateInstance( typeof( Dictionary<,> ).MakeGenericType( typeof( string ), sourceType ), StringComparer.Ordinal );
		foreach ( var change in changes )
		{
			var root = Get( change.Document, "Root" ) as Microsoft.CodeAnalysis.CSharp.Syntax.CompilationUnitSyntax;
			foreach ( var member in root.Members.OfType<Microsoft.CodeAnalysis.CSharp.Syntax.BaseTypeDeclarationSyntax>() )
				declarations[member.Identifier.ValueText] = Activator.CreateInstance( sourceType, change.Document, member );
		}
		var args = new object[] { declarations, null };
		moduleType.GetMethod( "FindReadyDeclarations", Instance ).Invoke( module, args );
		return (List<Diagnostic>)args[1] ?? new List<Diagnostic>();
	}

	// Breen compiles a name it can't resolve inside a method as a late-bound module name: it publishes, and a read
	// (LoadName) fails with SCR_NAME only when the line runs, while a write (StoreName) quietly makes a module-wide
	// variable that every instance shares (a field lost in an edit, a misspelt helper). Resolve each such name now, as
	// ScriptModule.ReadName would; `known` are the top-level variables and the types of files left out. Type
	// operations (`is T`, `as T`, casts, typed foreach and declarations) are late-bound too: a type that doesn't exist
	// (one the game removed) publishes and throws "Type 'T' is unavailable" when the line runs. Resolve each now, as
	// TypeOperationSite.Resolve does.
	static List<CompileProblem> UnresolvedNames( ScriptModule module, object code, HashSet<string> known )
	{
		var problems = new List<CompileProblem>();
		var runtime = typeof( ScriptModule ).GetProperty( "FileRuntime", Instance ).GetValue( module );
		var resolve = code.GetType().GetMethod( "ResolveReceiverType", Instance );
		var names = (string[])Get( code, "Names" );
		var constants = (Array)Get( code, "Constants" );
		var document = (ScriptDocument)Get( code, "Document" );
		var locate = typeof( ScriptDocument ).GetMethod( "LocateDiagnostic", Instance );
		// A method group (Superuser.Reply( Now )) is lowered as a name too; those bind to the script types' own methods
		var methods = new HashSet<string>( StringComparer.Ordinal );
		foreach ( var scriptType in (Array)Get( code, "ScriptClasses" ) )
			foreach ( var method in ((Type)Get( scriptType, "Type" )).GetMethods( Instance | BindingFlags.Static | BindingFlags.DeclaredOnly ) )
				methods.Add( method.Name );
		var seen = new HashSet<(int, int)>();
		void Report( object instruction, string code, string message )
		{
			var span = (SourceSpan)Get( instruction, "Span" );
			if ( !seen.Add( (span.Start, span.Length) ) ) return;
			problems.Add( From( (Diagnostic)locate.Invoke( document, new object[] { new Diagnostic( code, Severity.Error, message, span ) } ) ) );
		}
		foreach ( var instruction in (Array)Get( code, "Instructions" ) )
		{
			var op = Get( instruction, "Op" ).ToString();
			if ( op == "TypeOperation" )
			{
				if ( TypeProblem( constants.GetValue( (int)Get( instruction, "ConstantIndex" ) ), runtime ) is { } problem && !known.Any( t => problem.Contains( $"'{t}'" ) ) )
					Report( instruction, "SCR_TYPE", problem + " (fails when this line runs)" );
				continue;
			}
			var store = op is "StoreName" or "StoreNameBound";
			if ( !store && op is not ("LoadName" or "LoadModuleName") ) continue;
			var name = names[(int)Get( instruction, "Slot" )];
			if ( known.Contains( name ) || methods.Contains( name ) || (!store && resolve.Invoke( code, new[] { runtime, instruction } ) != null) ) continue;
			Report( instruction, "SCR_NAME", store
				? $"Assignment to '{name}', which nothing declares: it makes a module-wide variable shared by every instance, not a field."
				: $"Name '{name}' is unavailable in this script module (fails when this line runs)." );
		}
		return problems;
	}

	// Why a type operation's type won't resolve when it runs, or null
	static string TypeProblem( object constant, object runtime )
	{
		var site = constant.GetType().GetMethod( "ToObject" )?.Invoke( constant, null );
		if ( site is null || site.GetType().Name != "TypeOperationSite" ) return null;
		try
		{
			site.GetType().GetMethod( "Resolve", Instance ).Invoke( site, new[] { runtime } );
			return null;
		}
		catch ( TargetInvocationException e ) when ( e.InnerException is ScriptException failure )
		{
			return failure.Message;
		}
	}

	// Compiles every method body to IL now, as the editor's background warmup does; a body that fails throws when the
	// method first runs
	static List<CompileProblem> BrokenBodies( ScriptModule module )
	{
		var problems = new List<CompileProblem>();
		var cache = typeof( ScriptModule ).GetField( "compilationCache", Instance )?.GetValue( module );
		if ( cache?.GetType().GetField( "bodies", Instance )?.GetValue( cache ) is not System.Collections.IDictionary bodies ) return problems;
		foreach ( var body in bodies.Values )
		{
			if ( body.GetType().GetProperty( "Factory" )?.GetValue( body ) is not { } factory ) continue;
			try { factory.GetType().GetProperty( "Value" ).GetValue( factory ); }
			catch ( TargetInvocationException e )
			{
				var inner = e.InnerException;
				while ( inner is TargetInvocationException || (inner?.InnerException != null && inner is not ScriptException) ) inner = inner.InnerException;
				var frame = ScriptStackTrace.GetFrames( inner ).FirstOrDefault();
				problems.Add( new CompileProblem( frame?.FilePath ?? "", frame?.Line ?? 0, frame?.Column ?? 0, (inner as ScriptException)?.Code ?? "SCR_BODY", $"{inner?.Message} (fails when this method first runs)" ) );
			}
		}
		return problems;
	}

	static object Get( object o, string name )
	{
		var type = o.GetType();
		if ( type.GetProperty( name, Instance ) is { } property ) return property.GetValue( o );
		return (type.GetField( name, Instance ) ?? throw new MissingMemberException( $"{type.FullName}.{name} not found: the installed Breen changed what this tool reaches into." )).GetValue( o );
	}
}

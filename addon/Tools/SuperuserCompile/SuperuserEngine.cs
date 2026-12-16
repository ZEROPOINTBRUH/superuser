using System.Reflection;
using Breen;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// The installed s&box as the editor's game context sees it: the engine assemblies and the Sandbox game package in a
// TypeLibrary filled the way Game.InitTypeLibrary fills it, the engine's own script resolver over that library
// (Sandbox.TypeLibraryScriptResolver, internal), and the engine's networking code generation (Sandbox.CodeGenerator).
// Internal engine members are reached by reflection; each lookup throws with its name if an engine update renames it.
sealed class SuperuserEngine
{
	const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
	const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

	// The assemblies Game.InitTypeLibrary adds besides the game: Vector3, BaseFileSystem, TypeLibrary, EngineLoop,
	// ActionGraph and BaseGameMount's
	static readonly string[] EngineAssemblies = { "Sandbox.System", "Sandbox.Filesystem", "Sandbox.Reflection", "Sandbox.Engine", "Facepunch.ActionGraphs", "Sandbox.Mounting" };

	public string Managed { get; }
	public string GamePath { get; }
	public IScriptTypeResolver Resolver { get; private set; }
	public ScriptSystem Scripts { get; private set; }
	public IReadOnlyList<Type> Extensions { get; private set; }
	public Type GlobalStatics { get; private set; }

	readonly List<Assembly> assemblies = new();
	object library;
	MethodInfo libraryGetType;
	PropertyInfo targetType;
	Type resolverType;

	SuperuserEngine( string managed, string gamePath )
	{
		Managed = managed;
		GamePath = gamePath;
	}

	// SUPERUSER_SANDBOX_MANAGED (s&box's bin/managed), else the usual Steam installs. The game package is
	// SUPERUSER_SANDBOX_GAME, else the newest package.facepunch.sandbox.dll the install built under addons/sandbox/.bin.
	public static string FindManaged()
	{
		var home = Environment.GetFolderPath( Environment.SpecialFolder.UserProfile );
		var folders = new[]
		{
			Environment.GetEnvironmentVariable( "SUPERUSER_SANDBOX_MANAGED" ),
			Path.Combine( home, ".local/share/Steam/steamapps/common/sbox/bin/managed" ),
			@"C:\Program Files (x86)\Steam\steamapps\common\sbox\bin\managed",
		};
		return folders.FirstOrDefault( f => !string.IsNullOrEmpty( f ) && File.Exists( Path.Combine( f, "Breen.dll" ) ) );
	}

	// The Sandbox game the editor loads for a project whose parent is facepunch.sandbox: the package the install builds
	// from its own addons/sandbox under addons/sandbox/.bin/<hash>/ (the newest if several). Null when there is none.
	public static string FindGame( string managed )
	{
		var given = Environment.GetEnvironmentVariable( "SUPERUSER_SANDBOX_GAME" );
		if ( !string.IsNullOrEmpty( given ) ) return File.Exists( given ) ? given : null;
		var bin = new DirectoryInfo( Path.Combine( managed, "..", "..", "addons", "sandbox", ".bin" ) );
		if ( !bin.Exists ) return null;
		return bin.GetFiles( "package.facepunch.sandbox.dll", SearchOption.AllDirectories ).OrderByDescending( f => f.LastWriteTimeUtc ).FirstOrDefault()?.FullName;
	}

	public static SuperuserEngine Load( string managed, string gamePath )
	{
		var engine = new SuperuserEngine( managed, gamePath );
		engine.LoadAssemblies();
		engine.BuildResolver();
		return engine;
	}

	void LoadAssemblies()
	{
		foreach ( var name in EngineAssemblies ) assemblies.Add( Assembly.Load( name ) );
		if ( GamePath != null ) assemblies.Add( Assembly.LoadFrom( GamePath ) );
	}

	Assembly Named( string name ) => assemblies.First( a => a.GetName().Name == name );

	void BuildResolver()
	{
		var engine = Named( "Sandbox.Engine" );
		resolverType = engine.GetType( "Sandbox.TypeLibraryScriptResolver", true );
		var ctor = resolverType.GetConstructors( Instance ).Single();
		var libraryType = ctor.GetParameters()[0].ParameterType;
		library = Activator.CreateInstance( libraryType, Instance, null, null, null );

		var rpc = engine.GetType( "Sandbox.RpcAttribute", true );
		Field( libraryType, "ShouldExposePrivateMember" ).SetValue( library, (Func<MemberInfo, bool>)(m => m.IsDefined( rpc, true )) );
		Method( libraryType, "AddIntrinsicTypes" ).Invoke( library, null );
		var add = libraryType.GetMethod( "AddAssembly", Instance, new[] { typeof( Assembly ), typeof( bool ) } ) ?? throw Missing( libraryType, "AddAssembly" );
		foreach ( var name in EngineAssemblies ) add.Invoke( library, new object[] { Named( name ), false } );
		if ( GamePath != null ) add.Invoke( library, new object[] { assemblies.Last(), true } );

		libraryGetType = libraryType.GetMethods( Instance ).FirstOrDefault( m => m.Name == "GetType" && !m.IsGenericMethod
			&& m.GetParameters().Select( p => p.ParameterType ).SequenceEqual( new[] { typeof( string ), typeof( bool ) } ) ) ?? throw Missing( libraryType, "GetType" );
		targetType = libraryGetType.ReturnType.GetProperty( "TargetType" ) ?? throw Missing( libraryGetType.ReturnType, "TargetType" );
		Resolver = (IScriptTypeResolver)ctor.Invoke( new[] { library } );

		// As Sandbox.ScriptSystem's constructor sets up its Breen runtime
		Type Find( string name ) => assemblies.Select( a => a.GetType( name ) ).FirstOrDefault( t => t != null ) ?? throw new TypeLoadException( name + " not found in the engine." );
		Extensions = new List<Type> { Find( "Sandbox.SandboxSystemExtensions" ), typeof( Enumerable ), Find( "Sandbox.MathX" ), Find( "Sandbox.SandboxGameExtensions" ) };
		GlobalStatics = engine.GetType( "Sandbox.Internal.GlobalGameNamespace", true );
		Scripts = new ScriptSystem( new ScriptSystemOptions { Resolver = Resolver, GlobalStaticTypes = new[] { GlobalStatics }, ExtensionTypes = Extensions } );
	}

	// The engine's ScriptSystem.ValidateTypes, run before a batch replaces the module's assembly: a script type may not
	// share a full name with a registered type, and code-generator attributes other than networking are refused.
	public List<(Type Type, string Message)> ValidateTypes( IReadOnlyList<Type> types )
	{
		var problems = new List<(Type, string)>();
		var codeGenerator = Named( "Sandbox.System" ).GetType( "Sandbox.CodeGeneratorAttribute" )
			?? assemblies.Select( a => a.GetType( "Sandbox.CodeGeneratorAttribute" ) ).First( t => t != null );
		var isNetworking = resolverType.GetMethod( "IsNetworkingAttribute", Static, new[] { typeof( Type ) } ) ?? throw Missing( resolverType, "IsNetworkingAttribute" );
		foreach ( var type in types )
		{
			var registered = libraryGetType.Invoke( library, new object[] { type.FullName, true } );
			if ( registered != null && ((Type)targetType.GetValue( registered )).Assembly != type.Assembly )
				problems.Add( (type, $"A type named '{type.FullName}' is already registered.") );
			foreach ( var member in type.GetMembers( BindingFlags.DeclaredOnly | Instance | Static ).Prepend( type ) )
				foreach ( var attribute in member.GetCustomAttributesData() )
					if ( attribute.AttributeType.IsDefined( codeGenerator, true ) && !(bool)isNetworking.Invoke( null, new object[] { attribute.AttributeType } ) )
						problems.Add( (type, $"[{attribute.AttributeType.Name}] on {type.Name}.{member.Name} requires C# code generation and is not supported on script declarations.") );
		}
		return problems;
	}

	// The engine's ScriptSystem.GenerateFiles: when any file uses a networking attribute ([Sync], [Rpc.*]), every file
	// that declares types goes through the addon code generator, and the networking files are replaced by its output
	// (their top-level statements appended). Returns the sources to compile, or the generator's errors.
	public Dictionary<string, string> GenerateFiles( Dictionary<string, string> sources, List<CompileProblem> errors )
	{
		var isNetworkingName = resolverType.GetMethod( "IsNetworkingAttributeName", Static, new[] { typeof( string ) } ) ?? throw Missing( resolverType, "IsNetworkingAttributeName" );
		var options = new CSharpParseOptions( LanguageVersion.CSharp14, DocumentationMode.Parse, SourceCodeKind.Script );
		var roots = sources.ToDictionary( p => p.Key, p => (CompilationUnitSyntax)CSharpSyntaxTree.ParseText( p.Value, options, p.Key ).GetRoot(), StringComparer.Ordinal );
		var networking = roots.Where( p => p.Value.DescendantNodes().OfType<AttributeSyntax>()
			.Any( a => (bool)isNetworkingName.Invoke( null, new object[] { string.Concat( a.Name.DescendantTokens().Select( t => t.ValueText ) ) } ) ) )
			.Select( p => p.Key ).ToHashSet( StringComparer.Ordinal );
		if ( networking.Count == 0 ) return sources;

		var generator = new Sandbox.CodeGenerator
		{
			AssemblyName = "Sandbox.Game.Scripts",
			Defines = Array.Empty<string>(),
			GlobalUsings = new[] { "System", "System.Collections.Generic", "System.Linq", "System.Threading.Tasks", "Sandbox" },
		};
		var generatorType = typeof( Sandbox.CodeGenerator );
		var forScripts = generatorType.GetProperty( "ForScriptRuntime", Instance );
		if ( forScripts is not null ) forScripts.SetValue( generator, true );
		var profile = generatorType.GetProperty( "Profile", Instance );
		if ( profile is not null ) profile.SetValue( generator, Enum.Parse( profile.PropertyType, "Script" ) );
		foreach ( var reference in References() )
			if ( reference is not null ) generator.AddReference( reference );

		var paths = networking.ToHashSet( StringComparer.OrdinalIgnoreCase );
		var companion = 0;
		foreach ( var (path, root) in roots.OrderBy( p => p.Key, StringComparer.Ordinal ) )
		{
			if ( !root.Members.Any( IsTypeDeclaration ) ) continue;
			var name = path;
			var text = Mask( root, m => !IsTypeDeclaration( m ) );
			if ( !networking.Contains( path ) )
			{
				do name = $"__script_companion_{companion++}.csx"; while ( !paths.Add( name ) );
				text = "#line 1 " + Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral( path, true ) + "\n" + text;
			}
			generator.AddFile( name, text );
		}

		var result = generator.GenerateAsync().GetAwaiter().GetResult();
		if ( !result.Success )
		{
			foreach ( var error in result.Diagnostics.Where( d => d.Severity == DiagnosticSeverity.Error ) )
			{
				var at = error.Location.GetMappedLineSpan();
				errors.Add( new CompileProblem( at.IsValid ? at.Path : "", at.IsValid ? at.StartLinePosition.Line + 1 : 0, at.IsValid ? at.StartLinePosition.Character + 1 : 0, "SCR_CODEGEN", error.GetMessage() ) );
			}
			return null;
		}

		var generated = new Dictionary<string, string>( sources, StringComparer.Ordinal );
		foreach ( var file in result.Files )
		{
			if ( file.SourcePath == null ) { generated.Add( file.Path, file.Text ); continue; }
			if ( !networking.Contains( file.SourcePath ) ) continue;
			var text = new System.Text.StringBuilder( file.Text );
			foreach ( var member in roots[file.SourcePath].Members.Where( m => !IsTypeDeclaration( m ) ) )
			{
				var at = member.GetLocation().GetMappedLineSpan();
				text.Append( $"\n#line {at.StartLinePosition.Line + 1} {Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral( at.Path, true )}\n" );
				text.Append( member.ToString() );
			}
			generated[file.SourcePath] = text.ToString();
		}
		return generated;
	}

	List<MetadataReference> references;

	// What the engine's code generator compiles scripts against: the framework reference assemblies and every
	// assembly a TypeLibrary type comes from
	public List<MetadataReference> References()
	{
		if ( references != null ) return references;
		var frameworkType = typeof( Sandbox.CodeGenerator ).Assembly.GetType( "Sandbox.FrameworkReferences", true );
		var framework = (System.Collections.IDictionary)frameworkType.GetProperty( "All", Static ).GetValue( null );
		references = framework.Values.Cast<MetadataReference>().ToList();
		var frameworkNames = framework.Keys.Cast<string>().ToHashSet( StringComparer.OrdinalIgnoreCase );
		foreach ( var assembly in LibraryAssemblies() )
		{
			if ( assembly.IsDynamic || assembly == typeof( object ).Assembly || frameworkNames.Contains( assembly.GetName().Name + ".dll" ) ) continue;
			if ( string.IsNullOrEmpty( assembly.Location ) || !File.Exists( assembly.Location ) ) continue;
			references.Add( MetadataReference.CreateFromFile( assembly.Location ) );
		}
		return references;
	}

	readonly Dictionary<string, Type> types = new( StringComparer.Ordinal );

	// The runtime type with this metadata name (Namespace.Outer+Inner`1), from the engine, the game or the framework
	public Type FindType( string fullName, string assemblyName )
	{
		if ( types.TryGetValue( fullName, out var type ) ) return type;
		type = assemblies.Select( a => a.GetType( fullName ) ).FirstOrDefault( t => t != null ) ?? Type.GetType( fullName ) ?? Type.GetType( $"{fullName}, {assemblyName}" );
		return types[fullName] = type;
	}

	IEnumerable<Assembly> LibraryAssemblies()
	{
		var getTypes = library.GetType().GetMethods( Instance ).FirstOrDefault( m => m.Name == "GetTypes" && !m.IsGenericMethod && m.GetParameters().Length == 0 ) ?? throw Missing( library.GetType(), "GetTypes" );
		return ((System.Collections.IEnumerable)getTypes.Invoke( library, null )).Cast<object>().Select( t => ((Type)targetType.GetValue( t )).Assembly ).Distinct();
	}

	static bool IsTypeDeclaration( MemberDeclarationSyntax member ) => member is BaseTypeDeclarationSyntax or BaseNamespaceDeclarationSyntax or DelegateDeclarationSyntax;

	static string Mask( CompilationUnitSyntax root, Func<MemberDeclarationSyntax, bool> remove )
	{
		var changes = root.Members.Where( remove ).Select( m => new Microsoft.CodeAnalysis.Text.TextChange( m.Span, new string( m.ToString().Select( c => c is '\n' or '\r' ? c : ' ' ).ToArray() ) ) );
		return root.SyntaxTree.GetText().WithChanges( changes ).ToString();
	}

	static FieldInfo Field( Type type, string name ) => type.GetField( name, Instance ) ?? throw Missing( type, name );
	static MethodInfo Method( Type type, string name ) => type.GetMethod( name, Instance, Type.EmptyTypes ) ?? throw Missing( type, name );
	static Exception Missing( Type type, string name ) => new MissingMemberException( $"{type.FullName}.{name} not found: the installed s&box changed what this tool reaches into." );
}

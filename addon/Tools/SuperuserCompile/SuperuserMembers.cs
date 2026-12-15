using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Breen binds an instance member when the line runs, against the receiver's run-time type, so a member the engine's
// script access list refuses publishes fine and then throws "GetMember 'PropertyType' is unavailable on
// PropertyDescription". This types every member access with Roslyn (the scripts compiled against the references the
// engine's code generator uses) and asks the engine's resolver whether the receiver's type exposes that member, as
// Breen will: GetMembers( type ), plus GetBaseMembers up an engine base class for a script class's own inherited calls.
// Static members are left to the publication, which binds them; script members, and what Roslyn can't bind (Breen's
// own dialect), are skipped.
static class SuperuserMembers
{
	static readonly HashSet<string> Always = new( StringComparer.Ordinal ) { "ToString", "Equals", "GetHashCode" };

	public static List<CompileProblem> Run( SuperuserEngine engine, Dictionary<string, string> sources )
	{
		// C# 13: C# 14's first-class spans bind array and string calls to MemoryExtensions, where Breen uses Enumerable
		var options = new CSharpParseOptions( LanguageVersion.CSharp13, DocumentationMode.None, SourceCodeKind.Regular );
		// Breen's global statics (Log, Cookie, TypeLibrary) as a static import, so what's reached through them is typed too
		var usings = CSharpSyntaxTree.ParseText( "global using System; global using System.Collections.Generic; global using System.Linq; global using System.Threading.Tasks; global using Sandbox; "
			+ $"global using static {engine.GlobalStatics.FullName};", options );
		var trees = sources.OrderBy( p => p.Key, StringComparer.Ordinal ).Select( p => CSharpSyntaxTree.ParseText( p.Value, options, p.Key ) ).ToList();
		var compilation = CSharpCompilation.Create( "Sandbox.Game.Scripts", trees.Append( usings ), engine.References(), new CSharpCompilationOptions( OutputKind.DynamicallyLinkedLibrary ) );
		var check = new Checker( engine );
		foreach ( var tree in trees )
		{
			var model = compilation.GetSemanticModel( tree );
			foreach ( var node in tree.GetRoot().DescendantNodes() )
			{
				switch ( node )
				{
					case MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access:
						if ( access.Expression is ThisExpressionSyntax or BaseExpressionSyntax ) check.Own( model, access.Name, access );
						else if ( model.GetSymbolInfo( access.Expression ).Symbol is not (INamespaceOrTypeSymbol) )
							check.On( model, access.Name, model.GetTypeInfo( access.Expression ).Type, access );
						break;
					case MemberBindingExpressionSyntax binding when binding.Parent?.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>() is { } conditional:
						check.On( model, binding.Name, Unwrap( model.GetTypeInfo( conditional.Expression ).Type ), binding );
						break;
					// `new T { Member = value }`: the member is T's
					case IdentifierNameSyntax name when name.Parent is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax { Parent: BaseObjectCreationExpressionSyntax created } } set && set.Left == name:
						check.On( model, name, model.GetTypeInfo( created ).Type, name );
						break;
					case SimpleNameSyntax name when IsBare( name ):
						check.Own( model, name, name );
						break;
				}
			}
		}
		return check.Problems;
	}

	// A name used on its own (an implicit this.), not the right side of a member access or part of a type name
	static bool IsBare( SimpleNameSyntax name ) => name.Parent switch
	{
		MemberAccessExpressionSyntax access => access.Expression == name,
		MemberBindingExpressionSyntax or QualifiedNameSyntax or AliasQualifiedNameSyntax => false,
		_ => true,
	};

	static ITypeSymbol Unwrap( ITypeSymbol type ) =>
		type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;

	sealed class Checker( SuperuserEngine engine )
	{
		public List<CompileProblem> Problems { get; } = new();
		readonly Dictionary<Type, List<MemberInfo>> members = new();
		readonly HashSet<(string, int)> seen = new();

		// A member reached through this/base or bare inside a script class: an engine member it inherits
		public void Own( SemanticModel model, SimpleNameSyntax name, ExpressionSyntax at ) =>
			Inherited( model, name, at, model.GetEnclosingSymbol( at.SpanStart )?.ContainingType );

		// An engine member on an instance of a script class: what the first engine class up its bases exposes
		void Inherited( SemanticModel model, SimpleNameSyntax name, ExpressionSyntax at, ITypeSymbol scriptType )
		{
			if ( Member( model, name ) is not { IsStatic: false } member || IsScript( member.ContainingType ) ) return;
			var engineBase = scriptType;
			while ( engineBase != null && IsScript( engineBase ) ) engineBase = engineBase.BaseType;
			if ( engineBase is null || Clr( engineBase ) is not { } type ) return;
			Report( name, at, member, type, includeBase: true );
		}

		public void On( SemanticModel model, SimpleNameSyntax name, ITypeSymbol receiver, ExpressionSyntax at )
		{
			if ( Member( model, name ) is not { } member || IsScript( member.ContainingType ) ) return;
			if ( member is IMethodSymbol { ReducedFrom: { } extension } )
			{
				// Breen looks extensions up by name in its extension types; Roslyn may pick another class's overload
				if ( !engine.Extensions.Any( e => e.GetMethods( BindingFlags.Public | BindingFlags.Static ).Any( m => m.Name == member.Name && m.IsDefined( typeof( System.Runtime.CompilerServices.ExtensionAttribute ), false ) ) ) )
					Add( name, $"Call '{member.Name}' is unavailable: {extension.ContainingType.Name} isn't one of the script extension types (fails when this line runs)." );
				return;
			}
			if ( member.IsStatic || receiver is null or ITypeParameterSymbol or IErrorTypeSymbol || receiver.TypeKind == TypeKind.Dynamic ) return;
			// Pairs from enumerating a Dictionary<,> work although KeyValuePair isn't exposed (SuperuserLint covers the rest)
			if ( receiver.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.KeyValuePair<TKey, TValue>" ) return;
			if ( IsScript( receiver ) ) { Inherited( model, name, at, receiver ); return; }
			if ( Clr( receiver ) is { } type ) Report( name, at, member, type, includeBase: false );
		}

		ISymbol Member( SemanticModel model, SimpleNameSyntax name )
		{
			var symbol = model.GetSymbolInfo( name ).Symbol;
			if ( symbol is not (IPropertySymbol or IFieldSymbol or IMethodSymbol) || Always.Contains( symbol.Name ) ) return null;
			if ( symbol is IMethodSymbol { MethodKind: MethodKind.DelegateInvoke or MethodKind.LocalFunction } ) return null;
			return symbol;
		}

		void Report( SimpleNameSyntax name, ExpressionSyntax at, ISymbol member, Type type, bool includeBase )
		{
			if ( Exposes( type, member, includeBase ) ) return;
			var operation = at.Parent is InvocationExpressionSyntax call && call.Expression == at ? "Call"
				: at.Parent is AssignmentExpressionSyntax assignment && assignment.Left == at ? "SetMember" : "GetMember";
			Add( name, $"{operation} '{member.Name}' is unavailable on {type.Name}: scripts can't reach it (fails when this line runs)." );
		}

		void Add( SyntaxNode node, string message )
		{
			var at = node.GetLocation().GetLineSpan();
			if ( !seen.Add( (at.Path, node.SpanStart) ) ) return;
			Problems.Add( new CompileProblem( at.Path, at.StartLinePosition.Line + 1, at.StartLinePosition.Character + 1, "SCR_MEMBER", message ) );
		}

		// Whether the resolver lists a member of that name and kind (a method: one taking as many arguments)
		bool Exposes( Type type, ISymbol member, bool includeBase )
		{
			var list = Members( type, includeBase );
			return member switch
			{
				IMethodSymbol method => list.OfType<MethodInfo>().Any( m => m.Name == method.Name && m.GetParameters().Length == method.Parameters.Length ),
				IPropertySymbol { IsIndexer: true } => list.OfType<PropertyInfo>().Any( p => p.GetIndexParameters().Length > 0 ),
				IPropertySymbol property => list.Any( m => m is PropertyInfo or FieldInfo && m.Name == property.Name ),
				_ => list.Any( m => m is FieldInfo or PropertyInfo && m.Name == member.Name ),
			};
		}

		List<MemberInfo> Members( Type type, bool includeBase )
		{
			if ( members.TryGetValue( type, out var list ) && !includeBase ) return list;
			if ( list is null )
			{
				list = new List<MemberInfo>();
				engine.Resolver.GetMembers( type, list );
				members[type] = list;
			}
			if ( !includeBase ) return list;
			var all = new List<MemberInfo>( list );
			for ( var t = type; t != null; t = t.BaseType ) engine.Resolver.GetBaseMembers( t, all );
			return all;
		}

		static bool IsScript( ITypeSymbol type ) => type.Locations.Any( l => l.IsInSource );

		// The run-time type for a Roslyn type: its definition by metadata name, closed over its arguments (a script
		// type argument stands in as object); null for script types and what can't be found
		Type Clr( ITypeSymbol symbol )
		{
			switch ( symbol )
			{
				case IArrayTypeSymbol array:
					return Clr( array.ElementType ) is { } element ? (array.Rank == 1 ? element.MakeArrayType() : element.MakeArrayType( array.Rank )) : null;
				case INamedTypeSymbol named when !IsScript( named ):
					var names = new List<string>();
					for ( INamedTypeSymbol t = named; t != null; t = t.ContainingType ) names.Insert( 0, t.MetadataName );
					var space = named.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() + "." : "";
					// The resolver's own name first: it redirects some types (StringBuilder is SafeStringBuilder to scripts)
					var fullName = space + string.Join( "+", names );
					var definition = (named.IsGenericType ? null : engine.Resolver.ResolveType( fullName )) ?? engine.FindType( fullName, named.ContainingAssembly?.Name );
					if ( definition is null || !named.IsGenericType ) return definition;
					var arguments = named.TypeArguments.Select( a => Clr( a ) ?? typeof( object ) ).ToArray();
					if ( arguments.Length != definition.GetGenericArguments().Length ) return null;
					try { return definition.MakeGenericType( arguments ); }
					catch ( ArgumentException ) { return null; } // an argument breaks a constraint once replaced by object
				default:
					return null;
			}
		}
	}
}

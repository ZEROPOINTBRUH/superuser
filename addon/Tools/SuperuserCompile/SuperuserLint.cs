using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Breen traps that publish and then fail, or misbehave, only when the line runs (CLAUDE.md "Breen gotchas found here",
// sbox-picasso/docs/breen.md). Syntax checks over every script, with the script classes indexed by name; a name the
// scripts don't declare is looked up in the engine through the script resolver.
static class SuperuserLint
{
	// House rules from CLAUDE.md whose failure doesn't reproduce on the installed Breen with the engine's resolver (an
	// expression-bodied void engine call and overloads ran when called): reported as warnings, which don't fail the check
	public static readonly HashSet<string> HouseRules = new( StringComparer.Ordinal ) { "SU_EXPRESSION_VOID", "SU_OVERLOAD" };

	sealed class ScriptClass
	{
		public ClassDeclarationSyntax Syntax;
		public string File;
		public string Base;
	}

	public static List<CompileProblem> Run( SuperuserEngine engine, Dictionary<string, string> sources )
	{
		var options = new CSharpParseOptions( LanguageVersion.CSharp14, DocumentationMode.None, SourceCodeKind.Script );
		var trees = sources.OrderBy( p => p.Key, StringComparer.Ordinal ).Select( p => CSharpSyntaxTree.ParseText( p.Value, options, p.Key ) ).ToList();
		var classes = new Dictionary<string, ScriptClass>( StringComparer.Ordinal );
		foreach ( var tree in trees )
			foreach ( var syntax in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>() )
				classes.TryAdd( syntax.Identifier.ValueText, new ScriptClass { Syntax = syntax, File = tree.FilePath, Base = BaseName( syntax ) } );

		// Every name a script declares a type for (fields, properties, methods' return types), for "is this a Dictionary"
		var memberTypes = new Dictionary<string, List<string>>( StringComparer.Ordinal );
		foreach ( var c in classes.Values )
			foreach ( var member in c.Syntax.Members )
				foreach ( var (name, type) in Declared( member ) )
				{
					if ( !memberTypes.TryGetValue( name, out var list ) ) memberTypes[name] = list = new List<string>();
					list.Add( type );
				}
		var scriptMethods = classes.Values.SelectMany( c => c.Syntax.Members.OfType<MethodDeclarationSyntax>() ).Select( m => m.Identifier.ValueText ).ToHashSet( StringComparer.Ordinal );
		var enums = trees.SelectMany( t => t.GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>() ).Select( e => e.Identifier.ValueText ).ToHashSet( StringComparer.Ordinal );

		var problems = new List<CompileProblem>();
		foreach ( var c in classes.Values )
		{
			StaticFields( c, problems );
			GetOnlyProperties( c, problems );
			Overloads( c, classes, engine, problems );
			EngineNames( c, classes, engine, problems );
			ExpressionVoids( c, scriptMethods, problems );
			BaseMemberUses( c, classes, enums, engine, problems );
		}
		foreach ( var tree in trees )
		{
			KeyValuePairs( tree, memberTypes, problems );
			CaseLabels( tree, classes, problems );
		}
		return problems;
	}

	static CompileProblem At( SyntaxNode node, string code, string message )
	{
		var at = node.GetLocation().GetLineSpan();
		return new CompileProblem( at.Path, at.StartLinePosition.Line + 1, at.StartLinePosition.Character + 1, code, message );
	}

	// A script class other script classes derive from may not reach non-public members (its own or its script bases')
	// with a reference-type value: Breen binds `_x = value` and `Helper( value )` against the run-time type, and on a
	// derived instance non-public members of the base classes aren't there ("SetMember '_module' is unavailable on
	// CAnticheatFloodsCheck", "Call 'Held' is unavailable on CAnticheatFakeLagCheck"). Fails for reference types other
	// than string with a non-literal value: field and non-public property writes (in methods, constructors and field
	// initializers, which run in the derived constructor) and calls of private, protected or protected virtual methods
	// taking such an argument. Value types, strings, literals, no arguments, public members, and code running on an
	// instance of its own (leaf) class work.
	static void BaseMemberUses( ScriptClass c, Dictionary<string, ScriptClass> classes, HashSet<string> enums, SuperuserEngine engine, List<CompileProblem> problems )
	{
		var name = c.Syntax.Identifier.ValueText;
		var derived = classes.Values.FirstOrDefault( o => o.Base == name )?.Syntax.Identifier.ValueText;
		if ( derived is null ) return;
		var storage = new HashSet<string>( StringComparer.Ordinal );
		var methods = new List<MethodDeclarationSyntax>();
		var owner = c;
		for ( int depth = 0; owner != null && depth < 64; depth++ )
		{
			foreach ( var member in owner.Syntax.Members )
			{
				if ( member.Modifiers.Any( SyntaxKind.PublicKeyword ) || member.Modifiers.Any( SyntaxKind.StaticKeyword ) || member.Modifiers.Any( SyntaxKind.ConstKeyword ) ) continue;
				if ( member is FieldDeclarationSyntax field && IsReference( field.Declaration.Type, classes, enums, engine ) )
					foreach ( var v in field.Declaration.Variables )
					{
						storage.Add( v.Identifier.ValueText );
						if ( owner == c && v.Initializer is { Value: not LiteralExpressionSyntax } )
							problems.Add( At( v, "SU_BASE_FIELD_WRITE", $"{name}.{v.Identifier.ValueText}: a non-public field's initializer runs in the derived class's constructor and fails there (SetMember '{v.Identifier.ValueText}' is unavailable on {derived}); make it a public {{ get; private set; }} property." ) );
					}
				else if ( member is PropertyDeclarationSyntax property && IsReference( property.Type, classes, enums, engine ) && property.AccessorList?.Accessors.Any( a => a.IsKind( SyntaxKind.SetAccessorDeclaration ) ) == true )
					storage.Add( property.Identifier.ValueText );
				else if ( member is MethodDeclarationSyntax method && method.ParameterList.Parameters.Any( p => p.Type != null && IsReference( p.Type, classes, enums, engine ) ) )
					methods.Add( method );
			}
			owner = owner.Base != null && classes.TryGetValue( owner.Base, out var next ) ? next : null;
		}

		foreach ( var node in c.Syntax.Members.SelectMany( m => m.DescendantNodes() ) )
		{
			if ( node is AssignmentExpressionSyntax assignment && Own( assignment.Left ) is { } target && storage.Contains( target )
				&& assignment.Right is not LiteralExpressionSyntax && !(assignment.Left is IdentifierNameSyntax && IsShadowed( assignment, target )) )
				problems.Add( At( assignment, "SU_BASE_FIELD_WRITE", $"{name}: '{target}' is non-public and other classes derive from {name}: writing it on their instances fails when it runs (SetMember '{target}' is unavailable on {derived}). Make it a public {{ get; private set; }} property." ) );
			else if ( node is InvocationExpressionSyntax call && Own( call.Expression ) is { } called )
			{
				var arguments = call.ArgumentList.Arguments;
				var hit = methods.Any( m => m.Identifier.ValueText == called && m.ParameterList.Parameters.Count == arguments.Count
					&& Enumerable.Range( 0, arguments.Count ).Any( i => arguments[i].Expression is not LiteralExpressionSyntax && m.ParameterList.Parameters[i].Type is { } type && IsReference( type, classes, enums, engine ) ) );
				if ( hit && !c.Syntax.DescendantNodes().OfType<LocalFunctionStatementSyntax>().Any( f => f.Identifier.ValueText == called ) )
					problems.Add( At( call, "SU_BASE_CALL", $"{name}: '{called}' is non-public, takes an object argument, and other classes derive from {name}: calling it on their instances fails when it runs (Call '{called}' is unavailable on {derived}). Make it public." ) );
			}
		}
	}

	// The member name of `x` or `this.x`
	static string Own( ExpressionSyntax expression ) => expression switch
	{
		IdentifierNameSyntax id => id.Identifier.ValueText,
		MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access => access.Name.Identifier.ValueText,
		_ => null,
	};

	// A parameter or local of that name in the enclosing method, lambda or accessor
	static bool IsShadowed( SyntaxNode at, string name )
	{
		var scope = at.Ancestors().FirstOrDefault( a => a is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax );
		if ( scope is null ) return false;
		return scope.DescendantNodes().OfType<ParameterSyntax>().Any( p => p.Identifier.ValueText == name )
			|| scope.DescendantNodes().OfType<VariableDeclaratorSyntax>().Any( v => v.Identifier.ValueText == name );
	}

	// Whether a declared type is a reference type other than string (unknown types count as references)
	static bool IsReference( TypeSyntax type, Dictionary<string, ScriptClass> classes, HashSet<string> enums, SuperuserEngine engine )
	{
		switch ( type )
		{
			case PredefinedTypeSyntax predefined: return predefined.Keyword.IsKind( SyntaxKind.ObjectKeyword );
			case NullableTypeSyntax nullable: return nullable.ElementType is not PredefinedTypeSyntax && IsReference( nullable.ElementType, classes, enums, engine );
			case ArrayTypeSyntax: return true;
			case GenericNameSyntax: return true;
		}
		var name = type is QualifiedNameSyntax q ? q.Right.Identifier.ValueText : type.ToString();
		if ( classes.ContainsKey( name ) ) return true;
		var resolved = engine.Resolver.ResolveType( type.ToString() ) ?? engine.Resolver.ResolveType( "Sandbox." + type ) ?? engine.Resolver.ResolveType( "System." + type );
		return resolved is null ? !enums.Contains( name ) : !resolved.IsValueType;
	}

	static string BaseName( ClassDeclarationSyntax syntax )
	{
		var first = syntax.BaseList?.Types.FirstOrDefault()?.Type;
		return first switch
		{
			QualifiedNameSyntax q => q.ToString(),
			SimpleNameSyntax s => s.Identifier.ValueText,
			_ => null,
		};
	}

	static IEnumerable<(string Name, string Type)> Declared( MemberDeclarationSyntax member )
	{
		switch ( member )
		{
			case FieldDeclarationSyntax f:
				foreach ( var v in f.Declaration.Variables ) yield return (v.Identifier.ValueText, f.Declaration.Type.ToString());
				break;
			case PropertyDeclarationSyntax p:
				yield return (p.Identifier.ValueText, p.Type.ToString());
				break;
			case MethodDeclarationSyntax m:
				yield return (m.Identifier.ValueText, m.ReturnType.ToString());
				break;
		}
	}

	// A plain static field fails ("Field declaration with modifiers 'static' is not supported"): const, static readonly
	// or instance only
	static void StaticFields( ScriptClass c, List<CompileProblem> problems )
	{
		foreach ( var field in c.Syntax.Members.OfType<FieldDeclarationSyntax>() )
			if ( field.Modifiers.Any( SyntaxKind.StaticKeyword ) && !field.Modifiers.Any( SyntaxKind.ReadOnlyKeyword ) )
				problems.Add( At( field, "SU_STATIC_FIELD", $"{c.Syntax.Identifier.ValueText}: a mutable static field; script fields are instance, const or static readonly." ) );
	}

	// `{ get; }` auto-properties and static properties aren't supported in script classes
	static void GetOnlyProperties( ScriptClass c, List<CompileProblem> problems )
	{
		foreach ( var property in c.Syntax.Members.OfType<PropertyDeclarationSyntax>() )
		{
			if ( property.Modifiers.Any( SyntaxKind.StaticKeyword ) )
			{
				problems.Add( At( property, "SU_STATIC_PROPERTY", $"{c.Syntax.Identifier.ValueText}.{property.Identifier.ValueText}: a static property; script properties are instance only (use a static method)." ) );
				continue;
			}
			var accessors = property.AccessorList?.Accessors;
			if ( accessors is { Count: 1 } list && list[0].IsKind( SyntaxKind.GetAccessorDeclaration ) && list[0].Body is null && list[0].ExpressionBody is null )
				problems.Add( At( property, "SU_GET_ONLY", $"{c.Syntax.Identifier.ValueText}.{property.Identifier.ValueText}: a get-only auto-property; use {{ get; private set; }}." ) );
		}
	}

	// House rule: two methods with one name in a script class, or a script method named like a method of its engine base
	// class it doesn't override (Picasso's Focus( int ) on a Panel broke a reload on an older engine)
	static void Overloads( ScriptClass c, Dictionary<string, ScriptClass> classes, SuperuserEngine engine, List<CompileProblem> problems )
	{
		var methods = c.Syntax.Members.OfType<MethodDeclarationSyntax>().ToList();
		foreach ( var group in methods.GroupBy( m => m.Identifier.ValueText ).Where( g => g.Count() > 1 ) )
			foreach ( var method in group.Skip( 1 ) )
				problems.Add( At( method, "SU_OVERLOAD", $"{c.Syntax.Identifier.ValueText}.{group.Key} is declared {group.Count()} times; give each overload its own name." ) );

		var engineBase = EngineBase( c, classes, engine );
		if ( engineBase is null ) return;
		var engineMethods = engineBase.GetMethods( BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static )
			.Where( m => (m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly) && !m.IsSpecialName ).Select( m => m.Name ).ToHashSet( StringComparer.Ordinal );
		foreach ( var method in methods )
			if ( !method.Modifiers.Any( SyntaxKind.OverrideKeyword ) && !method.Modifiers.Any( SyntaxKind.NewKeyword ) && engineMethods.Contains( method.Identifier.ValueText ) )
				problems.Add( At( method, "SU_OVERLOAD", $"{c.Syntax.Identifier.ValueText}.{method.Identifier.ValueText} overloads {engineBase.Name}.{method.Identifier.ValueText} (not an override); pick a name the engine type doesn't have." ) );
	}

	// A script class keeps the members of its engine base that scripts can reach alongside its own, and Breen resolves a
	// bare name inside it by kind: a field or property of that name wins over a method. So a script method named like
	// an engine field or property (Prefixes' static Box( … ) helper on a Panel, whose Box is a property) compiles
	// `Box( … )` as `this.Box.Invoke( … )`. That publishes clean and fails when the line runs ("Call 'Invoke' is
	// unavailable on Box"). A script instance field or property named like an engine member stays next to it in the
	// same way. Safe: an override, a property named like an engine property (Breen drops the engine one), and a const
	// or static field (Breen looks those up first). A method named like an engine method is SU_OVERLOAD's.
	static void EngineNames( ScriptClass c, Dictionary<string, ScriptClass> classes, SuperuserEngine engine, List<CompileProblem> problems )
	{
		var engineBase = EngineBase( c, classes, engine );
		if ( engineBase is null || engineBase == typeof( object ) ) return;
		var reachable = new List<MemberInfo>();
		engine.Resolver.GetMembers( engineBase, reachable );
		engine.Resolver.GetBaseMembers( engineBase, reachable );
		var inherited = reachable.Where( m => m is FieldInfo or PropertyInfo || m is MethodInfo { IsSpecialName: false } ).ToLookup( m => m.Name, StringComparer.Ordinal );
		var name = c.Syntax.Identifier.ValueText;
		foreach ( var member in c.Syntax.Members )
		{
			if ( member.Modifiers.Any( SyntaxKind.OverrideKeyword ) || (member is FieldDeclarationSyntax && member.Modifiers.Any( m => m.IsKind( SyntaxKind.ConstKeyword ) || m.IsKind( SyntaxKind.StaticKeyword ) )) ) continue;
			var own = member switch
			{
				MethodDeclarationSyntax m => new[] { m.Identifier },
				PropertyDeclarationSyntax p => new[] { p.Identifier },
				FieldDeclarationSyntax f => f.Declaration.Variables.Select( v => v.Identifier ).ToArray(),
				_ => Array.Empty<SyntaxToken>(),
			};
			foreach ( var identifier in own )
			{
				var engineMember = inherited[identifier.ValueText].FirstOrDefault( m => member switch
				{
					MethodDeclarationSyntax => m is not MethodInfo,
					PropertyDeclarationSyntax => m is not PropertyInfo,
					_ => true,
				} );
				if ( engineMember is null ) continue;
				var kind = engineMember switch { FieldInfo => "field", PropertyInfo => "property", _ => "method" };
				var effect = member is MethodDeclarationSyntax
					? $"calls of {identifier.ValueText}( … ) in it bind to the engine's {kind} and fail when they run (Call 'Invoke' is unavailable)"
					: $"Breen keeps both, and a bare '{identifier.ValueText}' can reach the engine's {kind} when it runs";
				var at = identifier.GetLocation().GetLineSpan();
				problems.Add( new CompileProblem( at.Path, at.StartLinePosition.Line + 1, at.StartLinePosition.Character + 1, "SU_ENGINE_NAME",
					$"{name}.{identifier.ValueText} is named like {engineMember.DeclaringType?.Name}.{identifier.ValueText} ({kind}) of its engine base {engineBase.Name}: {effect}. Pick a name the engine type doesn't have." ) );
			}
		}
	}

	// The first engine type up the script base chain
	static Type EngineBase( ScriptClass c, Dictionary<string, ScriptClass> classes, SuperuserEngine engine )
	{
		var name = c.Base;
		for ( int depth = 0; name != null && depth < 64; depth++ )
		{
			if ( !classes.TryGetValue( name, out var script ) ) return engine.Resolver.ResolveType( name );
			name = script.Base;
		}
		return null;
	}

	// House rule: `void X() => EngineCall( … );` was blamed for "Expected a value." (CLAUDE.md; the case turned out to be
	// an undeclared field, which SuperuserCompiler reports); a block body is the rule
	static void ExpressionVoids( ScriptClass c, HashSet<string> scriptMethods, List<CompileProblem> problems )
	{
		foreach ( var method in c.Syntax.Members.OfType<MethodDeclarationSyntax>() )
		{
			if ( method.ExpressionBody is null || method.ReturnType is not PredefinedTypeSyntax { Keyword.ValueText: "void" } ) continue;
			if ( method.ExpressionBody.Expression is not InvocationExpressionSyntax call ) continue;
			var name = call.Expression switch
			{
				MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
				SimpleNameSyntax s => s.Identifier.ValueText,
				_ => null,
			};
			if ( name != null && scriptMethods.Contains( name ) ) continue;
			problems.Add( At( method, "SU_EXPRESSION_VOID", $"{c.Syntax.Identifier.ValueText}.{method.Identifier.ValueText}: a void method whose expression body calls an engine member; give it a block body." ) );
		}
	}

	// KeyValuePair isn't exposed to scripts: naming the type fails (SCR_TYPE), and .Key/.Value on a pair fails
	// (SCR_BIND) unless the pair comes from enumerating a Dictionary<,> (Breen enumerates those itself). Flagged where
	// the enumerated thing is declared as another source of pairs: a JsonObject, an IDictionary, IReadOnlyDictionary,
	// SortedDictionary... (an undeclared or engine-returned collection isn't followed)
	static void KeyValuePairs( SyntaxTree tree, Dictionary<string, List<string>> memberTypes, List<CompileProblem> problems )
	{
		var root = tree.GetRoot();
		foreach ( var name in root.DescendantNodes().OfType<SimpleNameSyntax>() )
			if ( name.Identifier.ValueText == "KeyValuePair" )
				problems.Add( At( name, "SU_KEYVALUEPAIR", "KeyValuePair is unavailable to scripts; enumerate the Dictionary with var, or its Keys." ) );

		foreach ( var loop in root.DescendantNodes().OfType<ForEachStatementSyntax>() )
		{
			if ( !loop.Type.IsVar ) continue;
			var variable = loop.Identifier.ValueText;
			var use = loop.Statement.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
				.FirstOrDefault( m => m.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == variable && m.Name.Identifier.ValueText is "Key" or "Value" );
			if ( use is null ) continue;
			var types = DeclaredTypes( loop.Expression, loop, memberTypes );
			if ( types.Count == 0 || !types.All( YieldsUnavailablePairs ) ) continue;
			problems.Add( At( use, "SU_KEYVALUEPAIR", $"'{use}' on a pair from a {types[0]} fails when it runs (GetMember '{use.Name}' is unavailable on KeyValuePair`2); only a Dictionary<,>'s pairs work." ) );
		}
	}

	static bool YieldsUnavailablePairs( string type )
	{
		type = type.TrimEnd( '?' );
		if ( type.StartsWith( "Dictionary<", StringComparison.Ordinal ) || type.StartsWith( "System.Collections.Generic.Dictionary<", StringComparison.Ordinal ) ) return false;
		return type.EndsWith( "JsonObject", StringComparison.Ordinal ) || type.Contains( "Dictionary<", StringComparison.Ordinal ) || type.Contains( "KeyValuePair", StringComparison.Ordinal );
	}

	// The declared types of the enumerated expression's name: the local or parameter in scope, else every field,
	// property or method of a script class with that name; empty when nothing declares it
	static List<string> DeclaredTypes( ExpressionSyntax expression, SyntaxNode at, Dictionary<string, List<string>> memberTypes )
	{
		var name = expression switch
		{
			IdentifierNameSyntax id => id.Identifier.ValueText,
			MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
			InvocationExpressionSyntax { Expression: IdentifierNameSyntax id } => id.Identifier.ValueText,
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax m } => m.Name.Identifier.ValueText,
			_ => null,
		};
		if ( name is null ) return new List<string>();
		var scope = at.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault() as SyntaxNode ?? at.Ancestors().OfType<AccessorDeclarationSyntax>().FirstOrDefault();
		if ( scope != null && expression is IdentifierNameSyntax )
		{
			foreach ( var parameter in scope.DescendantNodes().OfType<ParameterSyntax>() )
				if ( parameter.Identifier.ValueText == name && parameter.Type != null ) return new List<string> { parameter.Type.ToString() };
			foreach ( var local in scope.DescendantNodes().OfType<VariableDeclarationSyntax>() )
				foreach ( var v in local.Variables )
					if ( v.Identifier.ValueText == name )
						return !local.Type.IsVar ? new List<string> { local.Type.ToString() }
							: v.Initializer?.Value is ObjectCreationExpressionSyntax created ? new List<string> { created.Type.ToString() }
							: new List<string>();
		}
		return memberTypes.TryGetValue( name, out var types ) ? types : new List<string>();
	}

	// A case label naming another script class's const string field doesn't compile in a script switch (SCR_TYPE on
	// that class); a literal, an own const or an integral const work
	static void CaseLabels( SyntaxTree tree, Dictionary<string, ScriptClass> classes, List<CompileProblem> problems )
	{
		foreach ( var label in tree.GetRoot().DescendantNodes().OfType<CaseSwitchLabelSyntax>() )
		{
			if ( label.Value is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax owner } access ) continue;
			if ( !classes.TryGetValue( owner.Identifier.ValueText, out var c ) ) continue;
			var constant = c.Syntax.Members.OfType<FieldDeclarationSyntax>()
				.FirstOrDefault( f => f.Modifiers.Any( SyntaxKind.ConstKeyword ) && f.Declaration.Variables.Any( v => v.Identifier.ValueText == access.Name.Identifier.ValueText ) );
			if ( constant?.Declaration.Type is PredefinedTypeSyntax { Keyword.ValueText: "string" } )
				problems.Add( At( label, "SU_CASE_CONST", $"case {access}: a switch label can't name another class's const string; use the literal." ) );
		}
	}
}

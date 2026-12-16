using System.Collections;
using System.Reflection;
using System.Text.Json.Nodes;
using Breen;

/// <summary>
/// The names a script in s&amp;box reaches without the engine: the System part of TypeLibrary.IntrinsicTypes (with its
/// member whitelist) and the intrinsic math types from Sandbox.System. Mirrors s&amp;box's TypeLibraryScriptResolver, so a
/// Core file that compiles here (no System.IO, TimeSpan, CultureInfo, ArgumentException, ...) also compiles in the game.
/// </summary>
sealed class SuperuserTestResolver : IResolver
{
	// TypeLibrary.IntrinsicTypes, System part (engine/Sandbox.Reflection/TypeLibrary/TypeLibrary.cs)
	static readonly Type[] SystemTypes =
	{
		typeof( object ), typeof( Math ), typeof( MathF ), typeof( Random ), typeof( Guid ), typeof( DateTime ), typeof( DateTimeKind ),
		typeof( char ), typeof( string ), typeof( bool ), typeof( byte ), typeof( sbyte ), typeof( ushort ), typeof( short ),
		typeof( uint ), typeof( int ), typeof( ulong ), typeof( long ), typeof( float ), typeof( double ),
		typeof( Nullable<> ), typeof( List<> ), typeof( Dictionary<,> ), typeof( HashSet<> ), typeof( Array ), typeof( IList<> ),
		typeof( ICollection<> ), typeof( IReadOnlyCollection<> ), typeof( IReadOnlyList<> ), typeof( IEnumerable ), typeof( IEnumerable<> ),
		typeof( Enumerable ), typeof( IEnumerator ), typeof( IEnumerator<> ), typeof( IDisposable ), typeof( Task ), typeof( Task<> ),
		typeof( CancellationToken ), typeof( CancellationTokenSource ), typeof( Exception ), typeof( AggregateException ),
		typeof( JsonNode ), typeof( JsonObject ), typeof( JsonArray ), typeof( JsonValue ),
		typeof( ValueTuple<> ), typeof( ValueTuple<,> ), typeof( ValueTuple<,,> ), typeof( ValueTuple<,,,> ), typeof( ValueTuple<,,,,> ),
		typeof( ValueTuple<,,,,,> ), typeof( ValueTuple<,,,,,,> ), typeof( ValueTuple<,,,,,,,> ),
		// KeyValuePair<,> isn't in the list: the editor refuses pair.Key / pair.Value (seen on the VM, 2026-12-05), so
		// iterate a dictionary's Keys or Values instead
	};

	// TypeLibrary.WhitelistedSystemMembers: these types expose only the named members (".ctor" = public constructors)
	static readonly Dictionary<Type, HashSet<string>> Whitelisted = new()
	{
		{ typeof( Array ), new() { "Length" } },
		{ typeof( IList<> ), new() { "Count" } },
		{ typeof( Task ), new() { "IsCompleted", "IsCompletedSuccessfully", "IsCanceled", "IsFaulted", "Exception" } },
		{ typeof( Task<> ), new() },
		{ typeof( CancellationToken ), new() { ".ctor", "None", "IsCancellationRequested", "CanBeCanceled", "ThrowIfCancellationRequested" } },
		{ typeof( CancellationTokenSource ), new() { ".ctor", "Token", "Cancel", "Dispose", "IsCancellationRequested" } },
		{ typeof( Exception ), new() { ".ctor", "Message", "InnerException", "GetBaseException" } },
		{ typeof( AggregateException ), new() { ".ctor", "Message", "InnerExceptions", "GetBaseException" } },
	};

	// TypeLibrary.IntrinsicTypes, Sandbox part that lives in Sandbox.System (no engine)
	static readonly string[] SandboxTypes =
	{
		"Vector2", "Vector3", "Vector4", "Vector2Int", "Vector3Int", "Rotation", "Angles", "Transform", "Color", "Color32",
		"ColorHsv", "Gradient", "Curve", "BBox", "Ray", "Line", "Sphere", "Capsule", "Frustum", "Rect", "RectInt", "Rect3D",
		"Margin", "RangedFloat", "CurveRange", "Length", "MathX", "RealTimeSince", "RealTimeUntil", "SandboxSystemExtensions",
	};

	readonly HashSet<Type> _catalog = new();
	readonly Dictionary<string, Type> _names = new( StringComparer.Ordinal );

	public SuperuserTestResolver( Assembly sandboxSystem )
	{
		foreach ( var type in SystemTypes ) _catalog.Add( type );
		foreach ( var name in SandboxTypes )
		{
			var type = sandboxSystem.GetType( name ) ?? sandboxSystem.GetType( "Sandbox." + name );
			if ( type is not null ) _catalog.Add( type );
		}

		// Full names first, then simple names, as TypeLibraryScriptResolver's name index
		foreach ( var type in _catalog )
		{
			_names.TryAdd( type.FullName, type );
			_names.TryAdd( type.FullName.Replace( '+', '.' ), type );
		}

		foreach ( var type in _catalog ) _names.TryAdd( type.Name, type );

		// Callback types: their names resolve (GetMembers gives them only a closed Invoke)
		foreach ( var callback in new[] { typeof( Action ), typeof( Action<> ), typeof( Func<> ), typeof( Func<,> ) } )
		{
			_names.TryAdd( callback.FullName, callback );
			_names.TryAdd( callback.Name, callback );
		}

		// s&box redirects StringBuilder to its safe builder while that is registered
		var safeBuilder = sandboxSystem.GetType( "Sandbox.Internal.SafeStringBuilder" ) ?? typeof( System.Text.StringBuilder );
		_catalog.Add( safeBuilder );
		_names["StringBuilder"] = safeBuilder;
		_names["System.Text.StringBuilder"] = safeBuilder;
	}

	public Type ResolveType( string name, ResolveFilter filter ) => _names.GetValueOrDefault( name );

	public Type ResolveTypeFallback( string name, ResolveFilter filter ) => null;

	public void GetMembers( Type type, List<MemberInfo> members )
	{
		// Callback contracts: only a closed Invoke
		var definition = type.IsConstructedGenericType ? type.GetGenericTypeDefinition() : type;
		if ( !type.ContainsGenericParameters && (definition == typeof( Action ) || definition == typeof( Action<> )
			|| definition == typeof( Func<> ) || definition == typeof( Func<,> )) )
			Add( members, type.GetMethod( "Invoke" ) );

		// Every receiver keeps the common object methods
		foreach ( var method in type.GetMethods( BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy ) )
			if ( method.Name is "ToString" or "Equals" or "GetHashCode" ) Add( members, method );

		// A private implementation of a public API answers with the nearest catalog base type's members
		var contract = type;
		while ( !InCatalog( contract ) && contract.BaseType is not null ) contract = contract.BaseType;

		var direct = new HashSet<string>();
		foreach ( var owner in type.GetInterfaces().Prepend( contract ) )
		{
			if ( !InCatalog( owner ) ) continue;
			var ownerDefinition = owner.IsConstructedGenericType ? owner.GetGenericTypeDefinition() : owner;
			Whitelisted.TryGetValue( ownerDefinition, out var allowed );
			foreach ( var member in owner.GetMembers( BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static ) )
			{
				if ( member.MemberType == MemberTypes.NestedType ) continue;
				if ( allowed is not null && !allowed.Contains( member.Name ) ) continue;
				// A concrete public API wins over an interface member with the same signature, as in C#
				if ( owner == contract ) direct.Add( Key( member ) );
				else if ( direct.Contains( Key( member ) ) ) continue;
				Add( members, member );
			}
		}

		if ( typeof( IEnumerable ).IsAssignableFrom( type ) ) Add( members, typeof( IEnumerable ).GetMethod( "GetEnumerator" ) );
	}

	bool InCatalog( Type type ) => _catalog.Contains( type.IsConstructedGenericType ? type.GetGenericTypeDefinition() : type );

	static string Key( MemberInfo member ) => member is MethodBase method
		? member.Name + "(" + string.Join( ",", method.GetParameters().Select( p => p.ParameterType.Name ) ) + ")"
		: member.Name;

	static void Add( List<MemberInfo> members, MemberInfo member )
	{
		if ( member is not null && IsScriptSafe( member ) && !members.Contains( member ) ) members.Add( member );
	}

	// Scripts can't reach ref structs or by-ref signatures (TypeLibraryScriptResolver.IsScriptSafe)
	static bool IsScriptSafe( MemberInfo member )
	{
		static bool Safe( Type type ) => type is null || !(type.IsByRef || type.IsPointer || type.IsByRefLike);
		return member switch
		{
			MethodBase method => method.GetParameters().All( p => Safe( p.ParameterType ) ) && Safe( (method as MethodInfo)?.ReturnType ),
			PropertyInfo property => Safe( property.PropertyType ) && property.GetIndexParameters().All( p => Safe( p.ParameterType ) ),
			FieldInfo field => Safe( field.FieldType ),
			_ => true,
		};
	}
}

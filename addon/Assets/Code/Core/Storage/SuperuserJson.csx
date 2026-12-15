/// <summary>
/// Strict reading of Superuser's JSON files with the JSON DOM scripts can reach. Every getter throws an Exception that
/// names the field and what it must be; the format classes let it reach the storage adapter, which logs it.
/// </summary>
public static class SuperuserJson
{
	/// <summary>
	/// The largest file Superuser reads, in characters: the moderation file at its caps with the longest text (5000
	/// lifted bans with 256-character non-Latin reasons, written as \uXXXX, and 5000 tallies) is about 18.1M.
	/// </summary>
	public const int MaximumLength = 20000000;

	public static JsonObject Parse( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) throw new Exception( "The file is empty." );
		if ( text.Length > MaximumLength ) throw new Exception( $"The file is larger than {MaximumLength} characters." );
		JsonNode root = null;
		try
		{
			root = JsonNode.Parse( text );
		}
		catch ( Exception e )
		{
			throw new Exception( "The file isn't valid JSON: " + e.Message );
		}

		if ( root is JsonObject document ) return document;
		throw new Exception( "The file must hold a JSON object." );
	}

	/// <summary>Refuses fields other than the comma-separated <c>allowed</c> ones, and missing ones.</summary>
	public static void Fields( JsonObject json, string allowed, string where )
	{
		// Every allowed name present and no more fields than names: nothing else is there. (A KeyValuePair's Key is
		// unavailable to scripts, so the fields can't be named one by one.)
		var names = allowed.Split( ',' );
		foreach ( var name in names )
			if ( !json.ContainsKey( name ) ) throw new Exception( $"{where}: field '{name}' is missing." );
		if ( json.Count > names.Length ) throw new Exception( $"{where}: unknown fields (only {allowed} are allowed)." );
	}

	public static JsonObject Object( JsonObject json, string name, string where )
	{
		if ( json[name] is JsonObject value ) return value;
		throw new Exception( $"{where}: '{name}' must be an object." );
	}

	/// <summary>An array of at most <c>maximum</c> items.</summary>
	public static JsonArray Array( JsonObject json, string name, int maximum, string where )
	{
		if ( json[name] is not JsonArray value ) throw new Exception( $"{where}: '{name}' must be a list." );
		if ( value.Count > maximum ) throw new Exception( $"{where}: '{name}' has more than {maximum} items." );
		return value;
	}

	public static JsonObject Item( JsonArray array, int index, string where )
	{
		if ( array[index] is JsonObject value ) return value;
		throw new Exception( $"{where}: item {index + 1} must be an object." );
	}

	public static string Text( JsonObject json, string name, int maximumLength, string where )
	{
		var value = TextOf( json[name], $"{where}: '{name}'" );
		if ( value.Length > maximumLength ) throw new Exception( $"{where}: '{name}' is longer than {maximumLength} characters." );
		return value;
	}

	public static long Long( JsonObject json, string name, string where ) => LongOf( json[name], $"{where}: '{name}'" );

	/// <summary>A list of at most <c>maximum</c> whole numbers.</summary>
	public static List<long> Longs( JsonObject json, string name, int maximum, string where )
	{
		var array = Array( json, name, maximum, where );
		var values = new List<long>();
		for ( var i = 0; i < array.Count; i++ ) values.Add( LongOf( array[i], $"{where}: '{name}' item {i + 1}" ) );
		return values;
	}

	static long LongOf( JsonNode node, string what )
	{
		if ( node is not JsonValue ) throw new Exception( $"{what} must be a whole number." );
		try
		{
			return node.GetValue<long>();
		}
		catch ( Exception )
		{
			throw new Exception( $"{what} must be a whole number." );
		}
	}

	/// <summary>A list of at most <c>maximum</c> strings, each at most <c>maximumLength</c> long.</summary>
	public static List<string> Texts( JsonObject json, string name, int maximum, int maximumLength, string where )
	{
		var array = Array( json, name, maximum, where );
		var values = new List<string>();
		for ( var i = 0; i < array.Count; i++ )
		{
			var value = TextOf( array[i], $"{where}: '{name}' item {i + 1}" );
			if ( value.Length > maximumLength ) throw new Exception( $"{where}: '{name}' item {i + 1} is too long." );
			values.Add( value );
		}

		return values;
	}

	public static JsonArray TextArray( List<string> values )
	{
		var array = new JsonArray();
		foreach ( var value in values ) array.Add( JsonValue.Create( value ) );
		return array;
	}

	static string TextOf( JsonNode node, string what )
	{
		if ( node is not JsonValue ) throw new Exception( what + " must be text." );
		try
		{
			return node.GetValue<string>();
		}
		catch ( Exception )
		{
			throw new Exception( what + " must be text." );
		}
	}
}

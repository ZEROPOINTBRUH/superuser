/// <summary>
/// The record table. <c>SUTR1</c> is two text columns, path and body, length-prefixed so a body may hold any
/// character. <c>SUDB1</c> is the previous file and is still read so an update can copy every record across.
/// </summary>
public static class SuperuserDatabase
{
	public const string Magic = "SUTR1";
	public const string Previous = "SUDB1";

	public static bool IsPrevious( string text ) => text != null && (text.StartsWith( "SUDB1\n" ) || text.StartsWith( "SUDB1\r\n" ));

	public static string Write( List<string> keys, List<string> values )
	{
		if ( keys is null || values is null || keys.Count != values.Count ) throw new Exception( "The record table is mismatched." );
		var body = new StringBuilder();
		body.Append( Magic ).Append( '\n' );
		body.Append( "path\nbody\n" );
		body.Append( keys.Count.ToString() ).Append( '\n' );
		for ( var i = 0; i < keys.Count; i++ )
		{
			var key = keys[i] ?? "";
			var value = values[i] ?? "";
			if ( key.Length == 0 || key.IndexOf( '\n' ) >= 0 || key.IndexOf( '\r' ) >= 0 )
				throw new Exception( "A record name is empty or has a line break." );
			body.Append( key.Length.ToString() ).Append( '\n' );
			body.Append( key ).Append( '\n' );
			body.Append( value.Length.ToString() ).Append( '\n' );
			body.Append( value ).Append( '\n' );
		}
		return body.ToString();
	}

	public static void Read( string text, List<string> keys, List<string> values )
	{
		if ( keys is null || values is null ) throw new Exception( "The record table is mismatched." );
		keys.Clear();
		values.Clear();
		if ( string.IsNullOrEmpty( text ) ) throw new Exception( "The record table is empty." );
		var at = new int[] { 0 };
		var magic = Line( text, at );
		if ( magic == Magic )
		{
			if ( Line( text, at ) != "path" || Line( text, at ) != "body" ) throw new Exception( "This record table is damaged." );
		}
		else if ( magic != Previous ) throw new Exception( "This record table is from another version." );
		var count = Number( Line( text, at ) );
		for ( var i = 0; i < count; i++ )
		{
			var key = Take( text, at );
			var value = Take( text, at );
			if ( key.Length == 0 || keys.Contains( key ) ) throw new Exception( "The record table is damaged." );
			keys.Add( key );
			values.Add( value );
		}
		if ( at[0] != text.Length ) throw new Exception( "The record table is damaged." );
	}

	static int Number( string line )
	{
		if ( string.IsNullOrEmpty( line ) ) throw new Exception( "The record table is damaged." );
		var value = 0;
		for ( var i = 0; i < line.Length; i++ )
		{
			var digit = line[i] - '0';
			if ( digit < 0 || digit > 9 ) throw new Exception( "The record table is damaged." );
			value = value * 10 + digit;
		}
		return value;
	}

	static string Line( string text, int[] at )
	{
		var end = text.IndexOf( '\n', at[0] );
		if ( end < 0 ) throw new Exception( "The record table is damaged." );
		var line = text.Substring( at[0], end - at[0] );
		if ( line.EndsWith( "\r" ) ) line = line.Substring( 0, line.Length - 1 );
		at[0] = end + 1;
		return line;
	}

	static string Take( string text, int[] at )
	{
		var length = Number( Line( text, at ) );
		if ( at[0] + length > text.Length ) throw new Exception( "The record table is damaged." );
		var slice = text.Substring( at[0], length );
		at[0] += length;
		if ( at[0] >= text.Length || text[at[0]] != '\n' ) throw new Exception( "The record table is damaged." );
		at[0]++;
		return slice;
	}
}

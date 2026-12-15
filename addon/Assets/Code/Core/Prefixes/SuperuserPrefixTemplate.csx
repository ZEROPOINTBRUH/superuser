/// <summary>A prefix's display template such as "%prefix% %name%": literal text and the two placeholders.</summary>
public static class SuperuserPrefixTemplate
{
	public const string Default = "%prefix% %name%";
	public const string Prefix = "%prefix%";
	public const string Name = "%name%";
	public const int MaximumLength = 64;

	/// <summary>The template to store (blank gives the default), or throws with what's wrong.</summary>
	public static string Validate( string template )
	{
		template = string.IsNullOrWhiteSpace( template ) ? Default : template;
		if ( template.Length > MaximumLength || HasControl( template ) )
			throw new Exception( $"Templates are one line of at most {MaximumLength} characters." );
		if ( Count( template, Name ) != 1 || Count( template, Prefix ) > 1 )
			throw new Exception( "A template needs %name% exactly once and %prefix% at most once." );
		return template;
	}

	/// <summary>Literal text, "%prefix%" and "%name%" pieces in order; empty literals are left out.</summary>
	public static List<string> Split( string template )
	{
		var pieces = new List<string>();
		var position = 0;
		while ( position < template.Length )
		{
			var prefix = Find( template, Prefix, position );
			var name = Find( template, Name, position );
			var next = prefix < 0 ? name : name < 0 ? prefix : Math.Min( prefix, name );
			if ( next < 0 )
			{
				pieces.Add( template.Substring( position ) );
				break;
			}

			if ( next > position ) pieces.Add( template.Substring( position, next - position ) );
			var token = next == prefix ? Prefix : Name;
			pieces.Add( token );
			position = next + token.Length;
		}

		return pieces;
	}

	/// <summary>The template filled in with plain text, for logs and screen readers.</summary>
	public static string Format( string template, string tag, string name )
	{
		var text = new StringBuilder();
		foreach ( var piece in Split( template ) ) text.Append( piece == Prefix ? tag : piece == Name ? name : piece );
		return text.ToString();
	}

	public static bool HasControl( string text )
	{
		foreach ( var character in text )
			if ( char.IsControl( character ) ) return true;
		return false;
	}

	static int Count( string text, string token )
	{
		var count = 0;
		for ( var index = Find( text, token, 0 ); index >= 0; index = Find( text, token, index + token.Length ) )
			count++;
		return count;
	}

	/// <summary>Where <c>token</c> next occurs from <c>from</c>, compared ordinally (StringComparison is out of reach); -1 if nowhere.</summary>
	public static int Find( string text, string token, int from ) => FindBefore( text, token, from, text.Length );

	/// <summary>As <see cref="Find"/>, looking only at the text before <c>end</c>.</summary>
	public static int FindBefore( string text, string token, int from, int end )
	{
		end = Math.Min( end, text.Length );
		for ( var index = Math.Max( 0, from ); index + token.Length <= end; index++ )
			if ( string.CompareOrdinal( text, index, token, 0, token.Length ) == 0 ) return index;
		return -1;
	}
}

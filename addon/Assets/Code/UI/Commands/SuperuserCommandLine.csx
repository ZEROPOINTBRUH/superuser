/// <summary>
/// Turns a command and its argument values into the line the host reads ("ban 7656… 7d \"prop spam\"" → each value
/// quoted only when it has to be, a reason left as typed), and decides from what the feed said
/// (<see cref="SuperuserMenuCommandInfo.Confirm"/>) whether the values make a change that can't be undone.
/// Engine-free: no panels, nothing kept.
/// </summary>
public static class SuperuserCommandLine
{
	/// <summary>
	/// The line for <paramref name="command"/> with <paramref name="values"/> in argument order (fewer than the
	/// arguments when trailing optional ones are left out).
	/// </summary>
	public static string Build( SuperuserCommandDescriptor command, List<string> values )
	{
		var arguments = command.Arguments;
		var line = new StringBuilder();
		line.Append( command.Name );
		for ( int i = 0; i < values.Count && i < arguments.Count; i++ )
		{
			line.Append( " " );
			// A reason goes as typed unless a quote in it would trip the host's tokenizer
			line.Append( arguments[i].IsRemainder && !HasQuote( values[i] ) ? values[i] : Quote( values[i] ) );
		}
		return line.ToString();
	}

	/// <summary>A value as one token: as it is when it has no space, quote or backslash, else in double quotes with those escaped.</summary>
	public static string Quote( string value )
	{
		var text = value ?? "";
		var plain = text != "";
		foreach ( var character in text )
			if ( char.IsWhiteSpace( character ) || character == '"' || character == '\'' || character == '\\' ) plain = false;
		return plain ? text : "\"" + text.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\"";
	}

	static bool HasQuote( string value )
	{
		foreach ( var character in value ?? "" )
			if ( character == '"' || character == '\'' || character == '\\' ) return true;
		return false;
	}

	/// <summary>
	/// Whether running <paramref name="command"/> with <paramref name="values"/> can't be undone, so the menu asks
	/// first: always for "always" (kick), for "perm" when a duration is permanent or left out (a ban for good).
	/// </summary>
	public static bool CantUndo( SuperuserCommandDescriptor command, string confirm, List<string> values )
	{
		if ( confirm == "always" ) return true;
		if ( confirm != "perm" ) return false;
		var arguments = command.Arguments;
		for ( int i = 0; i < arguments.Count; i++ )
		{
			if ( arguments[i].Kind != SuperuserArgumentKind.Duration ) continue;
			if ( i >= values.Count ) return true;
			var duration = SuperuserDuration.Parse( values[i] );
			if ( duration is not null && duration.IsPermanent ) return true;
		}
		return false;
	}

	/// <summary>A key as words for a title: "kick" → "Kick", "ac.status" → "Ac status", "steam_id" → "Steam id".</summary>
	public static string Title( string key )
	{
		var text = (key ?? "").Replace( '.', ' ' ).Replace( '_', ' ' ).Replace( '-', ' ' );
		return text == "" ? "" : text.Substring( 0, 1 ).ToUpperInvariant() + text.Substring( 1 );
	}
}

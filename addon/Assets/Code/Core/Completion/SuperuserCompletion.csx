/// <summary>
/// Autocomplete for a command line (with or without its / or ! prefix): command names, then each argument by its kind
/// (player names and Steam IDs, durations, choices, true/false), with the usage and the argument's help. Engine-free,
/// so any chat box or command bar can use it; the catalog holds only the commands the caller may run.
/// </summary>
public static class SuperuserCompletion
{
	public const int MaximumSuggestions = 12;
	public const int MaximumZones = 32;
	public const int MaximumCommands = 512;

	/// <summary>Suggestions for the token at <c>caret</c>. Never throws; bad input gives an empty result.</summary>
	public static SuperuserCompletionResult Suggest( string text, int caret, List<SuperuserCommandDescriptor> catalog, List<SuperuserPlayerCandidate> players )
	{
		if ( text is null || text.Length > SuperuserTokenizer.MaximumTextLength || catalog is null || catalog.Count > MaximumCommands )
			return Empty( 0 );
		var safePlayers = players is null || players.Count > SuperuserArgumentParser.MaximumOnlinePlayers ? new List<SuperuserPlayerCandidate>() : players;
		caret = Math.Clamp( caret, 0, text.Length );
		var from = text.Length > 0 && (text[0] == '/' || text[0] == '!') ? 1 : 0;
		if ( caret < from ) return Empty( caret );

		var starts = TokenStarts( text, from, caret );
		var inside = starts.Count > 0 && caret <= TokenEnd( text, starts[starts.Count - 1] );
		var tokenIndex = inside ? starts.Count - 1 : starts.Count;
		var start = inside ? starts[tokenIndex] : caret;
		var end = inside ? TokenEnd( text, start ) : caret;
		var typed = Unquote( text.Substring( start, caret - start ) ).ToLowerInvariant();

		if ( tokenIndex == 0 ) return CommandNames( catalog, typed, start, end );

		var command = Find( catalog, Unquote( text.Substring( starts[0], TokenEnd( text, starts[0] ) - starts[0] ) ).ToLowerInvariant() );
		if ( command is null ) return Empty( caret );
		var argumentIndex = tokenIndex - 1;
		var arguments = command.Arguments;
		if ( argumentIndex >= arguments.Count && arguments.Count > 0 && arguments[arguments.Count - 1].IsRemainder ) argumentIndex = arguments.Count - 1;
		if ( argumentIndex >= arguments.Count ) return new SuperuserCompletionResult( start, end, new List<string>(), command.Syntax(), "", -1 );

		var argument = arguments[argumentIndex];
		var help = command.ArgumentHelp()[argumentIndex];
		var suggestions = Values( argument, typed, safePlayers );
		if ( command.Name == "help" && argumentIndex == 0 )
			suggestions = CommandNames( catalog, typed.TrimStart( '/', '!' ), start, end ).Suggestions;
		if ( command.Name == "propzone" && argumentIndex == 1 )
		{
			var action = Unquote( text.Substring( starts[1], TokenEnd( text, starts[1] ) - starts[1] ) ).ToLowerInvariant();
			if ( action == "edit" || action == "remove" )
				suggestions = argument.Choices.Where( name => Starts( name, typed ) ).Take( MaximumZones ).ToList();
			else help = "";
		}
		return new SuperuserCompletionResult( start, end, suggestions, command.Syntax(), help, argumentIndex );
	}

	static SuperuserCompletionResult CommandNames( List<SuperuserCommandDescriptor> catalog, string typed, int start, int end )
	{
		var names = new List<string>();
		var hint = "";
		foreach ( var command in catalog )
		{
			if ( command.Name == typed ) hint = command.Syntax();
			if ( Starts( command.Name, typed ) ) names.Add( command.Name );
			foreach ( var alias in command.Aliases )
			{
				if ( alias == typed ) hint = command.Syntax();
				if ( Starts( alias, typed ) ) names.Add( alias );
			}
		}

		names.Sort( ( a, b ) => string.CompareOrdinal( a, b ) );
		return new SuperuserCompletionResult( start, end, names.Distinct().Take( MaximumSuggestions ).ToList(), hint, "", -1 );
	}

	static List<string> Values( SuperuserArgumentDescriptor argument, string typed, List<SuperuserPlayerCandidate> players )
	{
		var values = new List<string>();
		switch ( argument.Kind )
		{
			case SuperuserArgumentKind.Player: return PlayerValues( typed, players );
			case SuperuserArgumentKind.Duration: return DurationValues( typed );
			case SuperuserArgumentKind.Boolean:
				values.Add( "true" );
				values.Add( "false" );
				break;
			case SuperuserArgumentKind.Choice:
				values.AddRange( argument.Choices );
				break;
		}

		return values.Where( value => Starts( value.ToLowerInvariant(), typed ) ).Take( MaximumSuggestions ).ToList();
	}

	// Names starting with the text first, then names containing it, then Steam IDs starting with it; quoted when needed
	static List<string> PlayerValues( string typed, List<SuperuserPlayerCandidate> players )
	{
		var sorted = players.Where( player => player.DisplayName is not null ).ToList();
		sorted.Sort( ( a, b ) => string.CompareOrdinal( a.DisplayName.ToLowerInvariant(), b.DisplayName.ToLowerInvariant() ) );
		var values = new List<string>();
		foreach ( var player in sorted )
			if ( Starts( player.DisplayName.ToLowerInvariant(), typed ) ) values.Add( Quote( player.DisplayName ) );
		foreach ( var player in sorted )
		{
			var name = player.DisplayName.ToLowerInvariant();
			if ( typed.Length > 0 && !Starts( name, typed ) && name.Contains( typed ) ) values.Add( Quote( player.DisplayName ) );
		}

		if ( SuperuserSteamId.IsDigits( typed ) )
			foreach ( var player in players )
				if ( Starts( player.SteamId, typed ) ) values.Add( player.SteamId );
		return values.Distinct().Take( MaximumSuggestions ).ToList();
	}

	// Common lengths, or the typed number with each unit: "3" offers 3m 3h 3d 3w
	static List<string> DurationValues( string typed )
	{
		var values = new List<string>();
		if ( SuperuserSteamId.IsDigits( typed ) && typed[0] != '0' && typed.Length < 10 )
		{
			foreach ( var unit in "mhdw" ) values.Add( typed + unit );
			return values;
		}

		foreach ( var common in new[] { "5m", "1h", "1d", "1w", "perm" } )
			if ( Starts( common, typed ) ) values.Add( common );
		return values;
	}

	static SuperuserCommandDescriptor Find( List<SuperuserCommandDescriptor> catalog, string name )
		=> catalog.FirstOrDefault( command => command.Answers( name ) );

	// An ordinal prefix test: string.StartsWith( string ) compares by culture, and StringComparison is out of reach
	static bool Starts( string text, string prefix )
		=> text.Length >= prefix.Length && string.CompareOrdinal( text, 0, prefix, 0, prefix.Length ) == 0;

	// Where each token starts, for tokens that start before the caret; quotes keep spaces, as the tokenizer does
	static List<int> TokenStarts( string text, int from, int caret )
	{
		var starts = new List<int>();
		var index = from;
		while ( index < caret && starts.Count <= SuperuserTokenizer.MaximumTokens )
		{
			if ( char.IsWhiteSpace( text[index] ) )
			{
				index++;
				continue;
			}

			starts.Add( index );
			index = TokenEnd( text, index );
		}

		return starts;
	}

	static int TokenEnd( string text, int start )
	{
		var quote = text[start] == '"' || text[start] == '\'' ? text[start] : ' ';
		var index = quote == ' ' ? start : start + 1;
		while ( index < text.Length )
		{
			var character = text[index];
			if ( quote == ' ' && char.IsWhiteSpace( character ) ) return index;
			if ( quote != ' ' && character == '\\' && index + 1 < text.Length )
			{
				index += 2;
				continue;
			}

			index++;
			if ( quote != ' ' && character == quote ) return index;
		}

		return index;
	}

	static string Unquote( string token )
	{
		if ( token.Length == 0 || (token[0] != '"' && token[0] != '\'') ) return token;
		var quote = token[0];
		var text = new StringBuilder();
		for ( var i = 1; i < token.Length; i++ )
		{
			if ( token[i] == quote ) break;
			if ( token[i] == '\\' && i + 1 < token.Length ) i++;
			text.Append( token[i] );
		}

		return text.ToString();
	}

	static string Quote( string name )
	{
		var plain = true;
		foreach ( var character in name )
			if ( char.IsWhiteSpace( character ) || character == '"' || character == '\'' || character == '\\' ) plain = false;
		return plain ? name : "\"" + name.Replace( "\\", "\\\\" ).Replace( "\"", "\\\"" ) + "\"";
	}

	static SuperuserCompletionResult Empty( int caret ) => new SuperuserCompletionResult( caret, caret, new List<string>(), "", "", -1 );
}

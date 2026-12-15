/// <summary>
/// Turns a command's argument tokens into typed values against its descriptor and the players it can name: those
/// online now and, for arguments that don't need the player online, those who left this session.
/// Errors name the argument and what it expects, in plain words. Parsing grants no authority: permission, rank and
/// immunity are checked when the command runs.
/// </summary>
public static class SuperuserArgumentParser
{
	public const int MaximumPlayerChoices = 16;
	public const int MaximumOnlinePlayers = 1024;
	/// <summary>Online players plus the recently disconnected ones (see <see cref="SuperuserDepartures"/>).</summary>
	public const int MaximumCandidates = MaximumOnlinePlayers + SuperuserDepartures.MaximumKept;
	const int MaximumNumberLength = 32;
	const int MaximumIntegerDigits = 18;
	const int ShownChoices = 16;

	/// <summary>
	/// Parses the tokens after the command name, from <see cref="SuperuserTokenizer"/> or a menu form (checked here
	/// either way). <c>players</c>: the online players and the recently disconnected ones (<see cref="SuperuserPlayerCandidate.IsOnline"/> false).
	/// </summary>
	public static SuperuserParseResult Parse( SuperuserCommandDescriptor command, List<string> tokens, List<SuperuserPlayerCandidate> players )
	{
		var choices = new List<SuperuserPlayerCandidate>();
		var invalid = SuperuserTokenizer.Validate( tokens );
		if ( invalid is not null ) return Failed( invalid, choices );
		if ( players is null || players.Count > MaximumCandidates )
			return Failed( "The online player list is unavailable or too long.", choices );

		var values = new SuperuserArguments();
		var index = 0;
		foreach ( var argument in command.Arguments )
		{
			if ( index == tokens.Count )
			{
				if ( argument.IsOptional ) break;
				return Failed( $"Missing '{argument.Name}'. Usage: {command.Syntax()}", choices );
			}

			var text = argument.IsRemainder ? string.Join( " ", tokens.Skip( index ) ) : tokens[index];
			index = argument.IsRemainder ? tokens.Count : index + 1;
			var error = argument.Kind == SuperuserArgumentKind.Player
				? PutPlayer( argument, text, players, values, choices )
				: PutValue( argument, text, values );
			if ( error is not null ) return Failed( error, choices );
		}

		if ( index != tokens.Count ) return Failed( $"Too many arguments. Usage: {command.Syntax()}", choices );
		return new SuperuserParseResult( values, null, choices );
	}

	/// <summary>What an argument accepts, in plain words (`a whole number from 1 to 10`).</summary>
	public static string Expected( SuperuserArgumentDescriptor argument )
	{
		switch ( argument.Kind )
		{
			case SuperuserArgumentKind.Integer: return "a whole number" + Bounds( argument );
			case SuperuserArgumentKind.Number: return "a number" + Bounds( argument );
			case SuperuserArgumentKind.Boolean: return "true or false";
			case SuperuserArgumentKind.Duration: return "a duration like 30m, 2h, 7d, or perm";
			case SuperuserArgumentKind.Choice:
				var shown = string.Join( ", ", argument.Choices.Take( ShownChoices ) );
				return "one of: " + shown + (argument.Choices.Count > ShownChoices ? ", …" : "");
			case SuperuserArgumentKind.Player:
				return RequiresOnline( argument ) ? "an online player's Steam ID or exact name" : "a Steam ID, or the exact name of a player online or recently disconnected";
		}

		return argument.IsRemainder ? "text, the rest of the line" : "text";
	}

	static string PutValue( SuperuserArgumentDescriptor argument, string text, SuperuserArguments values )
	{
		var name = argument.Name;
		switch ( argument.Kind )
		{
			case SuperuserArgumentKind.Text:
				values.PutText( name, text );
				return null;

			case SuperuserArgumentKind.Integer:
				if ( !IsInteger( text ) ) break;
				var integer = ReadInteger( text );
				if ( !InIntegerBounds( argument, integer ) ) break;
				values.PutInteger( name, integer );
				return null;

			case SuperuserArgumentKind.Number:
				if ( !IsNumber( text ) ) break;
				var number = ReadNumber( text );
				if ( !InBounds( argument, number ) ) break;
				values.PutNumber( name, number );
				return null;

			case SuperuserArgumentKind.Boolean:
				var lower = text.ToLowerInvariant();
				if ( lower != "true" && lower != "false" ) break;
				values.PutBoolean( name, lower == "true" );
				return null;

			case SuperuserArgumentKind.Choice:
				var lowerChoice = text.ToLowerInvariant();
				foreach ( var choice in argument.Choices )
				{
					if ( choice.ToLowerInvariant() != lowerChoice ) continue;
					values.PutText( name, choice );
					return null;
				}

				break;

			case SuperuserArgumentKind.Duration:
				var duration = SuperuserDuration.Parse( text );
				if ( duration is null ) break;
				values.PutDuration( name, duration );
				return null;
		}

		return $"'{name}' must be {Expected( argument )}.";
	}

	// A Steam ID (online or not, as the policy allows), else the exact name, without case, of one player online (or,
	// when the argument doesn't need them online, recently disconnected). A name made of digits that is also someone
	// else's Steam ID is never guessed, nor a name both an online and a departed player have: all are offered.
	static string PutPlayer( SuperuserArgumentDescriptor argument, string text, List<SuperuserPlayerCandidate> players,
		SuperuserArguments values, List<SuperuserPlayerCandidate> choices )
	{
		var name = argument.Name;
		var online = RequiresOnline( argument );
		var eligible = online ? players.Where( player => player.IsOnline ).ToList() : players;
		if ( SuperuserSteamId.IsDigits( text ) )
		{
			if ( !SuperuserSteamId.IsValid( text ) ) return $"'{name}': {text} isn't a valid Steam ID.";
			var named = eligible.FirstOrDefault( player => player.DisplayName == text && player.SteamId != text );
			if ( named is not null )
			{
				choices.Add( named );
				choices.Add( eligible.FirstOrDefault( player => player.SteamId == text ) ?? new SuperuserPlayerCandidate( text, "(Steam ID, not online)" ) );
				return $"'{name}': {text} is a Steam ID and also another player's name. Pick one.";
			}

			if ( online && !eligible.Any( player => player.SteamId == text ) )
				return $"'{name}': no player with Steam ID {text} is online.";
			values.PutPlayer( name, text );
			return null;
		}

		var lower = text.ToLowerInvariant();
		var matches = eligible.Where( player => player.DisplayName is not null && player.DisplayName.ToLowerInvariant() == lower ).ToList();
		if ( matches.Count == 0 )
			return online ? $"'{name}': no online player is named '{text}'."
				: $"'{name}': no player online or recently disconnected is named '{text}'. Use a Steam ID for others.";

		if ( matches.Count > 1 )
		{
			matches.Sort( ( a, b ) => CompareSteamIds( a.SteamId, b.SteamId ) );
			choices.AddRange( matches.Take( MaximumPlayerChoices ) );
			return $"'{name}': {matches.Count} players are named '{text}'. Use a Steam ID.";
		}

		values.PutPlayer( name, matches[0].SteamId );
		return null;
	}

	static bool RequiresOnline( SuperuserArgumentDescriptor argument )
		=> argument.TargetPolicy == SuperuserTargetPolicy.OnlinePlayer || argument.TargetPolicy == SuperuserTargetPolicy.PunitiveOnlinePlayer;

	// Numeric order for canonical decimal IDs: shorter is smaller, same length compares by text
	static int CompareSteamIds( string a, string b ) => a.Length != b.Length ? a.Length - b.Length : string.CompareOrdinal( a, b );

	public static bool IsInteger( string text )
	{
		var digits = text.StartsWith( "-" ) || text.StartsWith( "+" ) ? text.Substring( 1 ) : text;
		return digits.Length <= MaximumIntegerDigits && SuperuserSteamId.IsDigits( digits );
	}

	public static long ReadInteger( string text )
	{
		long value = 0;
		var start = text[0] == '-' || text[0] == '+' ? 1 : 0;
		for ( var i = start; i < text.Length; i++ ) value = value * 10 + (text[i] - '0');
		return text[0] == '-' ? -value : value;
	}

	// Plain decimals only (no exponent, no thousands separators), the same in every culture: 2, -0.5, .25, 3.
	public static bool IsNumber( string text )
	{
		if ( text.Length == 0 || text.Length > MaximumNumberLength ) return false;
		var start = text[0] == '-' || text[0] == '+' ? 1 : 0;
		var digits = 0;
		var dots = 0;
		for ( var i = start; i < text.Length; i++ )
		{
			if ( text[i] == '.' ) dots++;
			else if ( text[i] >= '0' && text[i] <= '9' ) digits++;
			else return false;
		}

		return digits > 0 && dots <= 1;
	}

	public static double ReadNumber( string text )
	{
		double value = 0;
		double scale = 1;
		var fraction = false;
		var start = text[0] == '-' || text[0] == '+' ? 1 : 0;
		for ( var i = start; i < text.Length; i++ )
		{
			if ( text[i] == '.' )
			{
				fraction = true;
				continue;
			}

			value = value * 10 + (text[i] - '0');
			if ( fraction ) scale *= 10;
		}

		value /= scale;
		return text[0] == '-' ? -value : value;
	}

	static bool InBounds( SuperuserArgumentDescriptor argument, double value )
		=> !argument.HasBounds || (value >= argument.Minimum && value <= argument.Maximum);

	// Exact for whole numbers: a long past 2^53 rounds when made a double, so a tie is settled on the long itself
	static bool InIntegerBounds( SuperuserArgumentDescriptor argument, long value )
		=> !argument.HasBounds || (Compare( value, argument.Minimum ) >= 0 && Compare( value, argument.Maximum ) <= 0);

	// The parser reads at most 18 digits, so a tie leaves the bound whole and inside a long's range
	static int Compare( long value, double bound )
	{
		var rounded = (double)value;
		if ( rounded != bound ) return rounded < bound ? -1 : 1;
		var whole = (long)bound;
		return value < whole ? -1 : (value > whole ? 1 : 0);
	}

	static string Bounds( SuperuserArgumentDescriptor argument )
	{
		return argument.HasBounds ? " from " + Format( argument.Minimum ) + " to " + Format( argument.Maximum ) : "";
	}

	/// <summary>Decimal places <see cref="Format"/> keeps.</summary>
	public const int FormatPlaces = 12;

	/// <summary>The largest magnitude <see cref="Format"/> writes with a fraction; larger ones are written whole (and capped there).</summary>
	public const double MaximumMagnitude = 1e15;

	const double PlacesScale = 1e12;

	/// <summary>
	/// A number as plain decimal text that <see cref="IsNumber"/> reads back: no exponent and no culture (a '-' sign and
	/// a '.' point), at most <see cref="FormatPlaces"/> decimal places with trailing zeros trimmed.
	/// </summary>
	public static string Format( double value )
	{
		if ( !double.IsFinite( value ) ) return "0";
		var magnitude = Math.Min( Math.Abs( value ), MaximumMagnitude );
		var whole = (long)Math.Floor( magnitude );
		var fraction = (long)Math.Round( (magnitude - whole) * PlacesScale );
		if ( fraction >= (long)PlacesScale )
		{
			whole++;
			fraction = 0;
		}

		var text = Digits( whole );
		if ( fraction > 0 ) text += "." + Digits( fraction ).PadLeft( FormatPlaces, '0' ).TrimEnd( '0' );
		return value < 0 && (whole > 0 || fraction > 0) ? "-" + text : text;
	}

	/// <summary>A whole number as plain decimal text, without culture.</summary>
	public static string Whole( long value ) => value < 0 ? "-" + Digits( -value ) : Digits( value );

	// The digits of a number from 0 (a long's minimum can't be negated; the parser never reads one)
	static string Digits( long value )
	{
		if ( value <= 0 ) return "0";
		var text = "";
		for ( var i = 0; i < 20 && value > 0; i++ )
		{
			text = (char)('0' + (int)(value % 10)) + text;
			value /= 10;
		}

		return text;
	}

	static SuperuserParseResult Failed( string error, List<SuperuserPlayerCandidate> choices ) => new SuperuserParseResult( null, error, choices );
}

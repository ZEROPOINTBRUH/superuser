/// <summary>
/// The command bar's completion, kept apart from the bar so any text input can reuse it (a module's chat box, a
/// game's own console). Three layers, take the ones you need:
/// <list type="number">
/// <item><see cref="SuperuserCompletion.Suggest"/> (Core, engine-free): the line, the caret, the catalog
/// (<see cref="SuperuserMenuData.Commands"/>: only what this player may run) and the players online give what to
/// replace, the values to offer, the usage and the argument's help.</item>
/// <item><see cref="Rows"/> here: those values as <see cref="SuperuserSuggestion"/> rows for a
/// <see cref="SuperuserSuggestField"/> (players with their avatar, commands with what they do, durations in
/// words), each row's <c>Key</c> the whole line with the value put in.</item>
/// <item><see cref="SuperuserCommandBarPanel"/>: the field, the hint line and Enter/Tab/Escape.</item>
/// </list>
/// Nothing is kept between calls; <see cref="Candidates"/> fills a list the caller keeps.
/// </summary>
public static class SuperuserCommandCompleter
{
	/// <summary>Fills <paramref name="into"/> (cleared first) with the players a player argument may name.</summary>
	public static void Candidates( SuperuserMenuData data, List<SuperuserPlayerCandidate> into )
	{
		into.Clear();
		var players = data.Players();
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
			into.Add( new SuperuserPlayerCandidate( players[i].SteamId, players[i].Name ) );
	}

	/// <summary>
	/// The rows for <paramref name="result"/> (from <see cref="SuperuserCompletion.Suggest"/> on <paramref name="line"/>):
	/// each one's <c>Key</c> is the line with the value put in and a space after it, ready for the next argument.
	/// </summary>
	public static List<SuperuserSuggestion> Rows( string line, SuperuserCompletionResult result, SuperuserMenuData data )
	{
		var rows = new List<SuperuserSuggestion>();
		var text = line ?? "";
		var start = Math.Clamp( result.ReplaceStart, 0, text.Length );
		var end = Math.Clamp( result.ReplaceEnd, start, text.Length );
		var before = text.Substring( 0, start );
		var after = text.Substring( end );
		var kind = Kind( result, text, data );
		var rest = after == "" ? " " : after;
		var limit = kind == "zone" ? SuperuserCompletion.MaximumZones : SuperuserCompletion.MaximumSuggestions;
		for ( int i = 0; i < result.Suggestions.Count && i < limit; i++ )
		{
			var value = result.Suggestions[i];
			if ( kind == "player" && AddPlayers( rows, value, before, rest, data ) ) continue;
			var row = new SuperuserSuggestion();
			row.Kind = "complete";
			row.Name = value;
			row.Key = before + value + rest;
			Describe( row, value, kind, data );
			rows.Add( row );
		}
		return rows;
	}

	// A player row per player the value names, each with their avatar, rank and Steam id; a name two players share
	// goes in as each one's Steam id, so the line names exactly one. False when the value names no one online.
	static bool AddPlayers( List<SuperuserSuggestion> rows, string value, string before, string rest, SuperuserMenuData data )
	{
		var players = data.Players();
		var named = 0;
		for ( int i = 0; i < players.Count && i < SuperuserArgumentParser.MaximumOnlinePlayers; i++ )
			if ( Names( players[i], value ) ) named++;
		if ( named == 0 ) return false;
		for ( int i = 0; i < players.Count && rows.Count < SuperuserCompletion.MaximumSuggestions; i++ )
		{
			var player = players[i];
			if ( !Names( player, value ) ) continue;
			var row = new SuperuserSuggestion();
			row.Kind = "complete";
			row.Name = player.Name;
			row.Key = before + (named > 1 ? player.SteamId : value) + rest;
			row.Picture = "avatar:" + player.SteamId;
			row.Sub = (player.RankTitle != "" ? player.RankTitle + "   " : "") + player.SteamId;
			rows.Add( row );
		}
		return true;
	}

	static bool Names( SuperuserMenuPlayer player, string value ) => player.SteamId == value || SuperuserCommandLine.Quote( player.Name ) == value;

	// What the values are: "command" on the name, else the argument's kind
	static string Kind( SuperuserCompletionResult result, string line, SuperuserMenuData data )
	{
		if ( result.ArgumentIndex < 0 ) return "command";
		var command = Command( line, data );
		if ( command is null ) return "";
		if ( command.Name == "propzone" && result.ArgumentIndex == 1 ) return "zone";
		if ( command.Name == "help" && result.ArgumentIndex == 0 ) return "command";
		if ( command.Name == SuperuserMenuCommand.Name && result.ArgumentIndex == 1 ) return "menukey";
		if ( SuperuserLocale.IsEnabled() && command.Name == SuperuserLocalizationCommand.Name && result.ArgumentIndex == 0 ) return "language";
		var arguments = command.Arguments;
		var kind = arguments[result.ArgumentIndex].Kind;
		if ( kind == SuperuserArgumentKind.Player ) return "player";
		return kind == SuperuserArgumentKind.Duration ? "duration" : "";
	}

	static void Describe( SuperuserSuggestion row, string value, string kind, SuperuserMenuData data )
	{
		row.Icon = "chevron-right";
		if ( kind == "command" )
		{
			row.Icon = "code";
			var command = Named( data, value );
			row.Sub = command is null ? "" : command.Description;
		}
		else if ( kind == "zone" ) row.Icon = "frame";
		else if ( kind == "duration" ) row.Sub = Words( value );
		else if ( kind == "menukey" ) row.Sub = SuperuserMenuCommand.KeyHint( value );
		else if ( kind == "language" ) row.Sub = SuperuserLocalizationCommand.LanguageHint( value );
	}

	/// <summary>A duration in words: "30m" → "30 minutes", "perm" → "For good"; "" for anything else.</summary>
	public static string Words( string value )
	{
		var duration = SuperuserDuration.Parse( value );
		if ( duration is null ) return "";
		if ( duration.IsPermanent ) return SuperuserLocale.Text( "For good" );
		var seconds = duration.Seconds;
		if ( seconds % SuperuserDuration.Day == 0 ) return Count( seconds / SuperuserDuration.Day, "day" );
		if ( seconds % SuperuserDuration.Hour == 0 ) return Count( seconds / SuperuserDuration.Hour, "hour" );
		if ( seconds % SuperuserDuration.Minute == 0 ) return Count( seconds / SuperuserDuration.Minute, "minute" );
		return Count( seconds, "second" );
	}

	static string Count( long amount, string unit ) => amount + " " + unit + (amount == 1 ? "" : "s");

	/// <summary>The command a line starts with (with or without its /), or null.</summary>
	public static SuperuserCommandDescriptor Command( string line, SuperuserMenuData data )
	{
		var text = (line ?? "").TrimStart();
		if ( text.StartsWith( "/" ) || text.StartsWith( "!" ) ) text = text.Substring( 1 );
		var space = text.IndexOf( ' ' );
		return Named( data, (space < 0 ? text : text.Substring( 0, space )).ToLowerInvariant() );
	}

	static SuperuserCommandDescriptor Named( SuperuserMenuData data, string name )
	{
		if ( data.IsAdmin() && SuperuserLocale.IsEnabled() && name == SuperuserLocalizationCommand.Name ) return SuperuserLocalizationCommand.Descriptor();
		var commands = data.Commands();
		for ( int i = 0; i < commands.Count && i < SuperuserCompletion.MaximumCommands; i++ )
			if ( commands[i].Answers( name ) ) return commands[i];
		if ( data.IsAdmin() && name == SuperuserMenuCommand.Name ) return SuperuserMenuCommand.Descriptor();
		return null;
	}
}

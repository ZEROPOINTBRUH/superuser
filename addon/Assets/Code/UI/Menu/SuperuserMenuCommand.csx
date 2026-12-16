/// <summary>
/// Local client-only <c>/menu</c> command for admins (especially on keyboards without an Insert key): <c>/menu</c>
/// opens the admin menu, <c>/menu key</c> shows the current binding, and <c>/menu key &lt;key&gt;</c> rebinds it
/// immediately with key-name autocomplete. Handled locally before anything is sent to the host.
/// </summary>
public static class SuperuserMenuCommand
{
	public const string Name = "menu";
	const int MaximumTokens = 8;

	/// <summary>Descriptor used for command bar and palette autocomplete (admins only).</summary>
	public static SuperuserCommandDescriptor Descriptor()
		=> new SuperuserCommandDescriptor( Name, SuperuserPermissions.Help, "Open the admin menu, or rebind its key. In chat, !menu opens it too.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Choice( "action", "Leave empty to open the menu, or type key to rebind it.", new List<string> { "key" } ).Optional() )
			.Argument( SuperuserArgumentDescriptor.Choice( "key", "Key that opens the menu.", SuperuserMenuKey.CompletableKeys() ).Optional() );
	/// <summary>Fills <paramref name="into"/> with the host commands plus <c>/menu</c> when this player is an admin.</summary>
	public static void FillCatalog( SuperuserMenuData data, List<SuperuserCommandDescriptor> into )
	{
		into.Clear();
		if ( data is null ) return;
		var commands = data.Commands();
		var hasMenu = false;
		for ( int i = 0; i < commands.Count && into.Count < SuperuserCompletion.MaximumCommands; i++ )
		{
			if ( commands[i].Answers( Name ) ) hasMenu = true;
			into.Add( commands[i] );
		}
		if ( data.IsAdmin() && !hasMenu && into.Count < SuperuserCompletion.MaximumCommands )
			into.Add( Descriptor() );
	}

	/// <summary>Whether <paramref name="line"/> invokes <c>menu</c> (with or without a leading / or !).</summary>
	public static bool IsMenuLine( string line )
	{
		var text = (line ?? "").TrimStart();
		if ( text.StartsWith( "/" ) || text.StartsWith( "!" ) ) text = text.Substring( 1 ).TrimStart();
		var space = text.IndexOf( ' ' );
		var first = (space < 0 ? text : text.Substring( 0, space )).ToLowerInvariant();
		return first == Name;
	}

	/// <summary>Sub-label for a key suggestion row ("Page Up", "Insert (current)", "/ (command bar)").</summary>
	public static string KeyHint( string value )
	{
		var normalized = SuperuserMenuKey.Normalize( value );
		var label = SuperuserMenuKey.Label( normalized );
		if ( normalized == SuperuserMenuKey.Key() ) return label + " (current)";
		if ( normalized == SuperuserCommandBarKey.Key() ) return label + " (command bar)";
		return label;
	}

	/// <summary>
	/// Handles <c>/menu</c> and <c>/menu key &lt;key&gt;</c> locally. Returns true when <paramref name="commandLine"/>
	/// is a <c>menu</c> command (succeeded or refused), false for every other command.
	/// </summary>
	public static bool TryRun( string commandLine, SuperuserMenuData data, Sandbox.UI.Panel toastHost )
	{
		var tokens = SplitTokens( commandLine );
		if ( tokens.Count == 0 || tokens[0].ToLowerInvariant() != Name ) return false;

		if ( data is null || !data.IsAdmin() )
		{
			Toast( toastHost, "You don't have access to the admin menu.", "error" );
			return true;
		}

		if ( tokens.Count == 1 )
		{
			if ( !SuperuserMenu.OpenIn( Game.ActiveScene ) )
				Toast( toastHost, "The admin menu isn't ready yet.", "error" );
			return true;
		}

		if ( tokens[1].ToLowerInvariant() == "key" )
		{
			RunKey( tokens, toastHost );
			return true;
		}

		Toast( toastHost, "Use /menu to open the menu, or /menu key <key> to rebind it.", "error" );
		return true;
	}

	static void RunKey( List<string> tokens, Sandbox.UI.Panel toastHost )
	{
		if ( tokens.Count == 2 )
		{
			var current = SuperuserMenuKey.Label( SuperuserMenuKey.Key() );
			Toast( toastHost, "Menu key is " + current + ". Use /menu key <key> to change it.", "info" );
			return;
		}

		if ( tokens.Count > 3 )
		{
			Toast( toastHost, "Use /menu key <key> with a single key name.", "error" );
			return;
		}

		var raw = tokens[2];
		var normalized = SuperuserMenuKey.Normalize( raw );
		if ( !SuperuserMenuKey.Usable( normalized ) )
		{
			Toast( toastHost, SuperuserMenuKey.Set( normalized ), "error" );
			return;
		}

		if ( !SuperuserMenuKey.IsKnown( normalized ) )
		{
			Toast( toastHost, "Unknown key '" + raw + "'. Try home, end, pageup, m, o, or ].", "error" );
			return;
		}

		var refused = SuperuserMenuKey.Set( normalized );
		if ( refused != "" )
		{
			Toast( toastHost, refused, "error" );
			return;
		}

		SuperuserMenu.RefreshKeyIn( Game.ActiveScene );
		Toast( toastHost, "The menu now opens with " + SuperuserMenuKey.Label( normalized ) + ".", "ok" );
	}

	// Whitespace split (keys never contain spaces, and "'" must work without triggering quote parsing)
	static List<string> SplitTokens( string commandLine )
	{
		var tokens = new List<string>();
		var text = (commandLine ?? "").Trim();
		if ( text.StartsWith( "/" ) || text.StartsWith( "!" ) ) text = text.Substring( 1 ).Trim();
		if ( text == "" ) return tokens;

		var parts = text.Split( ' ' );
		for ( int i = 0; i < parts.Length && tokens.Count < MaximumTokens; i++ )
			if ( parts[i] != "" ) tokens.Add( parts[i] );
		return tokens;
	}

	static void Toast( Sandbox.UI.Panel host, string text, string tone )
	{
		if ( host is not null ) SuperuserToasts.Show( host, text, tone, "", null );
	}
}

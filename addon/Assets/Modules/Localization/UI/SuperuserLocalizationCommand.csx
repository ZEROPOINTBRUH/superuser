/// <summary>
/// Local client-side <c>/language [code]</c> command mirroring <see cref="SuperuserMenuCommand"/>: prints the active
/// menu language and supported codes, or sets the caller's client language (<c>en</c>, <c>ru</c>, <c>pt-br</c>,
/// <c>zh-cn</c>, <c>de</c>, <c>fr</c>, <c>ja</c>, <c>ko</c>, or <c>default</c>/<c>auto</c>).
/// </summary>
public static class SuperuserLocalizationCommand
{
	public const string Name = "language";
	const int MaximumTokens = 8;

	/// <summary>Values offered by <c>/language</c> autocomplete.</summary>
	public static List<string> CompletableChoices()
		=> new List<string> { "en", "ru", "pt-br", "zh-cn", "de", "fr", "ja", "ko", "default" };

	/// <summary>Descriptor used for client command bar and palette autocomplete.</summary>
	public static SuperuserCommandDescriptor Descriptor()
		=> new SuperuserCommandDescriptor( Name, SuperuserPermissions.Help, "Show or change the admin menu language.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Choice( "language", "Language code (en, ru, pt-br, zh-cn, de, fr, ja, ko) or default.", CompletableChoices() ).Optional() );

	/// <summary>Descriptor registered on the host (accepts aliases and native names as text).</summary>
	public static SuperuserCommandDescriptor HostDescriptor()
		=> new SuperuserCommandDescriptor( Name, SuperuserPermissions.Help, "Show or change the admin menu language.", SuperuserExecutionPolicy.ReadOnly )
			.Argument( SuperuserArgumentDescriptor.Text( "language", "Language code (en, ru, pt-br, zh-cn, de, fr, ja, ko) or default." ).Optional() );

	/// <summary>Fills <paramref name="into"/> with host commands plus <c>/language</c> when this player is an admin.</summary>
	public static void FillCatalog( SuperuserMenuData data, List<SuperuserCommandDescriptor> into )
	{
		if ( data is null || !data.IsAdmin() ) return;
		for ( int i = 0; i < into.Count && i < SuperuserCompletion.MaximumCommands; i++ )
		{
			if ( !into[i].Answers( Name ) ) continue;
			into[i] = Descriptor();
			return;
		}
		if ( into.Count < SuperuserCompletion.MaximumCommands ) into.Add( Descriptor() );
	}

	/// <summary>Whether <paramref name="line"/> invokes <c>language</c> (with or without a leading / or !).</summary>
	public static bool IsLanguageLine( string line )
	{
		var text = (line ?? "").TrimStart();
		if ( text.StartsWith( "/" ) || text.StartsWith( "!" ) ) text = text.Substring( 1 ).TrimStart();
		var space = text.IndexOf( ' ' );
		var first = (space < 0 ? text : text.Substring( 0, space )).ToLowerInvariant();
		return first == Name;
	}

	/// <summary>Sub-label for a language suggestion row ("Русский", "English (current)", "Server default (English)").</summary>
	public static string LanguageHint( string value )
	{
		var key = (value ?? "").Trim().ToLowerInvariant();
		if ( key == "default" || key == "auto" )
		{
			var label = SuperuserLocale.Format( "Server default ({0})", SuperuserLocale.NativeName( SuperuserLocale.ServerDefault() ), null, null );
			return SuperuserLocale.OverrideCode() == "" ? SuperuserLocale.Format( "{0} (current)", label, null, null ) : label;
		}
		var normalized = SuperuserLocale.Normalize( value );
		if ( normalized == "" ) return value ?? "";
		var name = SuperuserLocale.NativeName( normalized );
		return normalized == SuperuserLocale.Code() ? SuperuserLocale.Format( "{0} (current)", name, null, null ) : name;
	}

	/// <summary>
	/// Handles <c>/language</c> and <c>/language &lt;code|default&gt;</c> locally. Returns true when handled (succeeded
	/// or refused), false for every other command.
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

		SuperuserLocalizationPacks.RegisterAll();
		if ( tokens.Count == 1 )
		{
			var active = SuperuserLocale.Code();
			var list = string.Join( ", ", SuperuserLocale.Codes() );
			var text = SuperuserLocale.Format( "Current language: {0} ({1}). Supported: {2}.", SuperuserLocale.NativeName( active ), active, list );
			Toast( toastHost, text, "info" );
			return true;
		}

		if ( tokens.Count > 2 )
		{
			Toast( toastHost, "Use /language [code] with a single language code or default.", "error" );
			return true;
		}

		ApplyChoice( tokens[1], toastHost );
		return true;
	}

	static void ApplyChoice( string raw, Sandbox.UI.Panel toastHost )
	{
		var refused = SuperuserLocaleMemory.Set( raw );
		if ( refused != "" )
		{
			Toast( toastHost, refused, "error" );
			return;
		}
		var active = SuperuserLocale.Code();
		var label = SuperuserLocale.NativeName( active );
		var message = SuperuserLocale.OverrideCode() == ""
			? SuperuserLocale.Format( "Language reset to server default ({0}).", label, null, null )
			: SuperuserLocale.Format( "Language set to {0}.", label, null, null );
		Toast( toastHost, message, "ok" );
	}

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

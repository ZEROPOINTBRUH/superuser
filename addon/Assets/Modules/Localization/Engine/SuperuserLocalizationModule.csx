/// <summary>
/// Bundled Localization module: translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese,
/// Simplified Chinese, German, French, Japanese, and Korean). Declares the server default language setting
/// (<c>localization.default</c>), registers the 7 lazy language packs, syncs the default to clients, and provides
/// <c>/language [code]</c>.
/// </summary>
public sealed class SuperuserLocalizationModule : SuperuserModule
{
	public const string DefaultLanguageSetting = "localization.default";
	public const string Choices = "en,ru,pt-br,zh-cn,de,fr,ja,ko";

	public override string Id() => "localization";
	public override string Title() => "Localization";
	public override string Description() => "Translates the admin menu into 8 languages (English, Russian, Brazilian Portuguese, Simplified Chinese, German, French, Japanese, and Korean).";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		SuperuserLocalizationPacks.RegisterAll();
		Superuser.Setting( DefaultLanguageSetting, "choice", SuperuserLocale.DefaultCode, 0, 0, Choices,
			"Language", "settings", "Default language",
			"Menu language for admins who have not picked their own.", false );
		Superuser.Command( SuperuserLocalizationCommand.HostDescriptor() );
		var net = SuperuserLocalizationNet.Ensure( Game.ActiveScene );
		SyncDefault( net );
	}

	public override void Stop()
	{
		SuperuserLocalizationNet.Remove( Game.ActiveScene );
		SuperuserLocale.SetServerDefault( SuperuserLocale.DefaultCode );
	}

	public override void OnSettingChanged( string key )
	{
		if ( key != DefaultLanguageSetting ) return;
		SyncDefault( SuperuserLocalizationNet.Find( Game.ActiveScene ) );
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command != SuperuserLocalizationCommand.Name ) return;
		if ( !Superuser.HasArg( "language" ) )
		{
			var current = SuperuserLocale.ServerDefault();
			var label = SuperuserLocale.NativeName( current );
			Superuser.Reply( "Server default language: " + label + " (" + current + "). Supported: " + Choices + ", or default. Use /language <code> to set your menu language." );
			return;
		}
		var raw = (Superuser.ArgText( "language" ) ?? "").Trim();
		if ( caller is null )
		{
			Superuser.Refuse( "unsupported", "Client menu language can only be changed by a player. Use /set localization.default <code> for the server default." );
			return;
		}
		ApplyForCaller( caller, raw );
	}

	static void ApplyForCaller( Connection caller, string raw )
	{
		var lower = raw.ToLowerInvariant();
		var isDefault = lower == "" || lower == "default" || lower == "auto";
		var normalized = isDefault ? "" : SuperuserLocale.Normalize( raw );
		if ( !isDefault && normalized == "" )
		{
			Superuser.Refuse( "invalid", "Unknown language '" + raw + "'. Supported: " + Choices + ", or default." );
			return;
		}
		var net = SuperuserLocalizationNet.Ensure( Game.ActiveScene );
		net.SendLanguage( caller, isDefault ? "default" : normalized );
		if ( isDefault )
		{
			var server = SuperuserLocale.ServerDefault();
			Superuser.Reply( SuperuserLocale.Format( "Language reset to server default ({0}).", SuperuserLocale.NativeName( server ), null, null ) );
			return;
		}
		Superuser.Reply( SuperuserLocale.Format( "Language set to {0}.", SuperuserLocale.NativeName( normalized ) + " (" + normalized + ")", null, null ) );
	}

	static void SyncDefault( SuperuserLocalizationNet net )
	{
		var value = SuperuserLocale.Normalize( Superuser.SettingValue( DefaultLanguageSetting ) );
		if ( value == "" ) value = SuperuserLocale.DefaultCode;
		SuperuserLocale.SetServerDefault( value );
		if ( net is not null ) net.DefaultLanguage = value;
	}
}

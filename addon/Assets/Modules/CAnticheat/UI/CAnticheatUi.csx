/// <summary>
/// Small shared pieces of CAnticheat's menu: reading the host's JSON items safely, times for people ("4 min ago" with
/// the exact UTC time on hover), the words for actions and presets, and the menu's setting for a key.
/// </summary>
public static class CAnticheatUi
{
	public const string StyleSheet = "/Modules/CAnticheat/UI/CAnticheat.scss";
	const long EpochTicks = 621355968000000000L;

	/// <summary>Item <paramref name="index"/> of an answered page as JSON, or null.</summary>
	public static JsonObject Item( SuperuserMenuPage page, int index )
	{
		if ( page is null || page.State != "ok" || index < 0 || index >= page.Items.Count ) return null;
		return page.Items[index] as JsonObject;
	}

	public static string Text( JsonObject json, string name )
	{
		var node = json is null ? null : json[name] as JsonValue;
		if ( node is null ) return "";
		try
		{
			return node.GetValue<string>();
		}
		catch ( Exception )
		{
			return node.ToJsonString();
		}
	}

	public static double Number( JsonObject json, string name )
	{
		var node = json is null ? null : json[name] as JsonValue;
		if ( node is null ) return 0;
		try
		{
			return node.GetValue<double>();
		}
		catch ( Exception )
		{
			return 0;
		}
	}

	public static bool Flag( JsonObject json, string name )
	{
		var node = json is null ? null : json[name] as JsonValue;
		if ( node is null ) return false;
		try
		{
			return node.GetValue<bool>();
		}
		catch ( Exception )
		{
			return false;
		}
	}

	/// <summary>"just now", "4 min ago", "3 h ago", "2 d ago"; "never" for 0.</summary>
	public static string Ago( long unix )
	{
		if ( unix <= 0 ) return SuperuserLocale.Text( "never" );
		var seconds = Now() - unix;
		if ( seconds < 60 ) return SuperuserLocale.Text( "just now" );
		if ( seconds < 3600 ) return SuperuserLocale.Format( "{0} min ago", (seconds / 60).ToString(), null, null );
		if ( seconds < 86400 ) return SuperuserLocale.Format( "{0} h ago", (seconds / 3600).ToString(), null, null );
		return SuperuserLocale.Format( "{0} d ago", (seconds / 86400).ToString(), null, null );
	}

	/// <summary>2026-12-06 14:03:12 UTC.</summary>
	public static string Exact( long unix )
	{
		if ( unix <= 0 ) return "";
		var time = new DateTime( EpochTicks + unix * 10000000L, DateTimeKind.Utc );
		return $"{time.Year:0000}-{time.Month:00}-{time.Day:00} {time.Hour:00}:{time.Minute:00}:{time.Second:00} UTC";
	}

	public static long Now() => (DateTime.UtcNow.Ticks - EpochTicks) / 10000000L;

	/// <summary>A check's action for people: its own, or "Default (Log only)".</summary>
	public static string Action( string own, string fallback )
	{
		if ( own == "" || own == "default" ) return SuperuserLocale.Format( "Default ({0})", SuperuserLocale.Text( CAnticheatActions.Title( fallback ) ), null, null );
		return SuperuserLocale.Text( CAnticheatActions.Title( own ) );
	}

	/// <summary>"Lenient", "Standard", "Strict", "Off"; "Custom" for "".</summary>
	public static string Preset( string preset )
	{
		if ( preset == "lenient" ) return SuperuserLocale.Text( "Lenient" );
		if ( preset == "standard" ) return SuperuserLocale.Text( "Standard" );
		if ( preset == "strict" ) return SuperuserLocale.Text( "Strict" );
		if ( preset == "off" ) return SuperuserLocale.Text( "Off" );
		return SuperuserLocale.Text( "Custom" );
	}

	/// <summary>The tone of an outcome: enforced red, dry run amber, a log entry muted.</summary>
	public static string Tone( string action, bool dryRun )
	{
		if ( action == CAnticheatActions.Log ) return "muted";
		return dryRun ? "warn" : "error";
	}

	/// <summary>What a flag did, in words: "kicked", "would ban (dry run)", "logged", or "kick failed" when it didn't happen.</summary>
	public static string Outcome( string action, bool dryRun, string failed )
	{
		if ( (failed ?? "") != "" ) return action + " failed";
		return new CAnticheatDecision( action, "", dryRun ).Outcome();
	}

	/// <summary>"4.5 strikes after this flag".</summary>
	public static string Strikes( JsonObject flag ) => CAnticheatModule.Strikes( Number( flag, "strikes" ) ) + " strikes after this flag";

	/// <summary>The menu's setting with this key, or null (the host didn't send it).</summary>
	public static SuperuserMenuSetting Setting( SuperuserMenuData data, string key )
	{
		var settings = data.Settings();
		for ( int i = 0; i < settings.Count; i++ )
			if ( settings[i].Key == key ) return settings[i];
		return null;
	}

	/// <summary>A setting's value as the menu knows it ("" when it doesn't).</summary>
	public static string Value( SuperuserMenuData data, string key )
	{
		var setting = Setting( data, key );
		return setting is null ? "" : setting.Value ?? "";
	}
}

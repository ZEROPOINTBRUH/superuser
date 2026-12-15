/// <summary>
/// Persists this admin's chosen menu language in <c>superuser/ui.json</c> under <c>menu/language</c> ("" follows the
/// server default). Mirrors <see cref="SuperuserMenuKey"/>: applied and flushed at once when changed.
/// </summary>
public static class SuperuserLocaleMemory
{
	public const string MemoryKey = "menu/language";

	/// <summary>The language code kept on this machine, or "" when following the server default.</summary>
	public static string Saved() => SuperuserLocale.Normalize( SuperuserUiMemory.Get( MemoryKey, "" ) );

	/// <summary>Loads the saved language override into <see cref="SuperuserLocale"/> and returns the active code.</summary>
	public static string Load()
	{
		SuperuserLocale.SetOverride( Saved() );
		return SuperuserLocale.Code();
	}

	/// <summary>
	/// Applies and saves <paramref name="input"/> ("", "default" or "auto" clears the override). Returns "" on success,
	/// else a plain-word error message.
	/// </summary>
	public static string Set( string input )
	{
		var raw = (input ?? "").Trim();
		if ( !SuperuserLocale.SetOverride( raw ) )
			return "Unknown language '" + raw + "'. Supported: en, ru, pt-br, zh-cn, de, fr, ja, ko, or default.";
		SuperuserUiMemory.Set( MemoryKey, SuperuserLocale.OverrideCode() );
		SuperuserUiMemory.Flush( true );
		return "";
	}
}

/// <summary>
/// Localization core catalog and bundled language packs: code normalization, English fast path, override vs server
/// default precedence, version increments, lazy pack loading, placeholder formatting, and full parity across all 7
/// translated packs.
/// </summary>
public static class SuperuserLocalizationTests
{
	const int MinimumKeys = 220;
	const int MaximumPacks = 16;

	public static List<string> Run()
	{
		var failures = new List<string>();
		ResetState();
		CheckNormalization( failures );
		CheckPrecedenceAndVersions( failures );
		CheckLazyLoadingAndFormat( failures );
		CheckAllPacks( failures );
		CheckEnabledGate( failures );
		ResetState();
		return failures;
	}

	static void ResetState()
	{
		SuperuserLocale.SetEnabled( true );
		SuperuserLocale.SetOverride( "" );
		SuperuserLocale.SetServerDefault( SuperuserLocale.DefaultCode );
	}
	static void CheckNormalization( List<string> failures )
	{
		var codes = SuperuserLocale.Codes();
		Check( failures, "8 canonical codes in exact order", string.Join( ",", codes ) == "en,ru,pt-br,zh-cn,de,fr,ja,ko" );
		Check( failures, "native names match all 8 languages",
			SuperuserLocale.NativeName( "en" ) == "English"
			&& SuperuserLocale.NativeName( "ru" ) == "Русский"
			&& SuperuserLocale.NativeName( "pt-br" ) == "Português (Brasil)"
			&& SuperuserLocale.NativeName( "zh-cn" ) == "简体中文"
			&& SuperuserLocale.NativeName( "de" ) == "Deutsch"
			&& SuperuserLocale.NativeName( "fr" ) == "Français"
			&& SuperuserLocale.NativeName( "ja" ) == "日本語"
			&& SuperuserLocale.NativeName( "ko" ) == "한국어"
			&& SuperuserLocale.NativeName( "xx" ) == "" );
		Check( failures, "canonical codes, case and underscore variants normalize",
			SuperuserLocale.Normalize( "EN" ) == "en"
			&& SuperuserLocale.Normalize( "  ru_RU " ) == "ru"
			&& SuperuserLocale.Normalize( "pt_BR" ) == "pt-br"
			&& SuperuserLocale.Normalize( "ZH_CN" ) == "zh-cn"
			&& SuperuserLocale.Normalize( "De" ) == "de"
			&& SuperuserLocale.Normalize( "FR-fr" ) == "fr"
			&& SuperuserLocale.Normalize( "ja_JP" ) == "ja"
			&& SuperuserLocale.Normalize( "KO_kr" ) == "ko" );
		Check( failures, "short aliases and English/native names normalize",
			SuperuserLocale.Normalize( "pt" ) == "pt-br"
			&& SuperuserLocale.Normalize( "zh" ) == "zh-cn"
			&& SuperuserLocale.Normalize( "jp" ) == "ja"
			&& SuperuserLocale.Normalize( "kr" ) == "ko"
			&& SuperuserLocale.Normalize( "Russian" ) == "ru"
			&& SuperuserLocale.Normalize( "Portuguese" ) == "pt-br"
			&& SuperuserLocale.Normalize( "Chinese" ) == "zh-cn"
			&& SuperuserLocale.Normalize( "German" ) == "de"
			&& SuperuserLocale.Normalize( "French" ) == "fr"
			&& SuperuserLocale.Normalize( "Japanese" ) == "ja"
			&& SuperuserLocale.Normalize( "Korean" ) == "ko"
			&& SuperuserLocale.Normalize( "English" ) == "en"
			&& SuperuserLocale.Normalize( "Русский" ) == "ru"
			&& SuperuserLocale.Normalize( "Português (Brasil)" ) == "pt-br"
			&& SuperuserLocale.Normalize( "简体中文" ) == "zh-cn"
			&& SuperuserLocale.Normalize( "Français" ) == "fr"
			&& SuperuserLocale.Normalize( "日本語" ) == "ja"
			&& SuperuserLocale.Normalize( "한국어" ) == "ko" );
		Check( failures, "invalid inputs return empty string",
			SuperuserLocale.Normalize( null ) == ""
			&& SuperuserLocale.Normalize( "" ) == ""
			&& SuperuserLocale.Normalize( "   " ) == ""
			&& SuperuserLocale.Normalize( "es" ) == ""
			&& SuperuserLocale.Normalize( "klingon" ) == "" );
		Check( failures, "short codes and CJK detection work",
			SuperuserLocale.ShortCode( "en" ) == "EN"
			&& SuperuserLocale.ShortCode( "pt-br" ) == "PT"
			&& SuperuserLocale.ShortCode( "zh-cn" ) == "ZH"
			&& SuperuserLocale.ShortCode( "ja" ) == "JA"
			&& SuperuserLocale.IsCjkLanguage( "zh-cn" )
			&& SuperuserLocale.IsCjkLanguage( "ja" )
			&& SuperuserLocale.IsCjkLanguage( "ko" )
			&& !SuperuserLocale.IsCjkLanguage( "en" )
			&& !SuperuserLocale.IsCjkLanguage( "ru" )
			&& SuperuserLocale.HasCjkCharacters( "简体中文" )
			&& SuperuserLocale.HasCjkCharacters( "日本語" )
			&& SuperuserLocale.HasCjkCharacters( "한국어" )
			&& !SuperuserLocale.HasCjkCharacters( "English / Русский" ) );
	}

	static void CheckPrecedenceAndVersions( List<string> failures )
	{
		var v0 = SuperuserLocale.Version();
		Check( failures, "starts at English default", SuperuserLocale.Code() == "en" && SuperuserLocale.OverrideCode() == "" && SuperuserLocale.ServerDefault() == "en" );
		Check( failures, "English fast path returns input unchanged", SuperuserLocale.Text( "Players" ) == "Players" && SuperuserLocale.Text( "" ) == "" && SuperuserLocale.Text( null ) == "" );

		Check( failures, "SetServerDefault applies and bumps version", SuperuserLocale.SetServerDefault( "de" ) && SuperuserLocale.Code() == "de" && SuperuserLocale.Version() == v0 + 1 );
		Check( failures, "unchanged SetServerDefault does not bump version", SuperuserLocale.SetServerDefault( "DE" ) && SuperuserLocale.Version() == v0 + 1 );
		Check( failures, "SetOverride wins over server default", SuperuserLocale.SetOverride( "ja" ) && SuperuserLocale.Code() == "ja" && SuperuserLocale.OverrideCode() == "ja" && SuperuserLocale.ServerDefault() == "de" && SuperuserLocale.Version() == v0 + 2 );
		Check( failures, "changing server default keeps client override", SuperuserLocale.SetServerDefault( "fr" ) && SuperuserLocale.Code() == "ja" && SuperuserLocale.ServerDefault() == "fr" && SuperuserLocale.Version() == v0 + 3 );
		Check( failures, "default keyword clears override back to server default", SuperuserLocale.SetOverride( "default" ) && SuperuserLocale.Code() == "fr" && SuperuserLocale.OverrideCode() == "" && SuperuserLocale.Version() == v0 + 4 );
		Check( failures, "auto keyword is idempotent when already cleared", SuperuserLocale.SetOverride( "auto" ) && SuperuserLocale.Code() == "fr" && SuperuserLocale.Version() == v0 + 4 );
		Check( failures, "invalid override and server default are refused without version change",
			!SuperuserLocale.SetOverride( "xx" ) && !SuperuserLocale.SetServerDefault( "xx" ) && SuperuserLocale.Code() == "fr" && SuperuserLocale.Version() == v0 + 4 );
	}

	static void CheckLazyLoadingAndFormat( List<string> failures )
	{
		ResetState();
		var loads = new int[1];
		System.Action<Dictionary<string, string>> spy = d =>
		{
			loads[0] = loads[0] + 1;
			d["Players"] = "SpyPlayers";
			d["Hello {0}"] = "Hi {0}!";
			d["{0} -> {1}"] = "[{1}] from [{0}]";
			d["{0}/{1}/{2}"] = "{2}-{1}-{0}";
		};
		SuperuserLocale.Register( "ru", spy );
		Check( failures, "registering a pack does not eagerly invoke its loader", loads[0] == 0 );
		Check( failures, "English lookup does not trigger non-English loader", SuperuserLocale.Text( "Players" ) == "Players" && loads[0] == 0 );
		SuperuserLocale.SetOverride( "ru" );
		Check( failures, "first lookup loads active pack once", SuperuserLocale.Text( "Players" ) == "SpyPlayers" && loads[0] == 1 );
		Check( failures, "subsequent lookups reuse cache and fall back on unknown keys",
			SuperuserLocale.Text( "Players" ) == "SpyPlayers" && SuperuserLocale.Text( "Untranslated key" ) == "Untranslated key" && loads[0] == 1 );
		Check( failures, "Format supports 1, 2 and 3 placeholders without double substitution",
			SuperuserLocale.Format( "Hello {0}", "Ada" ) == "Hi Ada!"
			&& SuperuserLocale.Format( "{0} -> {1}", "{1}", "Bob" ) == "[Bob] from [{1}]"
			&& SuperuserLocale.Format( "{0}/{1}/{2}", "A", "B", "C" ) == "C-B-A" );
		// Restore real Russian pack before verifying all 7 bundled packs
		System.Action<Dictionary<string, string>> realRu = d => { SuperuserLocaleRu.Fill( d ); };
		SuperuserLocale.Register( "ru", realRu );
		SuperuserLocalizationPacks.RegisterAll();
	}

	static void CheckAllPacks( List<string> failures )
	{
		SuperuserLocalizationPacks.RegisterAll();
		var baseline = SuperuserLocale.Entries( "ru" );
		Check( failures, "Russian baseline pack has at least " + MinimumKeys + " keys", baseline.Count >= MinimumKeys );
		Check( failures, "English Entries returns empty", SuperuserLocale.Entries( "en" ).Count == 0 );

		var codes = SuperuserLocale.Codes();
		for ( int i = 0; i < codes.Count && i < MaximumPacks; i++ )
		{
			var code = codes[i];
			if ( code == SuperuserLocale.DefaultCode ) continue;
			VerifyPack( failures, code, baseline );
		}

		SuperuserLocale.SetOverride( "ja" );
		Check( failures, "Japanese translation works through Text and Format",
			SuperuserLocale.Text( "Players" ) == "プレイヤー"
			&& SuperuserLocale.Format( "Open reports ({0})", "3" ) == "未対応の通報 (3)" );
	}

	static void CheckEnabledGate( List<string> failures )
	{
		ResetState();
		SuperuserLocalizationPacks.RegisterAll();
		SuperuserLocale.SetOverride( "ja" );
		Check( failures, "enabled gate starts enabled with chosen language", SuperuserLocale.IsEnabled() && SuperuserLocale.Code() == "ja" && SuperuserLocale.Text( "Players" ) == "プレイヤー" );
		var v0 = SuperuserLocale.Version();
		SuperuserLocale.SetEnabled( false );
		Check( failures, "SetEnabled(false) falls back to English and bumps Version",
			!SuperuserLocale.IsEnabled() && SuperuserLocale.Code() == SuperuserLocale.DefaultCode
			&& SuperuserLocale.Text( "Players" ) == "Players" && SuperuserLocale.Text( null ) == ""
			&& SuperuserLocale.Version() == v0 + 1 );
		SuperuserLocale.SetEnabled( false );
		Check( failures, "redundant SetEnabled(false) does not bump Version", SuperuserLocale.Version() == v0 + 1 );
		SuperuserLocale.SetEnabled( true );
		Check( failures, "SetEnabled(true) restores chosen language and bumps Version",
			SuperuserLocale.IsEnabled() && SuperuserLocale.Code() == "ja" && SuperuserLocale.Text( "Players" ) == "プレイヤー"
			&& SuperuserLocale.Version() == v0 + 2 );
		SuperuserLocale.SetEnabled( true );
		Check( failures, "redundant SetEnabled(true) does not bump Version", SuperuserLocale.Version() == v0 + 2 );
		ResetState();
	}
	static void VerifyPack( List<string> failures, string code, Dictionary<string, string> baseline )
	{
		var entries = SuperuserLocale.Entries( code );
		Check( failures, code + ": non-empty and matches baseline key count", entries.Count == baseline.Count && entries.Count >= MinimumKeys );
		var checkedCount = 0;
		foreach ( var key in baseline.Keys )
		{
			if ( checkedCount >= SuperuserLocale.MaximumEntries ) break;
			checkedCount++;
			if ( !entries.ContainsKey( key ) )
			{
				failures.Add( "Localization: " + code + " is missing key '" + key + "'" );
				continue;
			}
			var value = entries[key];
			if ( string.IsNullOrWhiteSpace( value ) )
			{
				failures.Add( "Localization: " + code + " has blank value for '" + key + "'" );
				continue;
			}
			CheckPlaceholders( failures, code, key, value );
		}
		CheckExtraKeys( failures, code, entries, baseline );
	}

	static void CheckExtraKeys( List<string> failures, string code, Dictionary<string, string> entries, Dictionary<string, string> baseline )
	{
		var count = 0;
		foreach ( var key in entries.Keys )
		{
			if ( count >= SuperuserLocale.MaximumEntries ) break;
			count++;
			if ( !baseline.ContainsKey( key ) ) failures.Add( "Localization: " + code + " has extra key '" + key + "'" );
		}
	}

	static void CheckPlaceholders( List<string> failures, string code, string english, string translated )
	{
		var tokens = new string[] { "{0}", "{1}", "{2}" };
		for ( int i = 0; i < tokens.Length; i++ )
		{
			var token = tokens[i];
			if ( english.Contains( token ) != translated.Contains( token ) )
				failures.Add( "Localization: " + code + " placeholder " + token + " mismatch on '" + english + "'" );
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Localization: " + what );
	}
}

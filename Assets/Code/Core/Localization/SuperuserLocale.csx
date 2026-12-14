/// <summary>
/// Admin-menu localization catalog: 8 languages (English default plus 7 lazily-loaded packs). When the active language
/// is English (<see cref="DefaultCode"/>), <see cref="Text"/> returns the input immediately with zero dictionary lookups
/// and zero allocations. Non-English packs are populated on first use from registered loaders and cached per language.
/// </summary>
public static class SuperuserLocale
{
	public const string DefaultCode = "en";
	public const int LanguageCount = 8;
	public const int MaximumEntries = 2048;
	const int MaximumFormatLength = 2048;
	const int MaximumInputLength = 64;

	// Breen forbids mutable static fields; keep mutable state inside static readonly holders
	// Slots: [0] = client override ("" = none), [1] = server default ("en"), [2] = cached active code
	static readonly string[] Slots = new string[3];
	// Counters: [0] = version bumped on language or active-pack change; Flags: [0] = enabled (true by default for tests)
	static readonly int[] Counters = new int[1];
	static readonly bool[] Flags = new bool[] { true };
	static readonly Dictionary<string, string>[] ActiveTable = new Dictionary<string, string>[1];
	static readonly Dictionary<string, System.Action<Dictionary<string, string>>> Loaders = new Dictionary<string, System.Action<Dictionary<string, string>>>();
	static readonly Dictionary<string, Dictionary<string, string>> Cache = new Dictionary<string, Dictionary<string, string>>();

	/// <summary>Canonical language codes in display order.</summary>
	public static List<string> Codes() => new List<string> { "en", "ru", "pt-br", "zh-cn", "de", "fr", "ja", "ko" };

	/// <summary>Native display name for a language code or alias, or "" when unknown.</summary>
	public static string NativeName( string code )
	{
		switch ( Normalize( code ) )
		{
			case "en": return "English";
			case "ru": return "Русский";
			case "pt-br": return "Português (Brasil)";
			case "zh-cn": return "简体中文";
			case "de": return "Deutsch";
			case "fr": return "Français";
			case "ja": return "日本語";
			case "ko": return "한국어";
		}
		return "";
	}

	/// <summary>Short uppercase badge code for a language (EN, RU, PT, ZH, DE, FR, JA, KO).</summary>
	public static string ShortCode( string code )
	{
		switch ( Normalize( code ) )
		{
			case "en": return "EN";
			case "ru": return "RU";
			case "pt-br": return "PT";
			case "zh-cn": return "ZH";
			case "de": return "DE";
			case "fr": return "FR";
			case "ja": return "JA";
			case "ko": return "KO";
		}
		return "EN";
	}

	/// <summary>Whether the active language requires the bundled CJK font for glyphs missing from Gothic A1 / Roboto Mono.</summary>
	public static bool NeedsCjkFont() => IsCjkLanguage( Code() );

	/// <summary>Whether <paramref name="code"/> requires the bundled CJK font.</summary>
	public static bool IsCjkLanguage( string code )
	{
		var normalized = Normalize( code );
		return normalized == "zh-cn" || normalized == "ja" || normalized == "ko";
	}
	/// <summary>Whether <paramref name="text"/> contains CJK, Kana or Hangul characters.</summary>
	public static bool HasCjkCharacters( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return false;
		var limit = Math.Min( text.Length, MaximumFormatLength );
		for ( int i = 0; i < limit; i++ )
			if ( text[i] >= '\u2E80' ) return true;
		return false;
	}
	/// <summary>Normalizes a code, alias, English name or native name to a canonical code, or "" when unknown.</summary>
	public static string Normalize( string input )
	{
		if ( string.IsNullOrWhiteSpace( input ) ) return "";
		var trimmed = input.Trim();
		if ( trimmed.Length > MaximumInputLength ) return "";
		var key = trimmed.ToLowerInvariant().Replace( '_', '-' );
		return MatchCode( key );
	}

	static string MatchCode( string key )
	{
		switch ( key )
		{
			case "en":
			case "en-us":
			case "en-gb":
			case "english":
				return "en";
			case "ru":
			case "ru-ru":
			case "russian":
			case "русский":
				return "ru";
			case "pt-br":
			case "pt":
			case "portuguese":
			case "brazilian":
			case "brazilian portuguese":
			case "português":
			case "portugues":
			case "português (brasil)":
			case "portugues (brasil)":
				return "pt-br";
			case "zh-cn":
			case "zh":
			case "zh-hans":
			case "cn":
			case "chinese":
			case "simplified chinese":
			case "中文":
			case "简体中文":
				return "zh-cn";
			case "de":
			case "de-de":
			case "german":
			case "deutsch":
				return "de";
			case "fr":
			case "fr-fr":
			case "french":
			case "français":
			case "francais":
				return "fr";
			case "ja":
			case "ja-jp":
			case "jp":
			case "japanese":
			case "日本語":
				return "ja";
			case "ko":
			case "ko-kr":
			case "kr":
			case "korean":
			case "한국어":
				return "ko";
		}
		return "";
	}

	/// <summary>Whether the localization module is enabled (true by default for engine-free tests).</summary>
	public static bool IsEnabled() => Flags[0];

	/// <summary>Enables or disables localization; disabling falls back to English and bumps <see cref="Version"/>.</summary>
	public static void SetEnabled( bool enabled )
	{
		if ( Flags[0] == enabled ) return;
		Flags[0] = enabled;
		Slots[2] = "";
		ActiveTable[0] = null;
		Counters[0] = Counters[0] + 1;
	}

	/// <summary>Active language code: English when disabled, else client override if set, else server default, else English.</summary>
	public static string Code()
	{
		if ( !Flags[0] ) return DefaultCode;
		var chosen = Slots[0];
		if ( !string.IsNullOrEmpty( chosen ) ) return chosen;
		var fallback = Slots[1];
		return string.IsNullOrEmpty( fallback ) ? DefaultCode : fallback;
	}

	/// <summary>Client's own language override, or "" when following the server default.</summary>
	public static string OverrideCode() => Slots[0] ?? "";

	/// <summary>Server default language code ("en" when unset).</summary>
	public static string ServerDefault() => string.IsNullOrEmpty( Slots[1] ) ? DefaultCode : Slots[1];

	/// <summary>Increments whenever the active language, enabled state or loaded pack changes.</summary>
	public static int Version() => Counters[0];
	public static bool SetOverride( string code )
	{
		var target = IsDefaultKeyword( code ) ? "" : Normalize( code );
		if ( target == "" && !IsDefaultKeyword( code ) ) return false;
		if ( target == OverrideCode() ) return true;
		Slots[0] = target;
		Slots[2] = "";
		ActiveTable[0] = null;
		Counters[0] = Counters[0] + 1;
		return true;
	}

	/// <summary>Sets the server default language ("", "default", "auto" resets to English). Returns false for an unknown code.</summary>
	public static bool SetServerDefault( string code )
	{
		var target = IsDefaultKeyword( code ) ? DefaultCode : Normalize( code );
		if ( target == "" ) return false;
		if ( target == ServerDefault() ) return true;
		Slots[1] = target;
		Slots[2] = "";
		ActiveTable[0] = null;
		Counters[0] = Counters[0] + 1;
		return true;
	}

	/// <summary>Registers a lazy loader for a non-English language pack; replaces any earlier loader for that code.</summary>
	public static void Register( string code, System.Action<Dictionary<string, string>> loader )
	{
		var normalized = Normalize( code );
		if ( normalized == "" || normalized == DefaultCode || loader is null ) return;
		Loaders[normalized] = loader;
		if ( Cache.ContainsKey( normalized ) ) Cache.Remove( normalized );
		if ( Slots[2] == normalized )
		{
			Slots[2] = "";
			ActiveTable[0] = null;
		}
		if ( Code() == normalized ) Counters[0] = Counters[0] + 1;
	}

	/// <summary>Translates an English UI string into the active language, or returns <paramref name="english"/> unchanged.</summary>
	public static string Text( string english )
	{
		if ( string.IsNullOrEmpty( english ) ) return english ?? "";
		if ( !Flags[0] ) return english;
		var code = Code();
		if ( code == DefaultCode ) return english;
		var table = TableFor( code );
		if ( table is not null && table.ContainsKey( english ) )
		{
			var translated = table[english];
			if ( !string.IsNullOrEmpty( translated ) ) return translated;
		}
		return english;
	}

	/// <summary>
	/// Translates <paramref name="english"/> and substitutes {0}, {1} and {2} in a single pass. Pass all four arguments
	/// (null for unused slots): Breen's compiled calls can throw an index error when optional arguments are left out.
	/// </summary>
	public static string Format( string english, string a, string b = null, string c = null )
	{
		var template = Text( english );
		if ( template == "" ) return "";
		var output = new StringBuilder();
		for ( int i = 0; i < template.Length && i < MaximumFormatLength; i++ )
		{
			if ( template[i] == '{' && i + 2 < template.Length && template[i + 2] == '}' )
			{
				var slot = template[i + 1];
				if ( slot == '0' )
				{
					output.Append( a ?? "" );
					i += 2;
					continue;
				}
				if ( slot == '1' && b is not null )
				{
					output.Append( b );
					i += 2;
					continue;
				}
				if ( slot == '2' && c is not null )
				{
					output.Append( c );
					i += 2;
					continue;
				}
			}
			output.Append( template[i] );
		}
		return output.ToString();
	}

	/// <summary>Returns a copy of all loaded entries for <paramref name="code"/> (empty for English or unknown codes).</summary>
	public static Dictionary<string, string> Entries( string code )
	{
		var copy = new Dictionary<string, string>();
		var normalized = Normalize( code );
		if ( normalized == "" || normalized == DefaultCode ) return copy;
		var table = TableFor( normalized );
		if ( table is null ) return copy;
		var count = 0;
		foreach ( var key in table.Keys )
		{
			if ( count >= MaximumEntries ) break;
			copy[key] = table[key];
			count++;
		}
		return copy;
	}

	static Dictionary<string, string> TableFor( string code )
	{
		if ( Slots[2] == code && ActiveTable[0] is not null ) return ActiveTable[0];
		Dictionary<string, string> table = null;
		if ( Cache.ContainsKey( code ) )
		{
			table = Cache[code];
		}
		else if ( Loaders.ContainsKey( code ) )
		{
			table = new Dictionary<string, string>();
			Loaders[code]( table );
			Cache[code] = table;
		}
		if ( table is not null && Code() == code )
		{
			Slots[2] = code;
			ActiveTable[0] = table;
		}
		return table;
	}

	static bool IsDefaultKeyword( string input )
	{
		if ( string.IsNullOrWhiteSpace( input ) ) return true;
		var key = input.Trim().ToLowerInvariant();
		return key == "default" || key == "auto";
	}
}

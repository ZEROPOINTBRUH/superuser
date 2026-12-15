/// <summary>
/// The key that opens the admin menu: Insert until the admin changes it (F1-F12 never reach scripts). Tap toggles the
/// menu, hold peeks (it closes on release). Kept per admin in <c>superuser/ui.json</c> as "menu/key" (the engine's
/// button name in lower case, "ins"), written at once when changed. Keys typed into a text field never reach it.
/// </summary>
public static class SuperuserMenuKey
{
	public const string Default = "ins";
	const string MemoryKey = "menu/key";
	const int MaximumKeys = 128;
	// Usable keyboard keys for /menu key <key> autocomplete (common 60%/65%/TKL keys first)
	const string KnownKeys = "home,end,pageup,pagedown,insert,delete,m,o,],[,\\,semicolon,"
		+ "pause,scrolllock,capslock,numlock,backspace,tab,enter,space,apostrophe,`,comma,.,/,-,=,<,"
		+ "up,down,left,right,"
		+ "a,b,c,d,e,f,g,h,i,j,k,l,n,p,q,r,s,t,u,v,w,x,y,z,"
		+ "0,1,2,3,4,5,6,7,8,9,"
		+ "kp_0,kp_1,kp_2,kp_3,kp_4,kp_5,kp_6,kp_7,kp_8,kp_9,kp_divide,kp_multiply,kp_minus,kp_plus,kp_enter,kp_del";

	/// <summary>The key's button name ("ins", "home").</summary>
	public static string Key()
	{
		var key = Normalize( SuperuserUiMemory.Get( MemoryKey, Default ) );
		return key == "" ? Default : key;
	}

	/// <summary>
	/// Makes <paramref name="button"/> the menu key, written at once; "" when it was taken, else why not (a key the game
	/// keeps, or the command bar's own key).
	/// </summary>
	public static string Set( string button )
	{
		var name = Normalize( button );
		if ( !Usable( name ) ) return Label( name ) + " can't open the menu: Escape, F1-F12, mouse buttons, Shift, Ctrl and Alt stay with the game.";
		if ( name == SuperuserCommandBarKey.Key() ) return Label( name ) + " already opens the command bar.";
		SuperuserUiMemory.Set( MemoryKey, name );
		SuperuserUiMemory.Flush( true );
		return "";
	}

	/// <summary>
	/// Whether the key can open the menu: not Escape, not a function key (the engine keeps F1-F12), not a mouse button,
	/// not a modifier (Shift would toggle the menu on every sprint, Ctrl clashes with Ctrl+K).
	/// </summary>
	public static bool Usable( string name )
	{
		if ( name == "" || name == "escape" || name.StartsWith( "mouse" ) || IsModifier( name ) ) return false;
		return !(name.Length >= 2 && name[0] == 'f' && char.IsDigit( name[1] ));
	}

	/// <summary>Known usable key names offered by <c>/menu key</c> autocomplete.</summary>
	public static List<string> CompletableKeys()
	{
		var parts = KnownKeys.Split( ',' );
		var list = new List<string>();
		for ( int i = 0; i < parts.Length && i < MaximumKeys; i++ )
			if ( parts[i] != "" ) list.Add( parts[i] );
		return list;
	}

	/// <summary>Whether <paramref name="button"/> normalizes to a known usable keyboard key.</summary>
	public static bool IsKnown( string button )
	{
		var name = Normalize( button );
		if ( !Usable( name ) ) return false;
		var parts = KnownKeys.Split( ',' );
		for ( int i = 0; i < parts.Length && i < MaximumKeys; i++ )
			if ( Normalize( parts[i] ) == name ) return true;
		return false;
	}

	static bool IsModifier( string name )
	{
		switch ( name )
		{
			case "shift":
			case "rshift":
			case "ctrl":
			case "rctrl":
			case "alt":
			case "ralt":
			case "lwin":
			case "rwin":
				return true;
		}
		return false;
	}

	/// <summary>
	/// A button name as kept: trimmed, lower case, and the keyboard's name for it. A panel's key event names some keys
	/// differently from <c>Input.Keyboard</c> ("insert" for "ins", "pageup" for "pgup", "slash" for "/"); a key kept
	/// under the panel's name would never open the menu.
	/// </summary>
	public static string Normalize( string button ) => button is null ? "" : Keyboard( button.Trim().ToLowerInvariant() );

	static string Keyboard( string name )
	{
		if ( name.StartsWith( "pad_" ) ) return name == "pad_decimal" ? "kp_del" : "kp_" + name.Substring( 4 );
		switch ( name )
		{
			case "insert": return "ins";
			case "delete": return "del";
			case "pageup": return "pgup";
			case "pagedown": return "pgdn";
			case "break": return "pause";
			case "lshift": return "shift";
			case "lalt": return "alt";
			case "lcontrol": return "ctrl";
			case "rcontrol": return "rctrl";
			case "up": return "uparrow";
			case "down": return "downarrow";
			case "left": return "leftarrow";
			case "right": return "rightarrow";
			case "less": return "<";
			case "lbracket": return "[";
			case "rbracket": return "]";
			case ";": return "semicolon";
			case "apostrophe": return "'";
			case "backquote": return "`";
			case "comma": return ",";
			case "period": return ".";
			case "slash": return "/";
			case "backslash": return "\\";
			case "minus": return "-";
			case "equal": return "=";
		}
		return name;
	}

	/// <summary>What the key is called on screen: "Insert", "Page Up", "G".</summary>
	public static string Label( string key )
	{
		var name = Normalize( key );
		if ( name == "" ) return "None";
		if ( name.Length == 1 ) return name.ToUpperInvariant();
		switch ( name )
		{
			case "ins": return "Insert";
			case "del": return "Delete";
			case "pgup": return "Page Up";
			case "pgdn": return "Page Down";
			case "scrolllock": return "Scroll Lock";
			case "capslock": return "Caps Lock";
			case "numlock": return "Num Lock";
			case "semicolon": return ";";
			case "uparrow": return "Up";
			case "downarrow": return "Down";
			case "leftarrow": return "Left";
			case "rightarrow": return "Right";
			case "rctrl": return "Right Ctrl";
			case "ralt": return "Right Alt";
			case "rshift": return "Right Shift";
		}
		if ( name.StartsWith( "kp_" ) ) return "Pad " + name.Substring( 3 ).ToUpperInvariant();
		return name.Substring( 0, 1 ).ToUpperInvariant() + name.Substring( 1 ).Replace( '_', ' ' );
	}
}

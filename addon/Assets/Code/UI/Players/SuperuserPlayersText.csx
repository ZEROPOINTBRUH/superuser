/// <summary>
/// The Players screen's words for times and lengths ("12 min ago", "in 2h 14m", "permanent"), the duration presets and
/// the action names, kept in one place so the table, the menu and the profile say things the same way.
/// </summary>
public static class SuperuserPlayersText
{
	const long TicksPerMinute = 600000000L;

	/// <summary>The length presets offered for bans and gags, shortest first ("perm": for good).</summary>
	public const string Presets = "30m,2h,1d,7d,perm";

	/// <summary>How long is left until <paramref name="ticks"/>: "in 2h 14m", "in 3d 4h", "permanent" for 0, "ended" once past.</summary>
	public static string Left( long ticks, long now )
	{
		if ( ticks <= 0 ) return "permanent";
		if ( ticks <= now ) return "ended";
		var minutes = (ticks - now + TicksPerMinute - 1) / TicksPerMinute;
		if ( minutes < 60 ) return "in " + minutes + "m";
		if ( minutes < 24 * 60 ) return "in " + minutes / 60 + "h " + minutes % 60 + "m";
		return "in " + minutes / (24 * 60) + "d " + minutes / 60 % 24 + "h";
	}

	/// <summary>A rank as shown beside a player: its prefix and title, and for a temporary one the time left ("Admin, 1h 20m left").</summary>
	public static string Rank( string prefix, string title, long endsTicks, long now )
	{
		var rank = prefix != "" ? prefix + " " + title : title;
		if ( endsTicks <= 0 ) return rank;
		var left = Left( endsTicks, now );
		return rank + ", " + (left.StartsWith( "in " ) ? left.Substring( 3 ) + " left" : left);
	}

	/// <summary>The hover words of a temporary rank: when it ends; "" for a rank held for good.</summary>
	public static string RankTip( long endsTicks )
		=> endsTicks <= 0 ? "" : "Temporary: ends " + Utc( endsTicks ) + ", then their earlier rank comes back.";

	/// <summary>A length of time in words: "45 min", "3 h 20 min", "12 h".</summary>
	public static string Span( long minutes )
	{
		if ( minutes < 60 ) return Math.Max( 0L, minutes ) + " min";
		var rest = minutes % 60;
		return minutes / 60 + " h" + (rest > 0 && minutes < 10 * 60 ? " " + rest + " min" : "");
	}

	/// <summary>The exact UTC time of <paramref name="ticks"/> (yyyy-MM-dd HH:mm UTC), for tooltips; "" for 0.</summary>
	public static string Utc( long ticks )
	{
		if ( ticks <= 0 ) return "";
		var time = new DateTime( ticks, DateTimeKind.Utc );
		return $"{time.Year:0000}-{time.Month:00}-{time.Day:00} {time.Hour:00}:{time.Minute:00} UTC";
	}

	/// <summary>A preset in words: "30 min", "2 hours", "1 day", "7 days", "Permanent".</summary>
	public static string PresetName( string preset )
	{
		switch ( preset )
		{
			case "30m": return SuperuserLocale.Text( "30 min" );
			case "2h": return SuperuserLocale.Text( "2 hours" );
			case "1d": return SuperuserLocale.Text( "1 day" );
			case "7d": return SuperuserLocale.Text( "7 days" );
			case "perm": return SuperuserLocale.Text( "Permanent" );
		}
		return preset ?? "";
	}

	/// <summary>A moderation record's kind as the table says it: "Ban", "Gag", "Warning", "Note", "Kick".</summary>
	public static string KindName( string kind )
	{
		switch ( kind )
		{
			case "ban": return SuperuserLocale.Text( "Ban" );
			case "gag": return SuperuserLocale.Text( "Gag" );
			case "warn": return SuperuserLocale.Text( "Warning" );
			case "note": return SuperuserLocale.Text( "Note" );
			case "kick": return SuperuserLocale.Text( "Kick" );
		}
		return kind ?? "";
	}

	/// <summary>The colour class of a record's kind (its words are coloured): red for ban and kick, amber for gag and warning, none for a note.</summary>
	public static string KindTone( string kind )
	{
		if ( kind == "ban" || kind == "kick" ) return "red";
		if ( kind == "gag" || kind == "warn" ) return "amber";
		return "";
	}

	/// <summary>What an action does, for its button's tooltip (before the /command line).</summary>
	public static string ActionHint( string action )
	{
		switch ( action )
		{
			case "kick": return "Disconnect this player now. They can join again.";
			case "gag": return "Stop their voice, and drop their public chat, for the length.";
			case "ungag": return "Let them speak again.";
			case "warn": return "Record a warning; they see it in chat. Warnings add up to the escalation rules.";
			case "ban": return "Ban this Steam ID for the length, or permanently. Works offline too.";
			case "banip": return "Ban this Steam ID and the network address they joined from (dedicated servers).";
			case "unban": return "Lift the active ban.";
			case "note": return "A private staff note in their history. They aren't told.";
			case "screenshot": return "See what their game shows now: their machine sends a screenshot of its own frame. The reason, if any, goes in the log.";
			case "screenshots": return "Open their kept screenshots in the viewer.";
			case "bring": return "Bring them to you.";
			case "goto": return "Go to them.";
			case "return": return "Put them back where they were before their last teleport.";
		}
		return "";
	}

	/// <summary>Whether <paramref name="action"/> moves someone at once (bring, goto, return): no reason, no form.</summary>
	public static bool IsTeleport( string action ) => action == "bring" || action == "goto" || action == "return";

	/// <summary>The line that undoes a teleport: Return puts back whoever moved ("" for Return itself).</summary>
	public static string TeleportUndo( string action, string steamId ) => action == "bring" ? "return " + steamId : action == "goto" ? "return" : "";

	/// <summary>An action's name on its button and menu row.</summary>
	public static string ActionName( string action )
	{
		switch ( action )
		{
			case "kick": return SuperuserLocale.Text( "Kick" );
			case "gag": return SuperuserLocale.Text( "Gag" );
			case "ungag": return SuperuserLocale.Text( "Ungag" );
			case "warn": return SuperuserLocale.Text( "Warn" );
			case "ban": return SuperuserLocale.Text( "Ban" );
			case "banip": return SuperuserLocale.Text( "IP ban" );
			case "unban": return SuperuserLocale.Text( "Unban" );
			case "note": return SuperuserLocale.Text( "Add note" );
			case "screenshot": return SuperuserLocale.Text( "Screenshot" );
			case "screenshots": return SuperuserLocale.Text( "Screenshots" );
			case "bring": return SuperuserLocale.Text( "Bring" );
			case "goto": return SuperuserLocale.Text( "Go to" );
			case "return": return SuperuserLocale.Text( "Return" );
		}
		return action ?? "";
	}

	/// <summary>An action's icon (Assets/ui/actions); ban is drawn red as destructive by the context menu.</summary>
	public static string ActionIcon( string action )
	{
		switch ( action )
		{
			case "kick": return "remove";
			case "gag": return "mic-off";
			case "ungag": return "restore";
			case "warn": return "warning";
			case "ban": return "ban";
			case "banip": return "globe";
			case "unban": return "unlock";
			case "screenshot": return "frame";
			case "screenshots": return "inbox";
			case "note": return "message";
			case "bring": return "download";
			case "goto": return "upload";
			case "return": return "undo";
		}
		return "";
	}

	/// <summary>Whether <paramref name="action"/> takes a length (ban, banip, gag).</summary>
	public static bool TakesLength( string action ) => action == "ban" || action == "banip" || action == "gag";

	/// <summary>
	/// The command line for <paramref name="action"/> on <paramref name="steamId"/>: "ban 7656… 7d reason". The target is
	/// always the exact Steam ID (names can be ambiguous); a length only for ban and gag; the reason last.
	/// </summary>
	public static string Command( string action, string steamId, string length, string reason )
	{
		var line = action + " " + steamId;
		if ( IsTeleport( action ) ) return line;
		if ( TakesLength( action ) ) line += " " + (string.IsNullOrEmpty( length ) ? "perm" : length);
		var why = action == "screenshots" ? "" : (reason ?? "").Trim();
		return why == "" ? line : line + " " + why;
	}

	/// <summary>Time left until <paramref name="ticks"/> in words: "23 min left", "4 h 10 min left", "3 d 4 h left".</summary>
	public static string LeftWords( long ticks, long now )
	{
		var minutes = Math.Max( 1L, (ticks - now + TicksPerMinute - 1) / TicksPerMinute );
		if ( minutes < 60 ) return minutes + " min left";
		if ( minutes < 24 * 60 ) return minutes / 60 + " h " + minutes % 60 + " min left";
		return minutes / (24 * 60) + " d " + minutes / 60 % 24 + " h left";
	}

	/// <summary>
	/// A player's states as icons for a state cell (<c>SuperuserTableIconCell</c>): into[0] the icon names, into[1]
	/// their tones, into[2] their hover words ('\n' between): banned (red), gagged (amber), flagged (amber), offline (muted).
	/// </summary>
	public static void States( List<string> into, SuperuserMenuPlayer player, bool offline, long now )
	{
		var names = "";
		var tones = "";
		var tips = "";
		if ( player.Banned )
		{
			names = "ban";
			tones = "error";
			tips = (player.BanEndsTicks > 0 ? "Banned: " + LeftWords( player.BanEndsTicks, now ) : "Banned permanently") + By( player.BanBy );
		}
		if ( player.Gagged )
		{
			names += (names == "" ? "" : " ") + "mic-off";
			tones += (tones == "" ? "" : " ") + "warn";
			tips += (tips == "" ? "" : "\n") + (player.GagEndsTicks > 0 ? "Gagged: " + LeftWords( player.GagEndsTicks, now ) : "Gagged until lifted") + By( player.GagBy );
		}
		if ( player.Flag != "" )
		{
			names += (names == "" ? "" : " ") + "flag";
			tones += (tones == "" ? "" : " ") + "warn";
			tips += (tips == "" ? "" : "\n") + "Flagged: " + player.Flag;
		}
		if ( offline )
		{
			names += (names == "" ? "" : " ") + "wifi-off";
			tones += (tones == "" ? "" : " ") + "muted";
			tips += (tips == "" ? "" : "\n") + "Offline" + (player.LeftTicks > 0 ? ": left " + SuperuserMenuTime.Ago( player.LeftTicks ) : "");
		}
		into.Clear();
		into.Add( names );
		into.Add( tones );
		into.Add( tips );
	}

	static string By( string who ) => (who ?? "") == "" ? "" : ", by " + who;
}

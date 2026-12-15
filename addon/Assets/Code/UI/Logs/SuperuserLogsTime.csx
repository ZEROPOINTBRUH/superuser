/// <summary>
/// Times as the Bans and Logs sections write them, in UTC (as the host stores them): a clock for a log line, the exact
/// moment for tooltips, and the time left on a restriction. Plain functions; strings are made only when asked.
/// </summary>
public static class SuperuserLogsTime
{
	const long TicksPerSecond = 10000000L;
	const long TicksPerDay = 864000000000L;

	/// <summary>A log line's time: "14:02:11" today (UTC), else "4 Dec 14:02".</summary>
	public static string Clock( long ticks, long nowTicks )
	{
		if ( ticks <= 0 ) return "";
		var at = new System.DateTime( ticks, System.DateTimeKind.Utc );
		if ( ticks / TicksPerDay == nowTicks / TicksPerDay ) return $"{at.Hour:00}:{at.Minute:00}:{at.Second:00}";
		return at.Day + " " + Month( at.Month ) + $" {at.Hour:00}:{at.Minute:00}";
	}

	/// <summary>The exact moment: "2026-12-05 14:02:11 UTC"; "" when unknown.</summary>
	public static string Exact( long ticks )
	{
		if ( ticks <= 0 ) return "";
		var at = new System.DateTime( ticks, System.DateTimeKind.Utc );
		return $"{at.Year}-{at.Month:00}-{at.Day:00} {at.Hour:00}:{at.Minute:00}:{at.Second:00} UTC";
	}

	/// <summary>Seconds from <paramref name="nowTicks"/> to <paramref name="ticks"/> (0 once passed).</summary>
	public static long SecondsUntil( long ticks, long nowTicks ) => Math.Max( 0L, (ticks - nowTicks) / TicksPerSecond );

	/// <summary>
	/// What <see cref="Left"/> shows for <paramref name="seconds"/> changes only when this does: seconds under a minute,
	/// minutes under a day, hours after. Lets a live column rebuild its text only when it would read differently.
	/// </summary>
	public static long LeftStep( long seconds )
	{
		if ( seconds < 60 ) return seconds;
		if ( seconds < 86400 ) return seconds / 60 * 60;
		return seconds / 3600 * 3600;
	}

	/// <summary>Time left: "45 s", "14 min", "2 h 14 min", "3 d 4 h".</summary>
	public static string Left( long seconds )
	{
		if ( seconds < 60 ) return seconds + " s";
		if ( seconds < 3600 ) return (seconds / 60) + " min";
		if ( seconds < 86400 ) return (seconds / 3600) + " h " + (seconds % 3600 / 60) + " min";
		return (seconds / 86400) + " d " + (seconds % 86400 / 3600) + " h";
	}

	/// <summary>A length the duration parser reads back, rounded up to whole minutes ("90m"), for re-issuing what is left.</summary>
	public static string Length( long seconds ) => Math.Max( 1L, (seconds + 59) / 60 ) + "m";

	/// <summary>A size: "812 B", "14 KB", "2.3 MB".</summary>
	public static string Size( long bytes )
	{
		if ( bytes < 1024 ) return bytes + " B";
		if ( bytes < 1024 * 1024 ) return (bytes / 1024) + " KB";
		var tenths = bytes * 10 / (1024 * 1024);
		return (tenths / 10) + "." + (tenths % 10) + " MB";
	}

	static string Month( int month )
	{
		switch ( month )
		{
			case 1: return "Jan";
			case 2: return "Feb";
			case 3: return "Mar";
			case 4: return "Apr";
			case 5: return "May";
			case 6: return "Jun";
			case 7: return "Jul";
			case 8: return "Aug";
			case 9: return "Sep";
			case 10: return "Oct";
			case 11: return "Nov";
		}
		return "Dec";
	}
}

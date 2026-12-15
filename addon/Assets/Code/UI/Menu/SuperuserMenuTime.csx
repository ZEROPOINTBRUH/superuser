/// <summary>Times as the menu words them: "just now", "6 min ago", "2 h 34 min".</summary>
public static class SuperuserMenuTime
{
	const long TicksPerSecond = 10000000L;

	/// <summary>How long ago <paramref name="ticks"/> (UTC) was: "just now", "6 min ago", "3 h ago", "2 d ago".</summary>
	public static string Ago( long ticks )
	{
		if ( ticks <= 0 ) return "";
		var seconds = (System.DateTime.UtcNow.Ticks - ticks) / TicksPerSecond;
		if ( seconds < 60 ) return "just now";
		if ( seconds < 3600 ) return (seconds / 60) + " min ago";
		if ( seconds < 86400 ) return (seconds / 3600) + " h ago";
		return (seconds / 86400) + " d ago";
	}

	/// <summary>How long since <paramref name="ticks"/> (UTC): "45 s", "12 min", "2 h 34 min", "3 d 4 h"; "" when unknown.</summary>
	public static string Since( long ticks )
	{
		if ( ticks <= 0 ) return "";
		var seconds = Math.Max( 0L, (System.DateTime.UtcNow.Ticks - ticks) / TicksPerSecond );
		if ( seconds < 60 ) return seconds + " s";
		if ( seconds < 3600 ) return (seconds / 60) + " min";
		if ( seconds < 86400 ) return (seconds / 3600) + " h " + (seconds % 3600 / 60) + " min";
		return (seconds / 86400) + " d " + (seconds % 86400 / 3600) + " h";
	}
}

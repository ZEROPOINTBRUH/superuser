/// <summary>
/// Playtime in words: <see cref="Long"/> for answers and lists ("45m", "3h 12m", "2d 4h"), <see cref="Short"/> for a
/// scoreboard cell ("45m", "3.5h", "212h").
/// </summary>
public static class SuperuserSTimeText
{
	public static string Long( long seconds )
	{
		var minutes = Math.Max( 0L, seconds ) / 60L;
		if ( minutes < 60L ) return minutes + "m";
		var hours = minutes / 60L;
		if ( hours < 24L ) return hours + "h " + (minutes % 60L) + "m";
		return (hours / 24L) + "d " + (hours % 24L) + "h";
	}

	public static string Short( long minutes )
	{
		var whole = Math.Max( 0L, minutes );
		if ( whole < 60L ) return whole + "m";
		if ( whole >= 600L ) return (whole / 60L) + "h";
		var tenths = whole / 6L;
		return (tenths / 10L) + "." + (tenths % 10L) + "h";
	}
}

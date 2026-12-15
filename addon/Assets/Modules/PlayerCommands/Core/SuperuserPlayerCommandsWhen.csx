/// <summary>
/// When a scheduled action runs, as an admin types it: a length of time from now (10m, 2h) or a time of day in UTC
/// (21:40, the next time the clock shows it). At most a week ahead.
/// </summary>
public static class SuperuserPlayerCommandsWhen
{
	public const long MaximumAhead = SuperuserDuration.Week;

	/// <summary>Seconds from <c>nowUtc</c> (Unix seconds) until then; -1 when the text is neither form or too far ahead.</summary>
	public static long SecondsFrom( string text, long nowUtc )
	{
		if ( string.IsNullOrEmpty( text ) || text.Length > 19 || nowUtc < 0 ) return -1;
		var colon = text.IndexOf( ':' );
		if ( colon < 0 )
		{
			var duration = SuperuserDuration.Parse( text );
			if ( duration is null || duration.IsPermanent || duration.Seconds > MaximumAhead ) return -1;
			return duration.Seconds;
		}

		if ( colon == 0 || colon > 2 || text.Length - colon != 3 ) return -1;
		var hours = Number( text.Substring( 0, colon ) );
		var minutes = Number( text.Substring( colon + 1 ) );
		if ( hours < 0 || hours > 23 || minutes < 0 || minutes > 59 ) return -1;
		long ahead = hours * SuperuserDuration.Hour + minutes * SuperuserDuration.Minute - nowUtc % SuperuserDuration.Day;
		return ahead <= 0 ? ahead + SuperuserDuration.Day : ahead;
	}

	/// <summary>A length for people: 45 s, 5 min, 2 h 10 min.</summary>
	public static string Text( long seconds )
	{
		if ( seconds < SuperuserDuration.Minute ) return Math.Max( seconds, 0 ) + " s";
		var minutes = (seconds + 30) / SuperuserDuration.Minute;
		if ( minutes < 60 ) return minutes + " min";
		return minutes % 60 == 0 ? minutes / 60 + " h" : minutes / 60 + " h " + minutes % 60 + " min";
	}

	static int Number( string digits )
	{
		if ( !SuperuserSteamId.IsDigits( digits ) ) return -1;
		var value = 0;
		foreach ( var character in digits ) value = value * 10 + (character - '0');
		return value;
	}
}

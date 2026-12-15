/// <summary>A positive length of time in seconds, or permanent. Zero is never a synonym for permanent.</summary>
public sealed class SuperuserDuration
{
	public const long Minute = 60;
	public const long Hour = 3600;
	public const long Day = 86400;
	public const long Week = 604800;

	/// <summary>Length in seconds; 0 when permanent.</summary>
	public long Seconds { get; private set; }

	public bool IsPermanent { get; private set; }

	SuperuserDuration( long seconds, bool permanent )
	{
		Seconds = seconds;
		IsPermanent = permanent;
	}

	public static SuperuserDuration Permanent() => new SuperuserDuration( 0, true );

	/// <summary>A finite duration; seconds must be positive.</summary>
	public static SuperuserDuration OfSeconds( long seconds )
	{
		if ( seconds <= 0 ) throw new Exception( "A duration must be positive." );
		return new SuperuserDuration( seconds, false );
	}

	/// <summary>The shortest form <see cref="Parse"/> reads back: 7d, 90m, 2w, perm.</summary>
	public string Text()
	{
		if ( IsPermanent ) return "perm";
		if ( Seconds % Week == 0 ) return Seconds / Week + "w";
		if ( Seconds % Day == 0 ) return Seconds / Day + "d";
		if ( Seconds % Hour == 0 ) return Seconds / Hour + "h";
		if ( Seconds % Minute == 0 ) return Seconds / Minute + "m";
		return Seconds + "s";
	}

	/// <summary>A length for people, its two largest units: "45s", "12m", "1h 20m", "3d 4h", "2w 1d" (≤ 0 is "0s").</summary>
	public static string Span( long seconds )
	{
		if ( seconds <= 0 ) return "0s";
		if ( seconds < Minute ) return seconds + "s";
		if ( seconds < Hour ) return seconds / Minute + "m";
		if ( seconds < Day ) return Pair( seconds / Hour, "h", seconds % Hour / Minute, "m" );
		if ( seconds < Week ) return Pair( seconds / Day, "d", seconds % Day / Hour, "h" );
		return Pair( seconds / Week, "w", seconds % Week / Day, "d" );
	}

	static string Pair( long major, string majorUnit, long minor, string minorUnit ) => minor == 0 ? major + majorUnit : $"{major}{majorUnit} {minor}{minorUnit}";

	/// <summary>True when this is at most <c>limit</c>; permanent exceeds every finite limit.</summary>
	public bool IsWithin( SuperuserDuration limit )
	{
		if ( limit.IsPermanent ) return true;
		return !IsPermanent && Seconds <= limit.Seconds;
	}

	/// <summary>
	/// Reads a positive whole number followed by s, m, h, d or w (30m, 2h, 7d), or perm / permanent.
	/// Returns null for anything else, including 0, leading zeros and lengths that don't fit.
	/// </summary>
	public static SuperuserDuration Parse( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return null;
		var lower = text.ToLowerInvariant();
		if ( lower == "perm" || lower == "permanent" ) return Permanent();
		if ( lower.Length < 2 || lower.Length > 19 || lower[0] == '0' ) return null;

		var digits = lower.Substring( 0, lower.Length - 1 );
		if ( !SuperuserSteamId.IsDigits( digits ) ) return null;
		var unit = UnitSeconds( lower[lower.Length - 1] );
		if ( unit == 0 ) return null;

		long amount = 0;
		foreach ( var character in digits ) amount = amount * 10 + (character - '0');
		if ( amount > long.MaxValue / unit ) return null;
		return new SuperuserDuration( amount * unit, false );
	}

	static long UnitSeconds( char unit )
	{
		switch ( unit )
		{
			case 's': return 1;
			case 'm': return Minute;
			case 'h': return Hour;
			case 'd': return Day;
			case 'w': return Week;
		}

		return 0;
	}
}

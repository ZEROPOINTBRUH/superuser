/// <summary>
/// UTC instants as Unix seconds, the way Superuser stores them (TimeSpan and DateTimeOffset are out of reach for
/// scripts, and a number reads the same in every culture).
/// </summary>
public static class SuperuserUtc
{
	/// <summary>9999-12-31 23:59:59 UTC, the last second a DateTime holds.</summary>
	public const long MaximumSeconds = 253402300799;

	const long EpochTicks = 621355968000000000;
	const long TicksPerSecond = 10000000;

	/// <summary>Seconds since 1970-01-01 UTC; the DateTime must be UTC.</summary>
	public static long Seconds( DateTime utc )
	{
		if ( utc.Kind != DateTimeKind.Utc ) throw new Exception( "A UTC time is required." );
		return (utc.Ticks - EpochTicks) / TicksPerSecond;
	}

	public static DateTime ToDateTime( long seconds )
	{
		if ( seconds < 0 || seconds > MaximumSeconds ) throw new Exception( $"{seconds} is outside the supported UTC range." );
		return new DateTime( EpochTicks + seconds * TicksPerSecond, DateTimeKind.Utc );
	}

	/// <summary>The UTC day as yyyy-MM-dd, used for day files such as superuser/audit/2026-12-05.json.</summary>
	public static string Day( long seconds )
	{
		var time = ToDateTime( seconds );
		return $"{time.Year:0000}-{time.Month:00}-{time.Day:00}";
	}

	/// <summary>For people: 2026-12-05 14:03 UTC.</summary>
	public static string Text( long seconds )
	{
		var time = ToDateTime( seconds );
		return $"{Day( seconds )} {time.Hour:00}:{time.Minute:00} UTC";
	}
}

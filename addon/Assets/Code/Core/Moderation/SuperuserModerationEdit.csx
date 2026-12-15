/// <summary>
/// One change made to a moderation record after it was made: its reason, or a restriction's end ("expires": UTC Unix
/// seconds as text, "0" for permanent). Records keep theirs oldest first, so staff see who changed what and when; a
/// rollback undoes one with another (from and to swapped). Ids are unique on their record.
/// </summary>
public sealed class SuperuserModerationEdit
{
	public const string ReasonField = "reason";
	public const string ExpiresField = "expires";
	const int MaximumTimeDigits = 12;

	public string Id { get; private set; }
	public long Time { get; private set; }

	/// <summary>A Steam ID, or <see cref="SuperuserRankResolver.Console"/>.</summary>
	public string Actor { get; private set; }

	/// <summary><see cref="ReasonField"/> or <see cref="ExpiresField"/>.</summary>
	public string Field { get; private set; }

	public string From { get; private set; }
	public string To { get; private set; }

	public SuperuserModerationEdit( string id, long time, string actor, string field, string from, string to )
	{
		Id = id ?? "";
		Time = time;
		Actor = actor ?? "";
		Field = field ?? "";
		From = from ?? "";
		To = to ?? "";
	}

	/// <summary>A change of a restriction's end from <c>from</c> to <c>to</c> (UTC seconds, 0 permanent).</summary>
	public static SuperuserModerationEdit Expires( string id, long time, string actor, long from, long to )
		=> new SuperuserModerationEdit( id, time, actor, ExpiresField, from.ToString(), to.ToString() );

	public bool IsExpires => Field == ExpiresField;

	/// <summary>An expires change's old end (UTC seconds, 0 permanent); -1 for a reason change.</summary>
	public long FromTime => IsExpires ? TimeOf( From ) : -1;

	/// <summary>An expires change's new end; -1 for a reason change.</summary>
	public long ToTime => IsExpires ? TimeOf( To ) : -1;

	/// <summary>Null when well formed, else what is wrong.</summary>
	public string Problem()
	{
		if ( !SuperuserModerationRecord.IsId( Id ) ) return "The change id is missing or malformed.";
		if ( Time <= 0 || Time > SuperuserUtc.MaximumSeconds ) return "The change time is out of range.";
		if ( Actor != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Actor ) ) return "Whoever changed it isn't a valid Steam ID.";
		if ( Field == ReasonField )
			return SuperuserModerationRecord.IsReason( From ) && SuperuserModerationRecord.IsReason( To ) ? null : "A changed reason must be 1-256 printable characters.";
		if ( Field != ExpiresField ) return $"Unknown change '{Field}'.";
		return TimeOf( From ) >= 0 && TimeOf( To ) >= 0 ? null : "A changed end must be a time before the year 10000, or 0 for permanent.";
	}

	// UTC seconds written as plain digits (no sign, no leading zeros); -1 when malformed or past the year 9999
	static long TimeOf( string text )
	{
		if ( text == "0" ) return 0;
		if ( text.Length == 0 || text.Length > MaximumTimeDigits || text[0] == '0' || !SuperuserSteamId.IsDigits( text ) ) return -1;
		long value = 0;
		foreach ( var character in text ) value = value * 10 + (character - '0');
		return value > SuperuserUtc.MaximumSeconds ? -1 : value;
	}
}

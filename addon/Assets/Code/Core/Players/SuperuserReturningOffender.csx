/// <summary>
/// What a joining player's history says staff should know: a ban that ended (ran out or was lifted) within the last
/// <c>days</c>, their active warning points, kicks within the last <c>days</c>. Empty for a player with none of these.
/// </summary>
public static class SuperuserReturningOffender
{
	public const int MinimumDays = 1;
	public const int MaximumDays = 365;

	public static List<string> Reasons( SuperuserModerationLedger ledger, SuperuserWarningPolicy policy, string steamId, long now, int days )
	{
		var lines = new List<string>();
		var since = now - Math.Clamp( days, MinimumDays, MaximumDays ) * SuperuserDuration.Day;
		SuperuserModerationRecord ban = null;
		long banEnded = 0;
		var kicks = 0;
		foreach ( var record in ledger.All() )
		{
			if ( record.Target != steamId ) continue;
			if ( record.Kind == SuperuserModerationKind.Kick && record.Created > since ) kicks++;
			if ( record.Kind != SuperuserModerationKind.Ban || record.IsActive( now ) ) continue;
			var ended = record.IsRevoked ? record.Revoked : record.Expires;
			if ( ended > since && ended <= now && ended > banEnded )
			{
				ban = record;
				banEnded = ended;
			}
		}

		if ( ban is not null )
			lines.Add( $"Ban for '{ban.Reason}' {(ban.IsRevoked ? "was lifted" : "ended")} {SuperuserDuration.Span( now - banEnded )} ago." );
		var points = policy.ActivePoints( ledger, steamId, now );
		if ( points > 0 ) lines.Add( points == 1 ? "1 active warning point." : $"{points} active warning points." );
		if ( kicks > 0 ) lines.Add( kicks == 1 ? $"Kicked once in the last {days} days." : $"Kicked {kicks} times in the last {days} days." );
		return lines;
	}
}

/// <summary>
/// One warning as the warned player sees it: the reason, when it was given, its points, the player's active points,
/// how long points last and what the next escalation step does. Made on the host from the ledger and the warning
/// policy (<see cref="Of"/>), sent to the player as JSON (<see cref="Write"/>, read back and checked by
/// <see cref="Read"/>), shown as chat lines (<see cref="ChatLines"/>) and as the centre notice.
/// </summary>
public sealed class SuperuserWarningNotice
{
	public const int MaximumNextLength = 128;

	public string Id { get; private set; } = "";
	public string Reason { get; private set; } = "";
	public long Created { get; private set; }

	/// <summary>The points this warning adds; 0 once they have expired.</summary>
	public int Points { get; private set; }

	/// <summary>The player's active warning points (this warning's included while it counts).</summary>
	public int ActivePoints { get; private set; }

	/// <summary>Days a warning's points last.</summary>
	public int ExpireDays { get; private set; }

	/// <summary>What the next escalation step above the active points does ("At 5 points: ban for 1d."); "" for none.</summary>
	public string Next { get; private set; } = "";

	SuperuserWarningNotice() { }

	/// <summary>The notice for a warning record in <c>ledger</c> under <c>policy</c> at <c>now</c>.</summary>
	public static SuperuserWarningNotice Of( SuperuserModerationRecord record, SuperuserModerationLedger ledger, SuperuserWarningPolicy policy, long now )
	{
		var notice = new SuperuserWarningNotice();
		notice.Id = record.Id;
		notice.Reason = record.Reason;
		notice.Created = record.Created;
		notice.ExpireDays = policy.ExpireAfterDays;
		var counts = record.Created > now - policy.ExpireAfterDays * SuperuserDuration.Day;
		notice.Points = counts ? record.Points : 0;
		notice.ActivePoints = policy.ActivePoints( ledger, record.Target, now );
		notice.Next = NextStep( policy, notice.ActivePoints );
		return notice;
	}

	// The lowest step above the active points
	static string NextStep( SuperuserWarningPolicy policy, int active )
	{
		foreach ( var step in policy.Steps() )
			if ( step.Threshold > active ) return $"At {step.Threshold} points: {step.Punishment.Text()}.";
		return "";
	}

	/// <summary>"1 point" or "3 points".</summary>
	public static string PointsText( int points ) => points == 1 ? "1 point" : $"{points} points";

	/// <summary>What the chat box shows: the warning, then the points and what comes next.</summary>
	public List<string> ChatLines()
	{
		var lines = new List<string> { "Warning from staff: " + Reason };
		lines.Add( PointsLine() + (Next == "" ? "" : " " + Next) );
		return lines;
	}

	/// <summary>"+1 point. You have 3 active points; each warning's points last 30 days."</summary>
	public string PointsLine()
	{
		var added = Points > 0 ? $"+{PointsText( Points )}. " : "Its points have expired. ";
		return added + $"You have {PointsText( ActivePoints )} now; a warning's points last {ExpireDays} days.";
	}

	public JsonObject Write()
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( Id );
		json["reason"] = JsonValue.Create( Reason );
		json["created"] = JsonValue.Create( Created );
		json["points"] = JsonValue.Create( Points );
		json["active"] = JsonValue.Create( ActivePoints );
		json["days"] = JsonValue.Create( ExpireDays );
		json["next"] = JsonValue.Create( Next );
		return json;
	}

	/// <summary>Reads a notice the host sent; throws naming the bad field.</summary>
	public static SuperuserWarningNotice Read( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, "id,reason,created,points,active,days,next", where );
		var notice = new SuperuserWarningNotice();
		notice.Id = SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where );
		if ( !SuperuserModerationRecord.IsId( notice.Id ) ) throw new Exception( $"{where}: 'id' is malformed." );
		notice.Reason = SuperuserJson.Text( json, "reason", SuperuserModerationRecord.MaximumReasonLength, where );
		notice.Created = Bounded( json, "created", SuperuserUtc.MaximumSeconds, where );
		notice.Points = (int)Bounded( json, "points", SuperuserModerationRecord.MaximumPoints, where );
		notice.ActivePoints = (int)Bounded( json, "active", 1000000, where );
		notice.ExpireDays = (int)Bounded( json, "days", SuperuserWarningPolicy.MaximumExpireDays, where );
		notice.Next = SuperuserJson.Text( json, "next", MaximumNextLength, where );
		return notice;
	}

	static long Bounded( JsonObject json, string name, long maximum, string where )
	{
		var value = SuperuserJson.Long( json, name, where );
		if ( value < 0 || value > maximum ) throw new Exception( $"{where}: '{name}' must be 0-{maximum}." );
		return value;
	}
}

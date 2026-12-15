/// <summary>
/// One flag: which check raised it against whom and when (UTC Unix seconds), why, the player's strikes after it, what
/// was done (or would have been, in a dry run), why a kick or ban didn't happen, and whether its evidence bundle (kept
/// in a file of its own, see <see cref="CAnticheatFlagLog"/>) is still there.
/// </summary>
public sealed class CAnticheatFlag
{
	public const int MostReason = 256;
	public const int MostName = 64;

	public string Id { get; set; } = "";
	public string Check { get; set; } = "";
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";
	public long At { get; set; }
	/// <summary>Its number in the log (from 0, never reused): which saved part holds it.</summary>
	public long Seq { get; set; }
	public string Reason { get; set; } = "";
	public double Strikes { get; set; }
	public string Action { get; set; } = CAnticheatActions.Log;
	public bool DryRun { get; set; }
	public bool HasEvidence { get; set; }
	/// <summary>Why the kick or ban this flag decided didn't happen ("" when it did, or nothing was to be done).</summary>
	public string Failed { get; set; } = "";
	/// <summary>The screenshot requested when this flag was raised ("" when none was taken).</summary>
	public string ScreenshotId { get; set; } = "";

	/// <summary>The flag as saved and as a row of a menu page (the evidence itself is fetched on its own).</summary>
	public JsonObject Row()
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( Id );
		json["check"] = JsonValue.Create( Check );
		json["steamId"] = JsonValue.Create( SteamId );
		json["name"] = JsonValue.Create( Name );
		json["at"] = JsonValue.Create( At );
		json["seq"] = JsonValue.Create( Seq );
		json["reason"] = JsonValue.Create( Reason );
		json["strikes"] = JsonValue.Create( Math.Round( Strikes * 10.0 ) / 10.0 );
		json["action"] = JsonValue.Create( Action );
		json["dryRun"] = JsonValue.Create( DryRun );
		json["evidence"] = JsonValue.Create( HasEvidence );
		if ( Failed != "" ) json["failed"] = JsonValue.Create( Failed );
		if ( ScreenshotId != "" ) json["screenshot"] = JsonValue.Create( ScreenshotId );
		return json;
	}

	/// <summary>Reads a saved flag; throws naming the field that is wrong.</summary>
	public static CAnticheatFlag Read( JsonObject json, string where )
	{
		var flag = new CAnticheatFlag();
		flag.Id = Text( json, "id", 64, where );
		flag.Check = Text( json, "check", 64, where );
		flag.SteamId = Text( json, "steamId", 32, where );
		flag.Name = Text( json, "name", MostName, where );
		flag.At = json["at"].GetValue<long>();
		flag.Seq = json["seq"].GetValue<long>();
		if ( flag.Seq < 0 ) throw new Exception( where + ": its number is negative." );
		flag.Reason = Text( json, "reason", MostReason, where );
		flag.Strikes = json["strikes"].GetValue<double>();
		flag.Action = Text( json, "action", 16, where );
		flag.DryRun = json["dryRun"].GetValue<bool>();
		flag.HasEvidence = json["evidence"].GetValue<bool>();
		// Older logs have no "failed"
		flag.Failed = json["failed"] is null ? "" : Text( json, "failed", MostReason, where );
		// Older logs have no "screenshot"
		flag.ScreenshotId = json["screenshot"] is null ? "" : Text( json, "screenshot", SuperuserScreenshotRecord.MaximumIdLength, where );
		if ( flag.ScreenshotId != "" && !SuperuserScreenshotRecord.IsId( flag.ScreenshotId ) )
			throw new Exception( where + ": 'screenshot' isn't a valid screenshot id." );
		if ( flag.Id == "" || !CAnticheatActions.IsValid( flag.Action ) ) throw new Exception( where + ": a flag needs an id and a known action." );
		return flag;
	}

	static string Text( JsonObject json, string name, int most, string where )
	{
		var node = json[name];
		if ( node is not JsonValue ) throw new Exception( $"{where}: '{name}' must be text." );
		var text = node.GetValue<string>();
		if ( text.Length > most ) throw new Exception( $"{where}: '{name}' is longer than {most} characters." );
		return text;
	}
}

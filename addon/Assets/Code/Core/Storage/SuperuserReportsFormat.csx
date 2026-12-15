/// <summary>
/// The reports file's data (kind "reports", schema 1): {"reports":[{"id","reporter","target","text","created",
/// "state","closedBy","closed"}]}, oldest first; state is open, handled or dismissed.
/// </summary>
public static class SuperuserReportsFormat
{
	public const string Kind = "reports";
	public const int Schema = 1;
	const string Fields = "id,reporter,target,text,created,state,closedBy,closed";

	public static JsonObject Write( SuperuserReportBook book )
	{
		var reports = new JsonArray();
		foreach ( var report in book.All() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( report.Id );
			json["reporter"] = JsonValue.Create( report.Reporter );
			json["target"] = JsonValue.Create( report.Target );
			json["text"] = JsonValue.Create( report.Text );
			json["created"] = JsonValue.Create( report.Created );
			json["state"] = JsonValue.Create( StateName( report.State ) );
			json["closedBy"] = JsonValue.Create( report.ClosedBy );
			json["closed"] = JsonValue.Create( report.Closed );
			reports.Add( json );
		}

		var data = new JsonObject();
		data["reports"] = reports;
		return data;
	}

	/// <summary>Reads one report of the file (see <see cref="SuperuserReportsReader"/>); throws naming the bad field.</summary>
	public static SuperuserReport ReadReport( JsonObject json, string where )
	{
		var textLength = SuperuserModerationRecord.MaximumReasonLength;
		SuperuserJson.Fields( json, Fields, where );
		var report = new SuperuserReport( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ),
			SuperuserJson.Text( json, "reporter", textLength, where ), SuperuserJson.Text( json, "target", textLength, where ),
			SuperuserJson.Text( json, "text", textLength, where ), SuperuserJson.Long( json, "created", where ) );

		var state = SuperuserJson.Text( json, "state", textLength, where );
		if ( state == "handled" || state == "dismissed" )
			report.Close( SuperuserJson.Text( json, "closedBy", textLength, where ),
				state == "handled" ? SuperuserReportState.Handled : SuperuserReportState.Dismissed, SuperuserJson.Long( json, "closed", where ) );
		else if ( state != "open" ) throw new Exception( $"{where}: unknown state '{state}'." );
		return report;
	}

	static string StateName( SuperuserReportState state )
	{
		if ( state == SuperuserReportState.Handled ) return "handled";
		return state == SuperuserReportState.Dismissed ? "dismissed" : "open";
	}
}

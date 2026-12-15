/// <summary>
/// Journal changes to player reports (JSON with a "type"): "report-file" ({"id","reporter","target","text","time"}) and
/// "report-close" ({"id","staff","state","time"}, state "handled" or "dismissed"). Applying one again changes nothing
/// more, so a replay after a crash is safe.
/// </summary>
public static class SuperuserReportChanges
{
	public const string FileType = "report-file";
	public const string CloseType = "report-close";

	public static JsonObject File( string id, string reporter, string target, string text, long time )
	{
		var json = Typed( FileType );
		json["id"] = JsonValue.Create( id ?? "" );
		json["reporter"] = JsonValue.Create( reporter ?? "" );
		json["target"] = JsonValue.Create( target ?? "" );
		json["text"] = JsonValue.Create( text ?? "" );
		json["time"] = JsonValue.Create( time );
		return json;
	}

	public static JsonObject Close( string id, string staff, SuperuserReportState state, long time )
	{
		var json = Typed( CloseType );
		json["id"] = JsonValue.Create( id ?? "" );
		json["staff"] = JsonValue.Create( staff ?? "" );
		json["state"] = JsonValue.Create( state == SuperuserReportState.Handled ? "handled" : "dismissed" );
		json["time"] = JsonValue.Create( time );
		return json;
	}

	/// <summary>Checks a report change read from the journal (throws naming what is wrong) and returns a copy.</summary>
	public static JsonObject Read( JsonObject json, string where )
	{
		var type = Type( json, where );
		if ( type == FileType ) ReadFile( json, where );
		else if ( type == CloseType ) ReadClose( json, where );
		else throw new Exception( $"{where}: unknown report change '{type}'." );
		return (JsonObject)json.DeepClone();
	}

	public static string WriteProblem( SuperuserData data ) => data.WriteProblem( SuperuserReportsFormat.Kind );

	/// <summary>Why <see cref="Apply"/> would refuse in <c>data</c> now, or null; changes nothing.</summary>
	public static string Check( JsonObject change, SuperuserData data )
	{
		var problem = WriteProblem( data );
		if ( problem is not null ) return problem;
		var type = Type( change, "change" );
		if ( type == FileType )
			return data.Reports.CheckFile( Id( change ), Text( change, "reporter" ), Text( change, "target" ),
				SuperuserJson.Text( change, "text", SuperuserJson.MaximumLength, "change" ), Time( change ) );
		return data.Reports.CheckClose( Id( change ), Text( change, "staff" ), StateOf( Text( change, "state" ), "change" ), Time( change ) );
	}

	/// <summary>Makes the change and marks reports for saving. Null when done or already in place, else why not.</summary>
	public static string Apply( JsonObject change, SuperuserData data )
	{
		var type = Type( change, "change" );
		var id = Id( change );
		if ( type == FileType )
		{
			if ( data.Reports.ById( id ) is not null ) return null;
			var problem = data.Reports.File( id, Text( change, "reporter" ), Text( change, "target" ), Text( change, "text" ), Time( change ) );
			if ( problem is null ) data.MarkReports();
			return problem;
		}

		var report = data.Reports.ById( id );
		if ( report is null || !report.IsOpen ) return null;
		var closed = data.Reports.Close( id, Text( change, "staff" ), StateOf( Text( change, "state" ), "change" ), Time( change ) );
		if ( closed is null ) data.MarkReports();
		return closed;
	}

	static void ReadFile( JsonObject json, string where )
	{
		var length = SuperuserModerationRecord.MaximumReasonLength;
		SuperuserJson.Fields( json, "type,id,reporter,target,text,time", where );
		var report = new SuperuserReport( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ),
			SuperuserJson.Text( json, "reporter", length, where ), SuperuserJson.Text( json, "target", length, where ),
			SuperuserJson.Text( json, "text", length, where ), SuperuserJson.Long( json, "time", where ) );
		var problem = report.Problem();
		if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
	}

	static void ReadClose( JsonObject json, string where )
	{
		var length = SuperuserModerationRecord.MaximumReasonLength;
		SuperuserJson.Fields( json, "type,id,staff,state,time", where );
		if ( !SuperuserModerationRecord.IsId( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ) ) )
			throw new Exception( $"{where}: the report id is malformed." );
		var staff = SuperuserJson.Text( json, "staff", length, where );
		if ( staff != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( staff ) )
			throw new Exception( $"{where}: 'staff' isn't a Steam ID or the console." );
		StateOf( SuperuserJson.Text( json, "state", length, where ), where );
		var time = SuperuserJson.Long( json, "time", where );
		if ( time <= 0 || time > SuperuserUtc.MaximumSeconds ) throw new Exception( $"{where}: the closing time is out of range." );
	}

	static SuperuserReportState StateOf( string name, string where )
	{
		if ( name == "handled" ) return SuperuserReportState.Handled;
		if ( name == "dismissed" ) return SuperuserReportState.Dismissed;
		throw new Exception( $"{where}: unknown report state '{name}'." );
	}

	static string Type( JsonObject json, string where ) => SuperuserJson.Text( json, "type", SuperuserKey.MaximumLength, where );
	static string Id( JsonObject json ) => SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, "change" );
	static string Text( JsonObject json, string name ) => SuperuserJson.Text( json, name, SuperuserModerationRecord.MaximumReasonLength, "change" );
	static long Time( JsonObject json ) => SuperuserJson.Long( json, "time", "change" );

	static JsonObject Typed( string type )
	{
		var json = new JsonObject();
		json["type"] = JsonValue.Create( type );
		return json;
	}
}

/// <summary>
/// What the host knows about one screenshot, kept beside its image in superuser/screenshots/&lt;id&gt;.json: who was
/// asked and by whom (a staff member's Steam ID, or "console" for a module), why, when, and how it ended:
/// <see cref="Ok"/> (the image arrived), <see cref="NoAnswer"/> (nothing within the answer time),
/// <see cref="Left"/> (the player left first), <see cref="Failed"/> (their machine said it couldn't, or sent
/// something that isn't an image). The same JSON tells staff machines about it.
/// </summary>
public sealed class SuperuserScreenshotRecord
{
	public const int Schema = 1;
	public const string Ok = "ok";
	public const string NoAnswer = "noanswer";
	public const string Left = "left";
	public const string Failed = "failed";
	public const int MaximumIdLength = 40;
	const int MaximumNameLength = 64;
	const int MaximumDetailLength = 256;
	const int MaximumMilliseconds = 600000;
	const string Fields = "schema,id,time,target,targetName,taker,takerName,reason,status,detail,width,height,characters,captureMs,encodeMs";

	public string Id { get; private set; } = "";
	public long Time { get; private set; }
	public string Target { get; private set; } = "";
	public string TargetName { get; private set; } = "";
	public string Taker { get; private set; } = "";
	public string TakerName { get; private set; } = "";
	public string Reason { get; private set; } = "";
	public string Status { get; private set; } = "";

	/// <summary>Why it failed, in Superuser's words ("" when it didn't).</summary>
	public string Detail { get; private set; } = "";
	public int Width { get; private set; }
	public int Height { get; private set; }

	/// <summary>The image's size as stored (base64 characters; 0 without an image).</summary>
	public int Characters { get; private set; }

	/// <summary>What the player's machine said grabbing and encoding took (milliseconds, as reported).</summary>
	public int CaptureMs { get; private set; }
	public int EncodeMs { get; private set; }

	public bool HasImage => Status == Ok;

	/// <summary>A new record; throws when anything in it is invalid (it comes from Superuser itself).</summary>
	public static SuperuserScreenshotRecord Create( string id, long time, string target, string targetName, string taker, string takerName,
		string reason, string status, string detail, int width, int height, int characters, int captureMs, int encodeMs )
	{
		var record = new SuperuserScreenshotRecord();
		record.Id = id ?? "";
		record.Time = time;
		record.Target = target ?? "";
		record.TargetName = SuperuserAuditEntry.Brief( targetName, MaximumNameLength );
		record.Taker = taker ?? "";
		record.TakerName = SuperuserAuditEntry.Brief( takerName, MaximumNameLength );
		record.Reason = SuperuserAuditEntry.Brief( reason, SuperuserScreenshotLimits.MaximumReason );
		record.Status = status ?? "";
		record.Detail = SuperuserAuditEntry.Brief( detail, MaximumDetailLength );
		record.Width = width;
		record.Height = height;
		record.Characters = characters;
		record.CaptureMs = Math.Clamp( captureMs, 0, MaximumMilliseconds );
		record.EncodeMs = Math.Clamp( encodeMs, 0, MaximumMilliseconds );
		var problem = record.Problem();
		if ( problem is not null ) throw new Exception( "Screenshot record: " + problem );
		return record;
	}

	/// <summary>"&lt;utc seconds&gt;-&lt;random&gt;", so names sort by time.</summary>
	public static string NewId( long time, string random )
	{
		var tail = (random ?? "").Replace( "-", "" ).ToLowerInvariant();
		return time + "-" + tail.Substring( 0, Math.Min( 12, tail.Length ) );
	}

	/// <summary>Digits, a dash, then lowercase letters and digits: safe as a file name and in a command.</summary>
	public static bool IsId( string id )
	{
		if ( string.IsNullOrEmpty( id ) || id.Length > MaximumIdLength ) return false;
		var dash = id.IndexOf( '-' );
		if ( dash < 1 || dash == id.Length - 1 || !SuperuserSteamId.IsDigits( id.Substring( 0, dash ) ) ) return false;
		for ( var i = dash + 1; i < id.Length; i++ )
		{
			var c = id[i];
			if ( !((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z')) ) return false;
		}

		return true;
	}

	public string Problem()
	{
		if ( !IsId( Id ) ) return "the id is malformed";
		if ( Time <= 0 || Time > SuperuserUtc.MaximumSeconds ) return "the time is out of range";
		if ( !SuperuserSteamId.IsValid( Target ) ) return "the player isn't a Steam ID";
		if ( Taker != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( Taker ) ) return "the taker isn't a Steam ID or the console";
		if ( Status != Ok && Status != NoAnswer && Status != Left && Status != Failed ) return $"unknown status '{Status}'";
		if ( Status == Ok ? Width < 1 || Height < 1 || Characters < 1 : Width != 0 || Height != 0 || Characters != 0 ) return "the image size doesn't match the status";
		if ( Width > SuperuserScreenshotLimits.MaximumWidth || Height > SuperuserScreenshotLimits.MaximumHeight ) return "the image is too large";
		if ( Characters > SuperuserScreenshotLimits.MaximumCharacters ) return "the image is too long";
		if ( !IsText( TargetName, MaximumNameLength ) || !IsText( TakerName, MaximumNameLength ) ) return "a name is too long or has control characters";
		if ( !IsText( Reason, SuperuserScreenshotLimits.MaximumReason ) || !IsText( Detail, MaximumDetailLength ) ) return "the reason or detail is too long";
		return null;
	}

	public JsonObject ToJson()
	{
		var json = new JsonObject();
		json["schema"] = JsonValue.Create( Schema );
		json["id"] = JsonValue.Create( Id );
		json["time"] = JsonValue.Create( Time );
		json["target"] = JsonValue.Create( Target );
		json["targetName"] = JsonValue.Create( TargetName );
		json["taker"] = JsonValue.Create( Taker );
		json["takerName"] = JsonValue.Create( TakerName );
		json["reason"] = JsonValue.Create( Reason );
		json["status"] = JsonValue.Create( Status );
		json["detail"] = JsonValue.Create( Detail );
		json["width"] = JsonValue.Create( Width );
		json["height"] = JsonValue.Create( Height );
		json["characters"] = JsonValue.Create( Characters );
		json["captureMs"] = JsonValue.Create( CaptureMs );
		json["encodeMs"] = JsonValue.Create( EncodeMs );
		return json;
	}

	public string Write() => ToJson().ToJsonString();

	/// <summary>A record as written; throws in plain words when it isn't one (unknown schema included).</summary>
	public static SuperuserScreenshotRecord Read( JsonObject json )
	{
		var where = "Screenshot record";
		if ( SuperuserJson.Long( json, "schema", where ) != Schema ) throw new Exception( $"{where}: schema {json["schema"]} isn't {Schema}, the one this Superuser knows." );
		SuperuserJson.Fields( json, Fields, where );
		return Create( SuperuserJson.Text( json, "id", MaximumIdLength, where ), SuperuserJson.Long( json, "time", where ),
			SuperuserJson.Text( json, "target", 20, where ), SuperuserJson.Text( json, "targetName", MaximumNameLength, where ),
			SuperuserJson.Text( json, "taker", 20, where ), SuperuserJson.Text( json, "takerName", MaximumNameLength, where ),
			SuperuserJson.Text( json, "reason", SuperuserScreenshotLimits.MaximumReason, where ), SuperuserJson.Text( json, "status", 16, where ),
			SuperuserJson.Text( json, "detail", MaximumDetailLength, where ), Small( json, "width", where ), Small( json, "height", where ),
			Small( json, "characters", where ), Small( json, "captureMs", where ), Small( json, "encodeMs", where ) );
	}

	static int Small( JsonObject json, string name, string where )
	{
		var value = SuperuserJson.Long( json, name, where );
		if ( value < 0 || value > SuperuserScreenshotLimits.MaximumCharacters ) throw new Exception( $"{where}: '{name}' is out of range." );
		return (int)value;
	}

	static bool IsText( string text, int maximumLength )
	{
		if ( text.Length > maximumLength ) return false;
		foreach ( var character in text )
			if ( char.IsControl( character ) ) return false;
		return true;
	}
}

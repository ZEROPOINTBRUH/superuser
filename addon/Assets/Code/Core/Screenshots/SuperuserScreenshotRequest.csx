/// <summary>
/// A screenshot the host asked a player's machine for and is still waiting on: the nonce its parts must carry, who
/// asked (a staff member, or the modules as the console), the player and their connection, and the parts so far.
/// </summary>
public sealed class SuperuserScreenshotRequest
{
	public SuperuserScreenshotRequest( string id, string nonce, long time, double started, string target, string targetName, string targetConnection,
		string taker, string takerName, string takerConnection, string reason )
	{
		Id = id;
		Nonce = nonce;
		Time = time;
		Target = target;
		TargetName = targetName ?? "";
		TargetConnection = targetConnection ?? "";
		Taker = taker;
		TakerName = takerName ?? "";
		TakerConnection = takerConnection ?? "";
		Reason = reason ?? "";
		Parts = new SuperuserScreenshotParts( nonce, started );
	}

	public string Id { get; private set; }
	public string Nonce { get; private set; }

	/// <summary>When it was asked (UTC seconds): the screenshot's time.</summary>
	public long Time { get; private set; }
	public string Target { get; private set; }
	public string TargetName { get; private set; }

	/// <summary>The player's connection id: only that connection's parts count.</summary>
	public string TargetConnection { get; private set; }
	public string Taker { get; private set; }
	public string TakerName { get; private set; }

	/// <summary>The staff member's connection id, who gets the image; "" for a module's request.</summary>
	public string TakerConnection { get; private set; }
	public string Reason { get; private set; }
	public SuperuserScreenshotParts Parts { get; private set; }

	/// <summary>What the player's machine said about the image with its first part.</summary>
	public int Width { get; private set; }
	public int Height { get; private set; }
	public int CaptureMs { get; private set; }
	public int EncodeMs { get; private set; }

	/// <summary>
	/// Reads the details sent with the first part ({"width","height","captureMs","encodeMs"}). Null when they make
	/// sense, else what is wrong.
	/// </summary>
	public string Describe( string details )
	{
		try
		{
			var json = SuperuserJson.Parse( details );
			SuperuserJson.Fields( json, "width,height,captureMs,encodeMs", "details" );
			Width = (int)Math.Clamp( SuperuserJson.Long( json, "width", "details" ), 0L, 100000L );
			Height = (int)Math.Clamp( SuperuserJson.Long( json, "height", "details" ), 0L, 100000L );
			CaptureMs = (int)Math.Clamp( SuperuserJson.Long( json, "captureMs", "details" ), 0L, 600000L );
			EncodeMs = (int)Math.Clamp( SuperuserJson.Long( json, "encodeMs", "details" ), 0L, 600000L );
		}
		catch ( Exception e )
		{
			return "unreadable details (" + e.Message + ")";
		}

		if ( Width < 1 || Height < 1 || Width > SuperuserScreenshotLimits.MaximumWidth || Height > SuperuserScreenshotLimits.MaximumHeight )
			return $"an image of {Width}x{Height} (at most {SuperuserScreenshotLimits.MaximumWidth}x{SuperuserScreenshotLimits.MaximumHeight})";
		return null;
	}
}

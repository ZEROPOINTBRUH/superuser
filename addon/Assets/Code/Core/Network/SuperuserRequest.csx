/// <summary>
/// A command request as a player's client sends it to the host: {"id":"&lt;request id&gt;","line":"/kick Ralph spam"}.
/// <see cref="Parse"/> checks everything a client controls; nothing in it is trusted further.
/// </summary>
public sealed class SuperuserRequest
{
	/// <summary>The largest request accepted, in characters.</summary>
	public const int MaximumLength = 8192;

	/// <summary>The client's id for this request (echoed in the answer): 1-64 lowercase hex digits and dashes.</summary>
	public string Id { get; private set; }

	/// <summary>The command line, at most <see cref="SuperuserTokenizer.MaximumTextLength"/> characters.</summary>
	public string Line { get; private set; }

	/// <summary>Why the request was refused; null when it is well formed.</summary>
	public string Error { get; private set; }

	/// <summary>
	/// What was wrong in Superuser's own words, never quoting the client's text (for the audit log): "empty or too
	/// large", "not JSON", "malformed id", "wrong fields or values"; empty when well formed.
	/// </summary>
	public string Problem { get; private set; }

	SuperuserRequest( string id, string line, string error, string problem )
	{
		Id = id;
		Line = line;
		Error = error;
		Problem = problem;
	}

	/// <summary>Reads a request; never throws.</summary>
	public static SuperuserRequest Parse( string json )
	{
		if ( string.IsNullOrEmpty( json ) || json.Length > MaximumLength ) return Refused( "The request is empty or too large.", "empty or too large" );
		JsonObject root;
		try
		{
			root = SuperuserJson.Parse( json );
		}
		catch ( Exception e )
		{
			return Refused( e.Message, "not JSON" );
		}

		try
		{
			SuperuserJson.Fields( root, "id,line", "request" );
			var id = SuperuserJson.Text( root, "id", SuperuserModerationRecord.MaximumIdLength, "request" );
			if ( !SuperuserModerationRecord.IsId( id ) ) return Refused( "The request id is malformed.", "malformed id" );
			var line = SuperuserJson.Text( root, "line", SuperuserTokenizer.MaximumTextLength, "request" );
			return new SuperuserRequest( id, line, null, "" );
		}
		catch ( Exception e )
		{
			return Refused( e.Message, "wrong fields or values" );
		}
	}

	/// <summary>The request's JSON, as a client sends it.</summary>
	public static string Write( string id, string line )
	{
		var root = new JsonObject();
		root["id"] = JsonValue.Create( id );
		root["line"] = JsonValue.Create( line );
		return root.ToJsonString();
	}

	static SuperuserRequest Refused( string error, string problem ) => new SuperuserRequest( "", "", error, problem );
}

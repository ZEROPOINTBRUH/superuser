/// <summary>
/// Who may join: open, locked (nobody new joins) or whitelist (only listed Steam IDs join). Players with the bypass
/// permission always get in; players already on the server stay. Saved as
/// {"mode":"whitelist","reason":"…","whitelist":["7656…"]}.
/// </summary>
public sealed class SuperuserPlayerCommandsGate
{
	public const string Open = "open";
	public const string Locked = "locked";
	public const string Whitelist = "whitelist";
	public const int MaximumListed = 1024;
	public const int MaximumReasonLength = 200;

	public string Mode { get; private set; } = Open;

	/// <summary>What locked players are told; "" for the default wording.</summary>
	public string Reason { get; private set; } = "";

	List<string> _listed = new List<string>();

	public int ListedCount => _listed.Count;

	/// <summary>The whitelist, in the order added (a copy).</summary>
	public List<string> Listed() => _listed.ToList();

	public bool IsListed( string steamId ) => _listed.Contains( steamId );

	public void SetMode( string mode, string reason )
	{
		if ( mode != Open && mode != Locked && mode != Whitelist ) throw new Exception( $"'{mode}' isn't a join mode." );
		if ( reason is null || reason.Length > MaximumReasonLength ) throw new Exception( $"The reason is at most {MaximumReasonLength} characters." );
		Mode = mode;
		Reason = mode == Open ? "" : reason.Trim();
	}

	/// <summary>Adds a Steam ID; false when it was already listed. Throws when it isn't one or the list is full.</summary>
	public bool List( string steamId )
	{
		if ( !SuperuserSteamId.IsValid( steamId ) ) throw new Exception( $"'{steamId}' isn't a Steam ID." );
		if ( _listed.Contains( steamId ) ) return false;
		if ( _listed.Count >= MaximumListed ) throw new Exception( $"The whitelist holds at most {MaximumListed} players." );
		_listed.Add( steamId );
		return true;
	}

	public bool Unlist( string steamId ) => _listed.Remove( steamId );

	/// <summary>Why a joining player is turned away, or null when they may join.</summary>
	public string Refusal( string steamId, bool bypass )
	{
		if ( Mode == Open || bypass ) return null;
		if ( Mode == Whitelist && _listed.Contains( steamId ) ) return null;
		var why = Mode == Locked ? "The server is locked: nobody new can join right now." : "This server only lets in players on its whitelist.";
		return Reason == "" ? why : why + " " + Reason;
	}

	public JsonObject Write()
	{
		var data = new JsonObject();
		data["mode"] = JsonValue.Create( Mode );
		data["reason"] = JsonValue.Create( Reason );
		data["whitelist"] = SuperuserJson.TextArray( _listed );
		return data;
	}

	/// <summary>Reads a saved gate; throws on anything malformed.</summary>
	public static SuperuserPlayerCommandsGate Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "mode,reason,whitelist", "gate" );
		var gate = new SuperuserPlayerCommandsGate();
		gate.SetMode( SuperuserJson.Text( data, "mode", 16, "gate" ), SuperuserJson.Text( data, "reason", MaximumReasonLength, "gate" ) );
		foreach ( var id in SuperuserJson.Texts( data, "whitelist", MaximumListed, 20, "gate" ) )
			if ( !gate.List( id ) ) throw new Exception( $"gate: {id} is listed twice." );
		return gate;
	}
}

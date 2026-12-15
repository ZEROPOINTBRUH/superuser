/// <summary>
/// Engine-free punishment helpers shared by the host menu lists and the Bans/Players UI: visibility (<see cref="SeesBans"/>,
/// <see cref="SeesGags"/>), own-ban lift and amend checks, restriction search matching, edit serialization/formatting,
/// and /amend command line construction.
/// </summary>
public static class SuperuserModerationMenu
{
	const int MostLineLength = 512;

	/// <summary>Whether <paramref name="actor"/> may see bans in force: history, ban, unban or unban.own.</summary>
	public static bool SeesBans( SuperuserRankResolver resolver, string actor )
	{
		if ( resolver is null ) return false;
		return resolver.Explain( actor, SuperuserPermissions.History ).IsAllowed
			|| resolver.Explain( actor, SuperuserPermissions.Ban ).IsAllowed
			|| resolver.Explain( actor, SuperuserPermissions.Unban ).IsAllowed
			|| resolver.Explain( actor, SuperuserPermissions.UnbanOwn ).IsAllowed;
	}

	/// <summary>Whether <paramref name="actor"/> may see gags in force: history, gag or ungag.</summary>
	public static bool SeesGags( SuperuserRankResolver resolver, string actor )
	{
		if ( resolver is null ) return false;
		return resolver.Explain( actor, SuperuserPermissions.History ).IsAllowed
			|| resolver.Explain( actor, SuperuserPermissions.Gag ).IsAllowed
			|| resolver.Explain( actor, SuperuserPermissions.Ungag ).IsAllowed;
	}

	/// <summary>
	/// The permission key that lets <paramref name="actor"/> unban <paramref name="ban"/> (<see cref="SuperuserPermissions.Unban"/>
	/// or <see cref="SuperuserPermissions.UnbanOwn"/> for a non-policy ban they issued); "" when neither applies.
	/// </summary>
	public static string CanUnban( SuperuserRankResolver resolver, string actor, SuperuserModerationRecord ban )
	{
		if ( resolver is null || ban is null ) return "";
		if ( resolver.Explain( actor, SuperuserPermissions.Unban ).IsAllowed ) return SuperuserPermissions.Unban;
		if ( resolver.Explain( actor, SuperuserPermissions.UnbanOwn ).IsAllowed && ban.Actor == actor && !ban.Policy )
			return SuperuserPermissions.UnbanOwn;
		return "";
	}

	/// <summary>
	/// Whether <paramref name="search"/> ("" matches all, any case) matches the target name/Steam ID, punishment ID
	/// (with or without a leading '#'), reason, or issuer name/Steam ID.
	/// </summary>
	public static bool MatchesRestriction( string search, SuperuserModerationRecord record, string targetName, string actorName )
	{
		if ( string.IsNullOrEmpty( search ) ) return true;
		if ( record is null ) return false;
		var lower = search.ToLowerInvariant();
		if ( ContainsLower( targetName, lower ) || (record.Target ?? "").Contains( lower ) ) return true;
		if ( ContainsLower( record.Reason, lower ) ) return true;
		if ( ContainsLower( actorName, lower ) || (record.Actor ?? "").Contains( lower ) ) return true;
		var idQuery = lower.StartsWith( "#" ) ? lower.Substring( 1 ) : lower;
		return idQuery != "" && ContainsLower( record.Id, idQuery );
	}

	/// <summary>
	/// The menu record state: "active", "expired" or "revoked" for restrictions, "revoked" for lifted warnings, "" otherwise.
	/// </summary>
	public static string RecordState( SuperuserModerationRecord record, long now )
	{
		if ( record is null ) return "";
		var revoked = record.IsRevoked && (record.IsRestriction || record.Kind == SuperuserModerationKind.Warn);
		if ( revoked ) return SuperuserModerationRecord.RevokedStatus;
		if ( !record.IsRestriction ) return "";
		return record.IsActive( now ) ? SuperuserModerationRecord.ActiveStatus : SuperuserModerationRecord.ExpiredStatus;
	}

	/// <summary>Writes shortId, ip, policy and edits onto a restriction or history JSON object.</summary>
	public static void WritePunishmentMeta( JsonObject json, SuperuserModerationRecord record, JsonArray edits )
	{
		json["shortId"] = JsonValue.Create( record.ShortId );
		json["ip"] = JsonValue.Create( record.Ip != "" );
		json["policy"] = JsonValue.Create( record.Policy );
		json["edits"] = edits ?? new JsonArray();
	}

	/// <summary>One moderation edit serialized for the menu: { field, from, to, actorName, at } (at: UTC ticks).</summary>
	public static JsonObject EditJson( SuperuserModerationEdit edit, string actorName )
	{
		var json = new JsonObject();
		json["field"] = JsonValue.Create( edit.Field );
		json["from"] = JsonValue.Create( edit.From );
		json["to"] = JsonValue.Create( edit.To );
		json["actorName"] = JsonValue.Create( actorName ?? "" );
		json["at"] = JsonValue.Create( edit.Time <= 0 ? 0L : SuperuserUtc.ToDateTime( edit.Time ).Ticks );
		return json;
	}

	/// <summary>
	/// Builds "amend &lt;shortId&gt; length|reason &lt;value&gt;" on one line, with control characters stripped and the value
	/// capped to <see cref="SuperuserModerationRecord.MaximumReasonLength"/>. Returns "" when any argument is invalid.
	/// </summary>
	public static string AmendLine( string shortId, string field, string value )
	{
		if ( field != "length" && field != "reason" ) return "";
		var id = OneLine( shortId ).Trim();
		if ( id.StartsWith( "#" ) ) id = id.Substring( 1 );
		if ( id == "" || id.Contains( " " ) ) return "";
		var clean = OneLine( value ).Trim();
		if ( clean.Length > SuperuserModerationRecord.MaximumReasonLength )
			clean = clean.Substring( 0, SuperuserModerationRecord.MaximumReasonLength ).Trim();
		if ( clean == "" ) return "";
		return "amend " + id + " " + field + " " + clean;
	}

	/// <summary>Human-readable edit line for UI detail and tooltips: "Edited by X: reason ..." or "Edited by X: length ...".</summary>
	public static string FormatEdit( string field, string from, string to, string actorName )
	{
		var who = string.IsNullOrEmpty( actorName ) ? "Server" : actorName;
		if ( field == SuperuserModerationEdit.ExpiresField )
			return $"Edited by {who}: length {FormatEnd( from )} → {FormatEnd( to )}";
		return $"Edited by {who}: reason \"{from ?? ""}\" → \"{to ?? ""}\"";
	}

	/// <summary>Why the current staff member cannot lift a restriction ("" when they can).</summary>
	public static string LiftRefusal( bool isBan, bool hasAny, bool hasOwn, bool policy, string actorSteamId, string selfSteamId )
	{
		if ( hasAny ) return "";
		if ( !isBan ) return "You can't lift gags.";
		if ( !hasOwn ) return "You can't lift bans.";
		if ( policy ) return $"Made by the warning policy; lifting it needs {SuperuserPermissions.Unban}.";
		if ( !string.IsNullOrEmpty( selfSteamId ) && actorSteamId == selfSteamId ) return "";
		return "You can only lift bans you made.";
	}

	/// <summary>Why the current staff member cannot amend a restriction ("" when they can).</summary>
	public static string AmendRefusal( bool isBan, bool hasAny, bool hasOwn, bool hasKind, bool policy, string actorSteamId, string selfSteamId, int editCount )
	{
		if ( !hasAny && !hasOwn ) return "You can't edit punishments.";
		if ( !hasAny )
		{
			if ( policy ) return $"Made by the warning policy; editing it needs {SuperuserPermissions.Amend}.";
			if ( string.IsNullOrEmpty( selfSteamId ) || actorSteamId != selfSteamId ) return "You can only edit punishments you made.";
		}
		if ( !hasKind ) return isBan ? $"Editing a ban needs {SuperuserPermissions.Ban} too." : $"Editing a gag needs {SuperuserPermissions.Gag} too.";
		if ( editCount >= SuperuserModerationRecord.MaximumEdits )
			return $"This punishment reached the edit limit ({SuperuserModerationRecord.MaximumEdits}).";
		return "";
	}

	static string FormatEnd( string text )
	{
		if ( text == "0" ) return "permanent";
		if ( string.IsNullOrEmpty( text ) || text.Length > 12 || !SuperuserSteamId.IsDigits( text ) ) return text ?? "";
		long seconds = 0;
		for ( var i = 0; i < text.Length && i < 12; i++ ) seconds = seconds * 10 + (text[i] - '0');
		return seconds > 0 && seconds <= SuperuserUtc.MaximumSeconds ? SuperuserUtc.Text( seconds ) : text;
	}

	static bool ContainsLower( string value, string lowerNeedle ) => (value ?? "").ToLowerInvariant().Contains( lowerNeedle );

	static string OneLine( string text )
	{
		if ( string.IsNullOrEmpty( text ) ) return "";
		var length = Math.Min( text.Length, MostLineLength );
		var clean = new StringBuilder();
		for ( var i = 0; i < length; i++ ) clean.Append( char.IsControl( text[i] ) ? ' ' : text[i] );
		return clean.ToString();
	}
}

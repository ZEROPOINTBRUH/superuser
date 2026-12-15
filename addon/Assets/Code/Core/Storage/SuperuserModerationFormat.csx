/// <summary>
/// The moderation data (kind "moderation", schema 4): a manifest whose "records" and "tallies" lists are sharded
/// (<see cref="SuperuserShardedFile"/>). A record: {"id","kind","target","actor","reason","template","points",
/// "created","expires","revoked","revokedBy","revokeReason","ip","ipRank","policy","edits"}, where "ip" is an IP ban's
/// address hash ("" for none), "ipRank" its author's immunity then (0 without an address), "policy" 1 for a ban or gag
/// the warning policy made, and "edits" its changes, oldest first ({"id","time","actor","field","from","to"}); a tally:
/// {"id","target","template","points","created"}; both oldest first. Schema 3 records had none of the last four and
/// still read. Schemas 1 and 2 were one file, {"records":[…],"tallies":[…]} (schema 1 without tallies, tallies without
/// ids), read by <see cref="SuperuserModerationReader"/> and saved sharded. An archive file holds {"records":[…]}. Times
/// are UTC Unix seconds, so an expiry reads back exactly as it was made. Reading throws an Exception naming the bad record.
/// </summary>
public static class SuperuserModerationFormat
{
	public const string Kind = "moderation";
	public const int Schema = 4;

	/// <summary>The first schema kept as a manifest and shards.</summary>
	public const int FirstSharded = 3;

	/// <summary>The sharded lists, in the order they load.</summary>
	public const string Lists = "records,tallies";

	const string OldFields = "id,kind,target,actor,reason,template,points,created,expires,revoked,revokedBy,revokeReason";
	const string Fields = "id,kind,target,actor,reason,template,points,created,expires,revoked,revokedBy,revokeReason,ip,ipRank,policy,edits";
	const int OldFieldCount = 12;
	const string EditFields = "id,time,actor,field,from,to";
	const string TallyFields = "id,target,template,points,created";
	const string OldTallyFields = "target,template,points,created";

	/// <summary>The whole ledger in one file as schema 2 had it (to make old files in tests).</summary>
	public static JsonObject WriteSingle( SuperuserModerationLedger ledger )
	{
		var data = WriteRecords( ledger.All() );
		var tallies = new JsonArray();
		foreach ( var tally in ledger.Tallies() )
		{
			var json = SuperuserJson.Parse( TallyText( tally ) );
			json.Remove( "id" );
			tallies.Add( json );
		}

		data["tallies"] = tallies;
		return data;
	}

	/// <summary>An archive file with its records left to <see cref="SuperuserStagedText"/>.</summary>
	public static JsonObject ArchiveOutline()
	{
		var data = new JsonObject();
		data["records"] = JsonValue.Create( SuperuserStagedText.Marker );
		return data;
	}

	/// <summary>An archive file: just these records (<see cref="SuperuserModerationLedger.PendingPruned"/>).</summary>
	public static JsonObject WriteRecords( List<SuperuserModerationRecord> list )
	{
		var records = new JsonArray();
		foreach ( var record in list ) records.Add( WriteRecord( record ) );
		var data = new JsonObject();
		data["records"] = records;
		return data;
	}

	/// <summary>One record as the file holds it, for <see cref="SuperuserStagedText"/>.</summary>
	public static string RecordText( SuperuserModerationRecord record ) => WriteRecord( record ).ToJsonString();

	static JsonObject WriteRecord( SuperuserModerationRecord record )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( record.Id );
		json["kind"] = JsonValue.Create( KindName( record.Kind ) );
		json["target"] = JsonValue.Create( record.Target );
		json["actor"] = JsonValue.Create( record.Actor );
		json["reason"] = JsonValue.Create( record.Reason );
		json["template"] = JsonValue.Create( record.Template );
		json["points"] = JsonValue.Create( record.Points );
		json["created"] = JsonValue.Create( record.Created );
		json["expires"] = JsonValue.Create( record.Expires );
		json["revoked"] = JsonValue.Create( record.Revoked );
		json["revokedBy"] = JsonValue.Create( record.RevokedBy );
		json["revokeReason"] = JsonValue.Create( record.RevokeReason );
		json["ip"] = JsonValue.Create( record.Ip );
		json["ipRank"] = JsonValue.Create( record.IpRank );
		json["policy"] = JsonValue.Create( record.Policy ? 1 : 0 );
		var edits = new JsonArray();
		foreach ( var edit in record.Edits() ) edits.Add( WriteEdit( edit ) );
		json["edits"] = edits;
		return json;
	}

	/// <summary>One change of a record, as the record and the journal hold it.</summary>
	public static JsonObject WriteEdit( SuperuserModerationEdit edit )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( edit.Id );
		json["time"] = JsonValue.Create( edit.Time );
		json["actor"] = JsonValue.Create( edit.Actor );
		json["field"] = JsonValue.Create( edit.Field );
		json["from"] = JsonValue.Create( edit.From );
		json["to"] = JsonValue.Create( edit.To );
		return json;
	}

	/// <summary>Reads one change; throws naming what is wrong.</summary>
	public static SuperuserModerationEdit ReadEdit( JsonObject json, string where )
	{
		var length = SuperuserModerationRecord.MaximumReasonLength;
		SuperuserJson.Fields( json, EditFields, where );
		var edit = new SuperuserModerationEdit( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ),
			SuperuserJson.Long( json, "time", where ), SuperuserJson.Text( json, "actor", length, where ), SuperuserJson.Text( json, "field", SuperuserKey.MaximumLength, where ),
			SuperuserJson.Text( json, "from", length, where ), SuperuserJson.Text( json, "to", length, where ) );
		var problem = edit.Problem();
		if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
		return edit;
	}

	/// <summary>One tally as a shard holds it.</summary>
	public static string TallyText( SuperuserModerationTally tally )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( tally.Id );
		json["target"] = JsonValue.Create( tally.Target );
		json["template"] = JsonValue.Create( tally.Template );
		json["points"] = JsonValue.Create( tally.Points );
		json["created"] = JsonValue.Create( tally.Created );
		return json.ToJsonString();
	}

	/// <summary>Reads one record of the file (see <see cref="SuperuserModerationReader"/>); throws naming the bad field.</summary>
	public static SuperuserModerationRecord ReadRecord( JsonObject json, string where )
	{
		var textLength = SuperuserModerationRecord.MaximumReasonLength;
		var current = json.Count > OldFieldCount;
		SuperuserJson.Fields( json, current ? Fields : OldFields, where );
		var record = new SuperuserModerationRecord( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ),
			KindOf( SuperuserJson.Text( json, "kind", textLength, where ), where ),
			SuperuserJson.Text( json, "target", textLength, where ), SuperuserJson.Text( json, "actor", textLength, where ),
			SuperuserJson.Text( json, "reason", textLength, where ),
			SuperuserJson.Long( json, "created", where ), SuperuserJson.Long( json, "expires", where ) );

		var points = SuperuserJson.Long( json, "points", where );
		if ( points < 0 || points > SuperuserModerationRecord.MaximumPoints ) throw new Exception( $"{where}: points must be 0-{SuperuserModerationRecord.MaximumPoints}." );
		var template = SuperuserJson.Text( json, "template", SuperuserKey.MaximumLength, where );
		var revoked = SuperuserJson.Long( json, "revoked", where );
		var revokedBy = SuperuserJson.Text( json, "revokedBy", textLength, where );
		var revokeReason = SuperuserJson.Text( json, "revokeReason", textLength, where );
		try
		{
			record.Classify( template, (int)points );
			if ( revoked != 0 ) record.Revoke( revokedBy, revokeReason, revoked );
			if ( current ) ReadAdditions( record, json, where );
		}
		catch ( Exception e )
		{
			throw new Exception( e.Message.StartsWith( where ) ? e.Message : $"{where}: {e.Message}" );
		}

		return record;
	}

	// Schema 4: the IP ban's address hash and its author's rank, the policy mark, and the record's changes
	static void ReadAdditions( SuperuserModerationRecord record, JsonObject json, string where )
	{
		var ip = SuperuserJson.Text( json, "ip", SuperuserNetworkHash.HexLength, where );
		var rank = SuperuserJson.Long( json, "ipRank", where );
		if ( rank < 0 || rank > SuperuserRankResolver.ConsoleImmunity || (ip == "" && rank != 0) ) throw new Exception( $"{where}: 'ipRank' is out of range." );
		if ( ip != "" ) record.BanAddress( ip, (int)rank );
		var policy = SuperuserJson.Long( json, "policy", where );
		if ( policy != 0 && policy != 1 ) throw new Exception( $"{where}: 'policy' must be 0 or 1." );
		if ( policy == 1 ) record.MarkPolicy();
		var edits = SuperuserJson.Array( json, "edits", SuperuserModerationRecord.MaximumEdits, where );
		for ( var i = 0; i < edits.Count; i++ )
		{
			var at = $"{where} change {i + 1}";
			record.RestoreEdit( ReadEdit( SuperuserJson.Item( edits, i, at ), at ) );
		}
	}

	/// <summary>
	/// Reads one tally; throws naming the bad field. A tally from a single file (schema 2) has no id: it gets
	/// <c>oldId</c> (unique among that file's tallies).
	/// </summary>
	public static SuperuserModerationTally ReadTally( JsonObject json, string where, string oldId )
	{
		SuperuserJson.Fields( json, oldId is null ? TallyFields : OldTallyFields, where );
		var points = SuperuserJson.Long( json, "points", where );
		if ( points < 0 || points > SuperuserModerationRecord.MaximumPoints ) throw new Exception( $"{where}: points must be 0-{SuperuserModerationRecord.MaximumPoints}." );
		var id = oldId ?? SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where );
		return new SuperuserModerationTally( id, SuperuserJson.Text( json, "target", SuperuserKey.MaximumLength, where ),
			SuperuserJson.Text( json, "template", SuperuserKey.MaximumLength, where ), (int)points, SuperuserJson.Long( json, "created", where ) );
	}

	public static string KindName( SuperuserModerationKind kind )
	{
		switch ( kind )
		{
			case SuperuserModerationKind.Ban: return "ban";
			case SuperuserModerationKind.VoiceGag: return "gag";
			case SuperuserModerationKind.Warn: return "warn";
			case SuperuserModerationKind.Note: return "note";
		}

		return "kick";
	}

	public static SuperuserModerationKind KindOf( string name, string where )
	{
		switch ( name )
		{
			case "ban": return SuperuserModerationKind.Ban;
			case "gag": return SuperuserModerationKind.VoiceGag;
			case "warn": return SuperuserModerationKind.Warn;
			case "note": return SuperuserModerationKind.Note;
			case "kick": return SuperuserModerationKind.Kick;
		}

		throw new Exception( $"{where}: unknown kind '{name}'." );
	}
}

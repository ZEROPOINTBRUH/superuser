/// <summary>
/// Journal changes to moderation records already made, as the journal holds them (JSON with a "type"): "amend" (a
/// record's reason or end changed: {"record","edit":{…}} in <see cref="SuperuserModerationFormat.WriteEdit"/>),
/// "revoke" (one record lifted by its id: {"record","actor","reason","time"}) and "rollback" (every step of a staff
/// rollback in one change: {"id","staff","actor","since","steps":[…]}, each step an "amend", a "revoke" or a "record"
/// (a lifted ban or gag put back as a new record: {"record":{…}})). Applying one again changes nothing more, so a
/// replay is safe; a rollback step that no longer fits (the record was pruned, or changed since) is skipped.
/// </summary>
public static class SuperuserModerationChanges
{
	public const string AmendType = "amend";
	public const string RevokeType = "revoke";
	public const string RollbackType = "rollback";
	public const string RecordType = "record";

	/// <summary>Steps one rollback holds; a bigger one is done in several.</summary>
	public const int MaximumSteps = 500;

	/// <summary>Whether the journal type is one of these (a "record" only as a rollback's step).</summary>
	public static bool Owns( string type ) => type == AmendType || type == RevokeType || type == RollbackType;

	public static JsonObject Amend( string recordId, SuperuserModerationEdit edit )
	{
		var json = Typed( AmendType );
		json["record"] = JsonValue.Create( recordId ?? "" );
		json["edit"] = SuperuserModerationFormat.WriteEdit( edit );
		return json;
	}

	public static JsonObject Revoke( string recordId, string actor, string reason, long time )
	{
		var json = Typed( RevokeType );
		json["record"] = JsonValue.Create( recordId ?? "" );
		json["actor"] = JsonValue.Create( actor ?? "" );
		json["reason"] = JsonValue.Create( reason ?? "" );
		json["time"] = JsonValue.Create( time );
		return json;
	}

	/// <summary>A rollback step that adds a record (a lifted restriction put back).</summary>
	public static JsonObject Reinstate( SuperuserModerationRecord record )
	{
		var json = Typed( RecordType );
		json["record"] = SuperuserJson.Parse( SuperuserModerationFormat.RecordText( record ) );
		return json;
	}

	/// <summary>Undoing <c>staff</c>'s actions since <c>since</c>, by <c>actor</c>: the steps in the order they apply.</summary>
	public static JsonObject Rollback( string id, string staff, string actor, long since, List<JsonObject> steps )
	{
		var json = Typed( RollbackType );
		json["id"] = JsonValue.Create( id ?? "" );
		json["staff"] = JsonValue.Create( staff ?? "" );
		json["actor"] = JsonValue.Create( actor ?? "" );
		json["since"] = JsonValue.Create( since );
		var list = new JsonArray();
		foreach ( var step in steps ) list.Add( step.DeepClone() );
		json["steps"] = list;
		return json;
	}

	/// <summary>Checks a change read from the journal (throws naming what is wrong) and returns a copy.</summary>
	public static JsonObject Read( JsonObject json, string where )
	{
		var type = Type( json, where );
		if ( type != RollbackType ) ReadStep( json, type, where );
		else
		{
			SuperuserJson.Fields( json, "type,id,staff,actor,since,steps", where );
			if ( !SuperuserModerationRecord.IsId( SuperuserJson.Text( json, "id", SuperuserModerationRecord.MaximumIdLength, where ) ) ) throw new Exception( $"{where}: the rollback id is malformed." );
			Actor( json, "staff", where );
			Actor( json, "actor", where );
			SuperuserJson.Long( json, "since", where );
			var steps = SuperuserJson.Array( json, "steps", MaximumSteps, where );
			for ( var i = 0; i < steps.Count; i++ )
			{
				var at = $"{where} step {i + 1}";
				var step = SuperuserJson.Item( steps, i, at );
				var kind = Type( step, at );
				if ( kind == RollbackType ) throw new Exception( $"{at}: a rollback can't hold another." );
				ReadStep( step, kind, at );
			}
		}

		return (JsonObject)json.DeepClone();
	}

	static void ReadStep( JsonObject json, string type, string where )
	{
		if ( type == AmendType )
		{
			SuperuserJson.Fields( json, "type,record,edit", where );
			RecordId( json, where );
			SuperuserModerationFormat.ReadEdit( SuperuserJson.Object( json, "edit", where ), where );
		}
		else if ( type == RevokeType )
		{
			SuperuserJson.Fields( json, "type,record,actor,reason,time", where );
			RecordId( json, where );
			Actor( json, "actor", where );
			if ( !SuperuserModerationRecord.IsReason( SuperuserJson.Text( json, "reason", SuperuserModerationRecord.MaximumReasonLength, where ) ) )
				throw new Exception( $"{where}: the reason is missing or malformed." );
			SuperuserJson.Long( json, "time", where );
		}
		else if ( type == RecordType )
		{
			SuperuserJson.Fields( json, "type,record", where );
			var record = SuperuserModerationFormat.ReadRecord( SuperuserJson.Object( json, "record", where ), where );
			var problem = record.Problem();
			if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
		}
		else throw new Exception( $"{where}: unknown moderation change '{type}'." );
	}

	/// <summary>Why the change can't be applied now, or null; changes nothing. A rollback needs a step at least.</summary>
	public static string Check( JsonObject change, SuperuserData data )
	{
		var problem = data.WriteProblem( SuperuserModerationFormat.Kind );
		if ( problem is not null ) return problem;
		var type = Type( change, "change" );
		if ( type == RollbackType ) return SuperuserJson.Array( change, "steps", MaximumSteps, "change" ).Count > 0 ? null : "There is nothing to roll back.";
		if ( type == RevokeType ) return data.Ledger.CheckRevoke( Text( change, "record" ), Text( change, "actor" ), Text( change, "reason" ) );
		var record = data.Ledger.ById( Text( change, "record" ) );
		if ( record is null ) return $"No punishment in the history has the ID {Text( change, "record" )}.";
		var edit = SuperuserModerationFormat.ReadEdit( SuperuserJson.Object( change, "edit", "change" ), "change" );
		if ( record.HasEdit( edit.Id ) ) return "That change was already made.";
		var now = edit.IsExpires ? record.Expires.ToString() : record.Reason;
		return edit.From == now ? null : "It changed since; look again.";
	}

	/// <summary>Makes the change and marks the moderation for saving. Null when done or already in place, else why not.</summary>
	public static string Apply( JsonObject change, SuperuserData data, long now )
	{
		var type = Type( change, "change" );
		if ( type != RollbackType ) return Step( change, type, data, now );
		var steps = SuperuserJson.Array( change, "steps", MaximumSteps, "change" );
		for ( var i = 0; i < steps.Count; i++ )
		{
			var step = SuperuserJson.Item( steps, i, "change" );
			// A step that no longer fits is left out: the rest of the rollback still happens
			Step( step, Type( step, "change" ), data, now );
		}

		return null;
	}

	/// <summary>How many of a rollback's steps are in place in the ledger (after it was applied).</summary>
	public static int Landed( JsonObject change, SuperuserModerationLedger ledger )
	{
		var steps = SuperuserJson.Array( change, "steps", MaximumSteps, "change" );
		var landed = 0;
		for ( var i = 0; i < steps.Count; i++ )
		{
			var step = SuperuserJson.Item( steps, i, "change" );
			var type = Type( step, "change" );
			if ( type == RecordType )
			{
				if ( ledger.ById( Text( SuperuserJson.Object( step, "record", "change" ), "id" ) ) is not null ) landed++;
				continue;
			}

			var record = ledger.ById( Text( step, "record" ) );
			if ( record is null ) continue;
			if ( type == RevokeType ? record.IsRevoked : record.HasEdit( Text( SuperuserJson.Object( step, "edit", "change" ), "id" ) ) ) landed++;
		}

		return landed;
	}

	static string Step( JsonObject step, string type, SuperuserData data, long now )
	{
		string problem;
		if ( type == RecordType )
		{
			var record = SuperuserModerationFormat.ReadRecord( SuperuserJson.Object( step, "record", "change" ), "change" );
			if ( data.Ledger.Contains( record.Id ) ) return null;
			// A ban or gag put back never hides one of that kind in force (made after the preview): left out. Judged at the
			// record's own time, so a replay decides the same way
			if ( record.IsRestriction && data.Ledger.Active( record.Target, record.Kind, record.Created ) is not null )
				return $"{record.Target} has a {SuperuserModerationFormat.KindName( record.Kind )} in force already.";
			return SuperuserJournalChange.Record( record ).Apply( data, now );
		}

		if ( type == RevokeType )
			problem = data.Ledger.Revoke( Text( step, "record" ), Text( step, "actor" ), Text( step, "reason" ), SuperuserJson.Long( step, "time", "change" ) );
		else
			problem = data.Ledger.Amend( Text( step, "record" ), SuperuserModerationFormat.ReadEdit( SuperuserJson.Object( step, "edit", "change" ), "change" ) );
		if ( problem is null ) data.MarkModeration();
		return problem;
	}

	static string Type( JsonObject json, string where ) => SuperuserJson.Text( json, "type", SuperuserKey.MaximumLength, where );

	static string Text( JsonObject json, string name ) => SuperuserJson.Text( json, name, SuperuserModerationRecord.MaximumReasonLength, "change" );

	static void RecordId( JsonObject json, string where )
	{
		if ( !SuperuserModerationRecord.IsId( SuperuserJson.Text( json, "record", SuperuserModerationRecord.MaximumIdLength, where ) ) )
			throw new Exception( $"{where}: the record id is malformed." );
	}

	static void Actor( JsonObject json, string name, string where )
	{
		var id = SuperuserJson.Text( json, name, SuperuserKey.MaximumLength, where );
		if ( id != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( id ) ) throw new Exception( $"{where}: '{name}' isn't a Steam ID or the console." );
	}

	static JsonObject Typed( string type )
	{
		var json = new JsonObject();
		json["type"] = JsonValue.Create( type );
		return json;
	}
}

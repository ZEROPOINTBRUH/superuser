/// <summary>
/// An audit file's data (kind "audit", schema 1). One UTC day is one or more files (superuser/audit/2026-12-05.json,
/// then 2026-12-05.1.json, ... once a file holds <see cref="MaximumEntriesPerFile"/>):
/// {"day":"2026-12-05","entries":[{"id","stage","time","actor","actorName","command","arguments","targets","outcome","message"}]}.
/// Entries are only ever appended; each must fall on the file's day.
/// </summary>
public static class SuperuserAuditFormat
{
	public const string Kind = "audit";
	public const int Schema = 1;
	public const int MaximumEntriesPerFile = 1000;

	/// <summary>
	/// Parts per day: past this the day's log is full and the adapter must say so to staff. A part also rolls over at
	/// <see cref="SuperuserAuditLog.MaximumPartChars"/>, so this holds ~100,000 refusals at their longest.
	/// </summary>
	public const int MaximumPartsPerDay = 1000;

	/// <summary>Days of audit log kept by default (the owners' audit.retention_days setting): older days' files are deleted (see <see cref="SuperuserDayParts.Prune"/>).</summary>
	public const int KeptDays = 180;
	public const int MinimumKeptDays = 7;
	public const int MaximumKeptDays = 3650;

	const string Fields = "id,stage,time,actor,actorName,command,arguments,targets,outcome,message";

	/// <summary>
	/// The file's data. Entries are valid by construction (<see cref="SuperuserAuditEntry.Create"/>); this refuses one off
	/// the day or too many for a file, so what is written always reads back.
	/// </summary>
	public static JsonObject Write( string day, List<SuperuserAuditEntry> entries )
	{
		if ( entries.Count > MaximumEntriesPerFile ) throw new Exception( $"An audit file holds at most {MaximumEntriesPerFile} entries; start the next part." );
		var array = new JsonArray();
		for ( var i = 0; i < entries.Count; i++ )
		{
			if ( SuperuserUtc.Day( entries[i].Time ) != day ) throw new Exception( $"Audit entry {i + 1} isn't on {day}." );
			array.Add( WriteEntry( entries[i] ) );
		}

		var data = new JsonObject();
		data["day"] = JsonValue.Create( day );
		data["entries"] = array;
		return data;
	}

	/// <summary>The file's data with its entries left to <see cref="SuperuserStagedText"/> (entries is the last field).</summary>
	public static JsonObject Outline( string day )
	{
		var data = new JsonObject();
		data["day"] = JsonValue.Create( day );
		data["entries"] = JsonValue.Create( SuperuserStagedText.Marker );
		return data;
	}

	/// <summary>Entry number <c>index</c> (from 0) as the file holds it; throws for one off the day or past a file's size, as <see cref="Write"/>.</summary>
	public static string EntryText( string day, SuperuserAuditEntry entry, int index )
	{
		if ( index >= MaximumEntriesPerFile ) throw new Exception( $"An audit file holds at most {MaximumEntriesPerFile} entries; start the next part." );
		if ( SuperuserUtc.Day( entry.Time ) != day ) throw new Exception( $"Audit entry {index + 1} isn't on {day}." );
		return WriteEntry( entry ).ToJsonString();
	}

	/// <summary>Reads one entry (see <see cref="SuperuserAuditReader"/>); throws naming what is wrong.</summary>
	public static SuperuserAuditEntry ReadEntry( JsonObject json, string where )
	{
		var length = SuperuserAuditEntry.MaximumArgumentsLength;
		SuperuserJson.Fields( json, Fields, where );
		var stage = SuperuserJson.Text( json, "stage", length, where );
		if ( stage != "intent" && stage != "outcome" ) throw new Exception( $"{where}: unknown stage '{stage}'." );
		var id = SuperuserJson.Text( json, "id", length, where );
		var time = SuperuserJson.Long( json, "time", where );
		var actor = SuperuserJson.Text( json, "actor", length, where );
		var actorName = SuperuserJson.Text( json, "actorName", length, where );
		var command = SuperuserJson.Text( json, "command", length, where );
		var arguments = SuperuserJson.Text( json, "arguments", length, where );
		var targets = SuperuserJson.Texts( json, "targets", SuperuserAuditEntry.MaximumTargets, length, where );
		var outcome = SuperuserJson.Text( json, "outcome", length, where );
		var message = SuperuserJson.Text( json, "message", length, where );
		try
		{
			var kind = stage == "intent" ? SuperuserAuditStage.Intent : SuperuserAuditStage.Outcome;
			return SuperuserAuditEntry.Restore( id, kind, time, actor, actorName, command, arguments, targets, outcome, message );
		}
		catch ( Exception e )
		{
			throw new Exception( $"{where}: {e.Message}" );
		}
	}

	/// <summary>One entry as the file holds it (see <see cref="ReadEntry"/>).</summary>
	public static JsonObject WriteEntry( SuperuserAuditEntry entry )
	{
		var json = new JsonObject();
		json["id"] = JsonValue.Create( entry.Id );
		json["stage"] = JsonValue.Create( entry.Stage == SuperuserAuditStage.Intent ? "intent" : "outcome" );
		json["time"] = JsonValue.Create( entry.Time );
		json["actor"] = JsonValue.Create( entry.Actor );
		json["actorName"] = JsonValue.Create( entry.ActorName );
		json["command"] = JsonValue.Create( entry.Command );
		json["arguments"] = JsonValue.Create( entry.Arguments );
		json["targets"] = SuperuserJson.TextArray( entry.Targets );
		json["outcome"] = JsonValue.Create( entry.Outcome );
		json["message"] = JsonValue.Create( entry.Message );
		return json;
	}
}

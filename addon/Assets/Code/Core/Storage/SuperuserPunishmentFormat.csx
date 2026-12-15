/// <summary>
/// The punishment settings file's data (kind "punishment", schema 1). Lengths are written as typed (7d, perm):
/// {"templates":[{"id","reason","forgetAfterDays","steps":[step]}],"limits":[{"group","kind","length"}],
///  "warnings":{"expireAfterDays","steps":[{"points","step"}]}}; a step is {"kind","length","points"}.
/// </summary>
public static class SuperuserPunishmentFormat
{
	public const string Kind = "punishment";
	public const int Schema = 1;
	const string StepFields = "kind,length,points";

	public static JsonObject Write( SuperuserPunishmentSettings settings )
	{
		var templates = new JsonArray();
		foreach ( var template in settings.Templates() )
		{
			var json = new JsonObject();
			json["id"] = JsonValue.Create( template.Id );
			json["reason"] = JsonValue.Create( template.Reason );
			json["forgetAfterDays"] = JsonValue.Create( template.ForgetAfterDays );
			var steps = new JsonArray();
			foreach ( var step in template.Steps() ) steps.Add( WriteStep( step ) );
			json["steps"] = steps;
			templates.Add( json );
		}

		var limits = new JsonArray();
		foreach ( var kind in new[] { SuperuserModerationKind.Ban, SuperuserModerationKind.VoiceGag } )
		{
			foreach ( var group in settings.Limits.Groups( kind ) )
			{
				var json = new JsonObject();
				json["group"] = JsonValue.Create( group );
				json["kind"] = JsonValue.Create( SuperuserModerationFormat.KindName( kind ) );
				json["length"] = JsonValue.Create( settings.Limits.Limit( group, kind ).Text() );
				limits.Add( json );
			}
		}

		var escalation = new JsonArray();
		foreach ( var step in settings.Warnings.Steps() )
		{
			var json = new JsonObject();
			json["points"] = JsonValue.Create( step.Threshold );
			json["step"] = WriteStep( step.Punishment );
			escalation.Add( json );
		}

		var warnings = new JsonObject();
		warnings["expireAfterDays"] = JsonValue.Create( settings.Warnings.ExpireAfterDays );
		warnings["steps"] = escalation;

		var data = new JsonObject();
		data["templates"] = templates;
		data["limits"] = limits;
		data["warnings"] = warnings;
		return data;
	}

	public static SuperuserPunishmentSettings Read( JsonObject data )
	{
		SuperuserJson.Fields( data, "templates,limits,warnings", "punishment" );
		var warnings = ReadWarnings( SuperuserJson.Object( data, "warnings", "punishment" ) );
		var settings = new SuperuserPunishmentSettings( ReadLimits( data ), warnings );
		var templates = SuperuserJson.Array( data, "templates", SuperuserPunishmentSettings.MaximumTemplates, "punishment" );
		for ( var i = 0; i < templates.Count; i++ )
		{
			var where = $"punishment template {i + 1}";
			var json = SuperuserJson.Item( templates, i, where );
			SuperuserJson.Fields( json, "id,reason,forgetAfterDays,steps", where );
			var template = new SuperuserPunishmentTemplate( SuperuserJson.Text( json, "id", SuperuserKey.MaximumLength, where ),
				SuperuserJson.Text( json, "reason", SuperuserModerationRecord.MaximumReasonLength, where ),
				(int)Bounded( json, "forgetAfterDays", SuperuserPunishmentTemplate.MaximumForgetDays, where ) );
			var steps = SuperuserJson.Array( json, "steps", SuperuserPunishmentTemplate.MaximumSteps, where );
			for ( var s = 0; s < steps.Count; s++ ) template.Then( ReadStep( SuperuserJson.Item( steps, s, where ), $"{where} step {s + 1}" ) );
			settings.AddTemplate( template );
		}

		return settings;
	}

	static SuperuserRankLimits ReadLimits( JsonObject data )
	{
		var limits = new SuperuserRankLimits();
		var array = SuperuserJson.Array( data, "limits", SuperuserRankLimits.MaximumLimits, "punishment" );
		for ( var i = 0; i < array.Count; i++ )
		{
			var where = $"punishment limit {i + 1}";
			var json = SuperuserJson.Item( array, i, where );
			SuperuserJson.Fields( json, "group,kind,length", where );
			var kind = KindOf( SuperuserJson.Text( json, "kind", SuperuserKey.MaximumLength, where ), where );
			limits.Set( SuperuserJson.Text( json, "group", SuperuserKey.MaximumLength, where ), kind, Length( json, where ) );
		}

		return limits;
	}

	static SuperuserWarningPolicy ReadWarnings( JsonObject json )
	{
		const string where = "punishment warnings";
		SuperuserJson.Fields( json, "expireAfterDays,steps", where );
		var policy = new SuperuserWarningPolicy( (int)Bounded( json, "expireAfterDays", SuperuserWarningPolicy.MaximumExpireDays, where ) );
		var steps = SuperuserJson.Array( json, "steps", SuperuserWarningPolicy.MaximumSteps, where );
		for ( var i = 0; i < steps.Count; i++ )
		{
			var step = SuperuserJson.Item( steps, i, where );
			SuperuserJson.Fields( step, "points,step", $"{where} step {i + 1}" );
			var threshold = (int)Bounded( step, "points", SuperuserWarningPolicy.MaximumThreshold, $"{where} step {i + 1}" );
			policy.At( new SuperuserEscalationStep( threshold, ReadStep( SuperuserJson.Object( step, "step", where ), $"{where} step {i + 1}" ) ) );
		}

		return policy;
	}

	static JsonObject WriteStep( SuperuserPunishmentStep step )
	{
		var json = new JsonObject();
		json["kind"] = JsonValue.Create( SuperuserModerationFormat.KindName( step.Kind ) );
		json["length"] = JsonValue.Create( step.Duration is null ? "" : step.Duration.Text() );
		json["points"] = JsonValue.Create( step.Points );
		return json;
	}

	static SuperuserPunishmentStep ReadStep( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, StepFields, where );
		var name = SuperuserJson.Text( json, "kind", SuperuserKey.MaximumLength, where );
		if ( name == "kick" ) return SuperuserPunishmentStep.Kick();
		if ( name == "warn" ) return SuperuserPunishmentStep.Warn( (int)Bounded( json, "points", SuperuserModerationRecord.MaximumPoints, where ) );
		return SuperuserPunishmentStep.Restrict( KindOf( name, where ), Length( json, where ) );
	}

	static SuperuserModerationKind KindOf( string name, string where )
	{
		if ( name == "ban" ) return SuperuserModerationKind.Ban;
		if ( name == "gag" ) return SuperuserModerationKind.VoiceGag;
		throw new Exception( $"{where}: kind must be ban, gag, warn or kick, not '{name}'." );
	}

	static SuperuserDuration Length( JsonObject json, string where )
	{
		var length = SuperuserDuration.Parse( SuperuserJson.Text( json, "length", SuperuserKey.MaximumLength, where ) );
		if ( length is null ) throw new Exception( $"{where}: length must be like 30m, 2h, 7d or perm." );
		return length;
	}

	static long Bounded( JsonObject json, string name, long maximum, string where )
	{
		var value = SuperuserJson.Long( json, name, where );
		if ( value < 0 || value > maximum ) throw new Exception( $"{where}: '{name}' must be 0-{maximum}." );
		return value;
	}
}

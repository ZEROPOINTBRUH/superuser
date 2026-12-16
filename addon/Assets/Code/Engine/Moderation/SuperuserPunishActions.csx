/// <summary>
/// Punishment templates on the host: /punish applies a template's next ladder step (within the caller's rank limits,
/// with the step's own permission, warnings adding points that may escalate), /punishments lists the rules, and
/// /punishment lets owners change rank limits, warning-points expiry and escalation (journaled, with Undo).
/// </summary>
public static class SuperuserPunishActions
{
	public static SuperuserCommandResult Punish( SuperuserHostState state, SuperuserHost host, string actor, SuperuserArguments arguments )
	{
		var target = arguments.Player( "target" );
		var settings = state.Data.Punishment;
		var id = arguments.Text( "template" ).Trim().ToLowerInvariant();
		var template = settings.Template( id );
		if ( template is null ) return SuperuserCommandResult.Refused( "invalid", $"There is no template '{id}'. Templates: {TemplateList( settings )}." );
		var now = SuperuserHostState.Now();
		var decision = SuperuserPunishmentRules.FromTemplate( settings, id, state.Resolver, actor, state.Data.Ledger, target, now );
		// The step's own permission first: a rank that can't ban at all is told that, not its length limit
		var step = decision.Step ?? (decision.Offence > 0 ? template.StepFor( decision.Offence ) : null);
		var permission = step is null ? "" : Permission( step.Kind );
		if ( step is not null && !state.Has( actor, permission ) )
			return SuperuserCommandResult.Refused( "denied", $"{SuperuserPunishmentRules.Ordinal( decision.Offence )} offence of '{template.Reason}': {step.Text()}. Your rank lacks {permission}." );
		if ( !decision.IsAllowed ) return SuperuserCommandResult.Refused( "denied", decision.Reason );
		var adapter = host.Adapter;
		if ( step.Kind == SuperuserModerationKind.VoiceGag && (adapter is null || !adapter.CanGag()) )
			return SuperuserCommandResult.Refused( "unsupported", "This game has no voice gag Superuser can enforce." );

		var note = arguments.Has( "note" ) ? arguments.Text( "note" ).Trim() : "";
		var reason = Fit( note == "" ? template.Reason : $"{template.Reason}: {note}" );
		var applied = step.Kind == SuperuserModerationKind.Warn
			? SuperuserModerationActions.WarnFor( state, host, actor, target, reason, template.Id, step.Points )
			: SuperuserModerationActions.Apply( state, host, actor, target, step, reason, template.Id );
		var message = decision.Reason + "\n" + applied.Message;
		if ( applied.Outcome != "success" ) return new SuperuserCommandResult( applied.Outcome, message );
		if ( step.Kind == SuperuserModerationKind.Ban ) return SuperuserCommandResult.Undoable( message, $"unban {target} Undo of /punish {id}" );
		if ( step.Kind == SuperuserModerationKind.VoiceGag ) return SuperuserCommandResult.Undoable( message, $"ungag {target} Undo of /punish {id}" );
		return SuperuserCommandResult.Success( message );
	}

	/// <summary>The templates with their ladders, the rank limits and the warning-points rules.</summary>
	public static SuperuserCommandResult Rules( SuperuserHostState state )
	{
		var settings = state.Data.Punishment;
		var lines = new List<string> { "Templates (/punish <player> <template>):" };
		foreach ( var template in settings.Templates() )
		{
			var steps = new List<string>();
			foreach ( var step in template.Steps() ) steps.Add( step.Text() );
			var window = template.ForgetAfterDays == 0 ? "offences count forever" : $"offences count for {template.ForgetAfterDays} days";
			lines.Add( $"  {template.Id}: {template.Reason} — {string.Join( ", then ", steps )} ({window})" );
		}

		var limits = new List<string>();
		foreach ( var kind in new[] { SuperuserModerationKind.Ban, SuperuserModerationKind.VoiceGag } )
			foreach ( var group in settings.Limits.Groups( kind ) )
				limits.Add( $"{group} {SuperuserPunishmentStep.Noun( kind )} ≤ {settings.Limits.Limit( group, kind ).Text()}" );
		lines.Add( "Rank limits: " + (limits.Count == 0 ? "none" : string.Join( ", ", limits )) );

		var escalation = new List<string>();
		foreach ( var step in settings.Warnings.Steps() ) escalation.Add( $"{step.Threshold} points: {step.Punishment.Text()}" );
		lines.Add( $"Warning points expire after {settings.Warnings.ExpireAfterDays} days; " + (escalation.Count == 0 ? "no escalation." : string.Join( ", ", escalation ) + ".") );
		return SuperuserCommandResult.Success( string.Join( "\n", lines ) );
	}

	/// <summary>
	/// An owner's change: "limit &lt;rank&gt; &lt;ban|gag&gt; &lt;length|none&gt;", "expiry &lt;days&gt;" or
	/// "escalation &lt;points&gt; &lt;kick|ban|gag|none&gt; [length]". Journaled, then applied; Undo puts the old value back.
	/// </summary>
	public static SuperuserCommandResult Edit( SuperuserHostState state, SuperuserArguments arguments )
	{
		var first = arguments.Has( "first" ) ? arguments.Text( "first" ).Trim().ToLowerInvariant() : "";
		var second = arguments.Has( "second" ) ? arguments.Text( "second" ).Trim().ToLowerInvariant() : "";
		var third = arguments.Has( "third" ) ? arguments.Text( "third" ).Trim().ToLowerInvariant() : "";
		try
		{
			string action = arguments.Text( "action" );
			switch ( action )
			{
				case "limit": return Limit( state, first, second, third );
				case "expiry": return Expiry( state, first );
				case "template": return Template( state, first, second, third );
			}

			return Escalation( state, first, second, third );
		}
		catch ( Exception e )
		{
			return SuperuserCommandResult.Refused( "invalid", e.Message );
		}
	}

	static SuperuserCommandResult Template( SuperuserHostState state, string action, string id, string detail )
	{
		id = (id ?? "").Trim().ToLowerInvariant();
		if ( action == "remove" )
		{
			var settings = state.Data.Punishment;
			if ( settings.Template( id ) is null ) return SuperuserCommandResult.Refused( "notfound", $"There is no template '{id}'." );
			var refused = Save( state, SuperuserPunishmentEdit.WithTemplate( settings, new SuperuserPunishmentTemplate( id, "removed", 0 ), false ) );
			if ( refused is not null ) return refused;
			return SuperuserCommandResult.Success( $"Removed template {id}." );
		}

		if ( action != "add" ) return SuperuserCommandResult.Refused( "invalid", "Usage: /punishment template add <id> <days|reason|kick> or /punishment template remove <id>." );
		var parts = (detail ?? "").Split( '|' );
		if ( parts.Length < 3 ) return SuperuserCommandResult.Refused( "invalid", "Add a template as days|reason|kick or days|reason|ban 1d." );
		var days = SuperuserArgumentParser.IsInteger( parts[0] ) ? (int)SuperuserArgumentParser.ReadInteger( parts[0] ) : -1;
		var stepParts = parts[2].Trim().Split( ' ' );
		var step = SuperuserPunishmentEdit.ParseStep( stepParts[0], stepParts.Length > 1 ? stepParts[1] : "" );
		var template = new SuperuserPunishmentTemplate( id, parts[1].Trim(), days ).Then( step );
		var saved = Save( state, SuperuserPunishmentEdit.WithTemplate( state.Data.Punishment, template, true ) );
		return saved ?? SuperuserCommandResult.Success( $"Added template {id}." );
	}

	static SuperuserCommandResult Limit( SuperuserHostState state, string rank, string noun, string length )
	{
		if ( rank == "" || state.Data.Ranks.Group( rank ) is null ) return SuperuserCommandResult.Refused( "invalid", $"There is no rank '{rank}'. Usage: /punishment limit <rank> <ban|gag> <length|none>." );
		if ( noun != "ban" && noun != "gag" ) return SuperuserCommandResult.Refused( "invalid", "Limits are for ban or gag: /punishment limit <rank> <ban|gag> <length|none>." );
		var kind = noun == "ban" ? SuperuserModerationKind.Ban : SuperuserModerationKind.VoiceGag;
		var longest = length == "none" ? null : SuperuserDuration.Parse( length );
		if ( longest is null && length != "none" ) return SuperuserCommandResult.Refused( "invalid", "A limit is a length like 30m, 2h, 7d or perm, or none." );
		var settings = state.Data.Punishment;
		var old = settings.Limits.Limit( rank, kind );
		var was = old is null ? "none" : old.Text();
		var now = longest is null ? "none" : longest.Text();
		if ( was == now ) return SuperuserCommandResult.Refused( "nochange", $"{rank} may already {noun} {Words( now )}." );
		var refused = Save( state, SuperuserPunishmentEdit.WithLimit( settings, rank, kind, longest ) );
		if ( refused is not null ) return refused;
		return SuperuserCommandResult.Undoable( $"{rank} may now {noun} {Words( now )} (was {Words( was )}).", $"punishment limit {rank} {noun} {was}" );
	}

	static SuperuserCommandResult Expiry( SuperuserHostState state, string days )
	{
		var value = SuperuserArgumentParser.IsInteger( days ) ? SuperuserArgumentParser.ReadInteger( days ) : -1;
		if ( value < 1 || value > SuperuserWarningPolicy.MaximumExpireDays )
			return SuperuserCommandResult.Refused( "invalid", $"Warning points expire after 1-{SuperuserWarningPolicy.MaximumExpireDays} days: /punishment expiry <days>." );
		var settings = state.Data.Punishment;
		var old = settings.Warnings.ExpireAfterDays;
		if ( old == value ) return SuperuserCommandResult.Refused( "nochange", $"Warning points already expire after {old} days." );
		var refused = Save( state, SuperuserPunishmentEdit.WithExpiry( settings, (int)value ) );
		if ( refused is not null ) return refused;
		return SuperuserCommandResult.Undoable( $"Warning points now expire after {value} days (was {old}).", $"punishment expiry {old}" );
	}

	static SuperuserCommandResult Escalation( SuperuserHostState state, string points, string kind, string length )
	{
		var value = SuperuserArgumentParser.IsInteger( points ) ? SuperuserArgumentParser.ReadInteger( points ) : -1;
		if ( value < 1 || value > SuperuserWarningPolicy.MaximumThreshold )
			return SuperuserCommandResult.Refused( "invalid", $"Usage: /punishment escalation <1-{SuperuserWarningPolicy.MaximumThreshold} points> <kick|ban|gag|none> [length]." );
		var settings = state.Data.Punishment;
		var step = kind == "none" ? null : SuperuserPunishmentEdit.ParseStep( kind, length );
		var old = SuperuserPunishmentEdit.EscalationAt( settings, (int)value );
		var was = old is null ? "none" : SuperuserPunishmentEdit.StepWords( old );
		var now = step is null ? "none" : SuperuserPunishmentEdit.StepWords( step );
		if ( was == now ) return SuperuserCommandResult.Refused( "nochange", $"{value} warning points already lead to {Nothing( now )}." );
		var refused = Save( state, SuperuserPunishmentEdit.WithEscalation( settings, (int)value, step ) );
		if ( refused is not null ) return refused;
		var what = step is null ? "no longer escalate" : "now lead to " + step.Text();
		return SuperuserCommandResult.Undoable( $"{value} warning points {what} (was {Nothing( was )}).", $"punishment escalation {value} {was}" );
	}

	// Journaled, then in force (the ledger counts by the new windows) and saved
	static SuperuserCommandResult Save( SuperuserHostState state, SuperuserPunishmentSettings settings )
	{
		return state.Commit( SuperuserJournalChange.Evasion( SuperuserEvasionChanges.Punishment( settings ) ) );
	}

	static string Permission( SuperuserModerationKind kind )
	{
		if ( kind == SuperuserModerationKind.Ban ) return SuperuserPermissions.Ban;
		if ( kind == SuperuserModerationKind.VoiceGag ) return SuperuserPermissions.Gag;
		if ( kind == SuperuserModerationKind.Kick ) return SuperuserPermissions.Kick;
		return SuperuserPermissions.Warn;
	}

	static string TemplateList( SuperuserPunishmentSettings settings )
	{
		var ids = new List<string>();
		foreach ( var template in settings.Templates() ) ids.Add( template.Id );
		return ids.Count == 0 ? "none" : string.Join( ", ", ids );
	}

	static string Words( string value ) => value == "none" ? "without a limit" : "for at most " + value;

	static string Nothing( string value ) => value == "none" ? "nothing" : value;

	static string Fit( string text ) => text.Length > SuperuserModerationRecord.MaximumReasonLength ? text.Substring( 0, SuperuserModerationRecord.MaximumReasonLength ) : text;
}

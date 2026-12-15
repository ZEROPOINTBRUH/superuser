/// <summary>Picks punishments from templates and warning points, with the reason in plain words.</summary>
public static class SuperuserPunishmentRules
{
	/// <summary>
	/// The step for the target's next offence under template <c>templateId</c>, counted from the ledger at <c>now</c>,
	/// refused when it is past the actor's rank limit.
	/// </summary>
	public static SuperuserPunishmentDecision FromTemplate( SuperuserPunishmentSettings settings, string templateId, SuperuserRankResolver resolver,
		string actor, SuperuserModerationLedger ledger, string target, long now )
	{
		if ( settings is null || resolver is null || ledger is null ) return new SuperuserPunishmentDecision( false, "No punishment settings were given.", null, 0 );
		var template = settings.Template( templateId );
		if ( template is null ) return new SuperuserPunishmentDecision( false, $"There is no template '{templateId}'.", null, 0 );

		var since = template.ForgetAfterDays == 0 ? 0 : now - template.ForgetAfterDays * SuperuserDuration.Day;
		var offence = ledger.Offences( target, template.Id, since ) + 1;
		var step = template.StepFor( offence );
		var window = template.ForgetAfterDays == 0 ? "" : $" in the last {template.ForgetAfterDays} days";
		var what = $"{Ordinal( offence )} offence of '{template.Reason}'{window}: {step.Text()}.";
		var limit = settings.Limits.Check( resolver, actor, step );
		if ( !limit.IsAllowed ) return new SuperuserPunishmentDecision( false, what + " " + limit.Reason, null, offence );
		return new SuperuserPunishmentDecision( true, what, step, offence );
	}

	/// <summary>
	/// After <c>actor</c> recorded a warning worth <c>added</c> points: the escalation it triggers, or null for none.
	/// Escalations run as the warning's author, so one past the author's rank limit is refused (the reason says so,
	/// for a higher rank to apply it).
	/// </summary>
	public static SuperuserPunishmentDecision Escalation( SuperuserPunishmentSettings settings, SuperuserRankResolver resolver, string actor,
		SuperuserModerationLedger ledger, string target, int added, long now )
	{
		if ( settings is null || resolver is null || ledger is null ) return null;
		var after = settings.Warnings.ActivePoints( ledger, target, now );
		var reached = settings.Warnings.Crossed( after - added, after );
		if ( reached is null ) return null;
		var what = $"{after} active warning points reached {reached.Threshold}: {reached.Punishment.Text()}.";
		var limit = settings.Limits.Check( resolver, actor, reached.Punishment );
		if ( !limit.IsAllowed ) return new SuperuserPunishmentDecision( false, what + " " + limit.Reason, null, 0 );
		return new SuperuserPunishmentDecision( true, what, reached.Punishment, 0 );
	}

	/// <summary>1st, 2nd, 3rd, 4th, 11th, 12th, 13th, 21st, ...</summary>
	public static string Ordinal( int number )
	{
		var lastTwo = number % 100;
		if ( lastTwo >= 11 && lastTwo <= 13 ) return number + "th";
		switch ( number % 10 )
		{
			case 1: return number + "st";
			case 2: return number + "nd";
			case 3: return number + "rd";
		}

		return number + "th";
	}
}

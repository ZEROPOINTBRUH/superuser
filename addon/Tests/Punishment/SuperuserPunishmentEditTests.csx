/// <summary>
/// Owners' edits of the punishment rules return new rules and leave the old ones as they were (so the edit can be
/// journaled first): an escalation at the same points replaces the old one, expiry keeps the ladders, a cleared limit
/// is gone only from the copy.
/// </summary>
public static class SuperuserPunishmentEditTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var rules = SuperuserDefaultPunishment.Create();

		var replaced = SuperuserPunishmentEdit.WithEscalation( rules, 5, SuperuserPunishmentStep.Kick() );
		var steps = replaced.Warnings.Steps();
		Check( failures, "an escalation at the same points replaces the old one", steps.Count == 2 && steps[1].Threshold == 5
			&& steps[1].Punishment.Kind == SuperuserModerationKind.Kick && SuperuserPunishmentEdit.EscalationAt( rules, 5 ).Kind == SuperuserModerationKind.Ban );
		Check( failures, "none removes an escalation", SuperuserPunishmentEdit.WithEscalation( rules, 3, null ).Warnings.Steps().Count == 1 );

		var expiry = SuperuserPunishmentEdit.WithExpiry( rules, 7 );
		Check( failures, "expiry keeps the escalation and the templates", expiry.Warnings.ExpireAfterDays == 7 && expiry.Warnings.Steps().Count == 2
			&& expiry.Templates().Count == rules.Templates().Count && rules.Warnings.ExpireAfterDays == SuperuserPunishmentSettings.DefaultWarningExpireDays );

		var cleared = SuperuserPunishmentEdit.WithLimit( rules, "moderator", SuperuserModerationKind.Ban, null );
		Check( failures, "a cleared limit is gone from the copy only", cleared.Limits.Limit( "moderator", SuperuserModerationKind.Ban ) is null
			&& rules.Limits.Limit( "moderator", SuperuserModerationKind.Ban ) is not null );

		var step = SuperuserPunishmentEdit.ParseStep( "gag", "perm" );
		Check( failures, "a typed step reads back as typed", SuperuserPunishmentEdit.StepWords( step ) == "gag perm" && Refused( "warn", "1d" ) && Refused( "ban", "soon" ) );
		return failures;
	}

	static bool Refused( string kind, string length )
	{
		try
		{
			SuperuserPunishmentEdit.ParseStep( kind, length );
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PunishmentEdit: " + what );
	}
}

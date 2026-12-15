/// <summary>
/// Ladders climb per template and forget old offences, rank limits cap lengths (also on template steps, escalations,
/// tied or higher groups and direct grants), warning points escalate once.
/// </summary>
public static class SuperuserPunishmentRulesTests
{
	const string Admin = "76561199000000001";
	const string Mod = "76561199000000002";
	const string Bob = "76561199000000003";
	const string Helper = "76561199000000004";
	const string Granted = "76561199000000005";
	const string Carol = "76561199000000006";
	const string Perk = "76561199000000007";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var settings = SuperuserDefaultPunishment.Create();
		var resolver = Resolver();
		var ledger = new SuperuserModerationLedger();
		var spam = settings.Template( "mic-spam" );

		var first = SuperuserPunishmentRules.FromTemplate( settings, "mic-spam", resolver, Mod, ledger, Bob, Now );
		Check( failures, "first offence", first.Offence == 1 && first.Reason == "1st offence of 'Spamming voice chat' in the last 30 days: gag for 10m." );
		ledger.Restrict( "a1", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", first.Step.Duration, Now );
		ledger.Restrict( "a2", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", SuperuserDuration.Parse( "1h" ), Now + Day );
		ledger.Restrict( "a3", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", SuperuserDuration.Parse( "1d" ), Now + 2 * Day );
		ledger.Lift( Bob, SuperuserModerationKind.VoiceGag, Admin, "Wrong player", Now + 2 * Day + 60 );
		var later = SuperuserPunishmentRules.FromTemplate( settings, "mic-spam", resolver, Mod, ledger, Bob, Now + 3 * Day );
		Check( failures, "lifted offences don't count", later.Offence == 3 );
		ledger.Restrict( "a4", SuperuserModerationKind.VoiceGag, Bob, Mod, spam.Reason, "mic-spam", later.Step.Duration, Now + 3 * Day );
		Check( failures, "past the ladder stays on its last step", SuperuserPunishmentRules.FromTemplate( settings, "mic-spam", resolver, Mod, ledger, Bob, Now + 4 * Day ).Step.Text() == "gag for 1d" );
		Check( failures, "offences older than the window are forgotten", SuperuserPunishmentRules.FromTemplate( settings, "mic-spam", resolver, Mod, ledger, Bob, Now + 33 * Day + 1 ).Offence == 1 );
		Check( failures, "a template step past the rank limit is refused",
			SuperuserPunishmentRules.FromTemplate( settings, "cheating", resolver, Mod, ledger, Bob, Now ).Reason == "1st offence of 'Cheating': ban for 1w. Rank 'moderator' can ban for at most 1d; ask a higher rank." );

		var week = SuperuserPunishmentStep.Restrict( SuperuserModerationKind.Ban, SuperuserDuration.Parse( "7d" ) );
		var permanentGag = SuperuserPunishmentStep.Restrict( SuperuserModerationKind.VoiceGag, SuperuserDuration.Permanent() );
		Check( failures, "moderator capped", settings.Limits.Check( resolver, Mod, week ).Reason == "Rank 'moderator' can ban for at most 1d; ask a higher rank." );
		Check( failures, "moderator within the cap", settings.Limits.Check( resolver, Mod, SuperuserPunishmentStep.Restrict( SuperuserModerationKind.Ban, SuperuserDuration.Parse( "24h" ) ) ).IsAllowed );
		Check( failures, "perm exceeds a cap", !settings.Limits.Check( resolver, Mod, permanentGag ).IsAllowed );
		Check( failures, "the cap isn't inherited by admin", settings.Limits.Check( resolver, Admin, week ).IsAllowed );
		Check( failures, "a tied group without a limit doesn't lift it",
			settings.Limits.Check( resolver, Helper, permanentGag ).Reason == "Rank 'moderator' can gag for at most 1d; ask a higher rank." );
		Check( failures, "a direct grant keeps the strictest limit", !settings.Limits.Check( resolver, Granted, permanentGag ).IsAllowed );
		Check( failures, "a higher group without the permission doesn't lift the limit",
			settings.Limits.Check( resolver, Perk, permanentGag ).Reason == "Rank 'moderator' can gag for at most 1d; ask a higher rank." );

		for ( var i = 0; i < 2; i++ ) ledger.Log( "c" + i, SuperuserModerationKind.Warn, Bob, Mod, "Rude", "", 1, Now + 40 * Day );
		Check( failures, "below the first step", SuperuserPunishmentRules.Escalation( settings, resolver, Mod, ledger, Bob, 1, Now + 40 * Day ) is null );
		ledger.Log( "c2", SuperuserModerationKind.Warn, Bob, Mod, "Rude", "", 3, Now + 41 * Day );
		var escalation = SuperuserPunishmentRules.Escalation( settings, resolver, Mod, ledger, Bob, 3, Now + 41 * Day );
		Check( failures, "jumping past two steps applies the higher", escalation is not null && escalation.IsAllowed && escalation.Reason == "5 active warning points reached 5: ban for 1d." );
		Check( failures, "expired points don't count", settings.Warnings.ActivePoints( ledger, Bob, Now + 71 * Day ) == 0 );

		// Escalations run as the warning's author: a step past their limit is refused
		var strict = new SuperuserPunishmentSettings( settings.Limits, new SuperuserWarningPolicy( 30 ).At( new SuperuserEscalationStep( 5, permanentGag ) ) );
		ledger.Log( "d1", SuperuserModerationKind.Warn, Carol, Mod, "Rude", "", 10, Now );
		var refused = SuperuserPunishmentRules.Escalation( strict, resolver, Mod, ledger, Carol, 10, Now );
		Check( failures, "an escalation past the author's limit is refused", refused is not null && !refused.IsAllowed
			&& refused.Reason == "10 active warning points reached 5: permanent gag. Rank 'moderator' can gag for at most 1d; ask a higher rank." );
		Check( failures, "an admin's warning escalates", SuperuserPunishmentRules.Escalation( strict, resolver, Admin, ledger, Carol, 10, Now ).IsAllowed );
		return failures;
	}

	static SuperuserRankResolver Resolver()
	{
		var ranks = SuperuserDefaultRanks.Create();
		ranks.Group( "moderator" ).Allow( SuperuserPermissions.Ban );
		ranks.AddGroup( new SuperuserGroup( "helper", 10 ) );
		ranks.AddGroup( new SuperuserGroup( "vip", 99 ) );
		ranks.AddUser( new SuperuserRankUser( Perk ).Join( "moderator" ).Join( "vip" ) );
		ranks.AddUser( new SuperuserRankUser( Mod ).Join( "moderator" ) );
		ranks.AddUser( new SuperuserRankUser( Admin ).Join( "admin" ) );
		ranks.AddUser( new SuperuserRankUser( Helper ).Join( "moderator" ).Join( "helper" ) );
		var granted = new SuperuserRankUser( Granted );
		granted.Permissions.Set( SuperuserPermissions.Gag, SuperuserPermissionEffect.Allow );
		ranks.AddUser( granted );
		return new SuperuserRankResolver( ranks, new SuperuserOwners(), SuperuserPermissions.All(), false );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "PunishmentRules: " + what );
	}
}

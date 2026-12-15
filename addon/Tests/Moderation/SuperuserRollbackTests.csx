/// <summary>
/// Rolling back one staff member over a period, through the journal: their bans and warnings in the period are lifted
/// (older ones and other staff's stay), a ban they lifted is put back, their edit is changed back unless someone
/// changed it since, kicks are only counted; applying the change again changes nothing more, and a confirmation sees
/// actions made after the preview.
/// </summary>
public static class SuperuserRollbackTests
{
	const string Owner = "76561199000000001";
	const string Rogue = "76561199000000002";
	const string Admin = "76561199000000003";
	const string A = "76561199000000011";
	const string B = "76561199000000012";
	const string C = "76561199000000013";
	const string D = "76561199000000014";
	const string E = "76561199000000015";
	const string F = "76561199000000016";
	const long Now = 1796000000;
	const long Hour = 3600;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var data = new SuperuserData();
		var ledger = data.Ledger;
		var week = SuperuserDuration.Parse( "1w" );
		ledger.Restrict( "a0", SuperuserModerationKind.Ban, A, Rogue, "Before the period", "", week, Now - 10 * Hour );
		ledger.Lift( A, SuperuserModerationKind.Ban, Admin, "Served", Now - 9 * Hour );
		ledger.Restrict( "d0", SuperuserModerationKind.Ban, D, Admin, "Cheating", "", SuperuserDuration.Permanent(), Now - 8 * Hour );
		ledger.Restrict( "e0", SuperuserModerationKind.Ban, E, Admin, "Griefing", "", week, Now - 8 * Hour );
		ledger.Restrict( "f0", SuperuserModerationKind.Ban, F, Admin, "Spam", "", week, Now - 8 * Hour );

		ledger.Restrict( "a1", SuperuserModerationKind.Ban, A, Rogue, "Abuse", "", SuperuserDuration.Permanent(), Now - Hour );
		ledger.Log( "b1", SuperuserModerationKind.Warn, B, Rogue, "Abuse", "", 2, Now - Hour );
		ledger.Log( "c1", SuperuserModerationKind.Kick, C, Rogue, "Abuse", "", 0, Now - Hour );
		ledger.Lift( D, SuperuserModerationKind.Ban, Rogue, "Friend", Now - Hour );
		ledger.Amend( "e0", ledger.DraftAmend( "e0", "ee01", Rogue, SuperuserModerationEdit.ExpiresField, "9h", Now - Hour ) );
		ledger.Amend( "f0", ledger.DraftAmend( "f0", "ff01", Rogue, SuperuserModerationEdit.ReasonField, "Nothing", Now - Hour ) );
		ledger.Amend( "f0", ledger.DraftAmend( "f0", "ff02", Admin, SuperuserModerationEdit.ReasonField, "Spam, confirmed", Now - Hour + 60 ) );
		ledger.Amend( "a0", ledger.DraftAmend( "a0", "aa01", Rogue, SuperuserModerationEdit.ReasonField, "Rewritten", Now - Hour ) );

		var plan = SuperuserRollbackPlan.Make( ledger, "77", Rogue, Owner, Now - 2 * Hour, Now );
		Check( failures, "the plan: lift 2, put back 1, change back 2, a kick counted, a changed-since edit skipped", plan.Lifts == 2 && plan.Reinstates == 1
			&& plan.Reverts == 2 && plan.Kicks == 1 && plan.Skipped == 1 && plan.Count == 5 && ledger.Active( A, SuperuserModerationKind.Ban, Now ) is not null );

		ledger.Log( "b2", SuperuserModerationKind.Note, B, Rogue, "After the preview", "", 0, Now + 10 );
		var again = SuperuserRollbackPlan.Make( ledger, "78", Rogue, Owner, Now - 2 * Hour, Now + 20 );
		Check( failures, "a confirmation sees one action newer than the preview", again.NewerThan( plan ) == 1 );

		var change = SuperuserJournalChange.Read( SuperuserJournalChange.Moderation( plan.Change() ).Write(), "test" );
		var applied = change.Apply( data, Now + 30 ) is null && change.Apply( data, Now + 30 ) is null;
		Check( failures, "applied once, every step landed", applied && SuperuserModerationChanges.Landed( plan.Change(), ledger ) == 5 && ledger.All().Count == 9 );
		Check( failures, "the rogue's ban and warning are lifted, their older ban untouched", ledger.Active( A, SuperuserModerationKind.Ban, Now + 30 ) is null
			&& ledger.WarningPoints( B, 0 ) == 0 && ledger.ById( "a0" ).RevokedBy == Admin );
		var back = ledger.Active( D, SuperuserModerationKind.Ban, Now + 30 );
		Check( failures, "the ban they lifted is in force again, by the owner, as long as before", back is not null && back.Actor == Owner && back.Expires == 0
			&& back.Reason == "Cheating" );
		var e = ledger.ById( "e0" );
		Check( failures, "their edits are changed back (a lifted record's reason too), all kept in history", e.Expires == Now - 8 * Hour + 7 * 24 * Hour
			&& e.EditCount == 2 && ledger.ById( "f0" ).Reason == "Spam, confirmed" && ledger.ById( "a0" ).Reason == "Before the period" );
		Check( failures, "the note after the preview stays", !ledger.ById( "b2" ).IsRevoked );
		NewerBan( failures );
		return failures;
	}

	// A ban made between the preview and the confirmation stays the one enforced: the put-back is left out
	static void NewerBan( List<string> failures )
	{
		var data = new SuperuserData();
		var ledger = data.Ledger;
		ledger.Restrict( "d0", SuperuserModerationKind.Ban, D, Admin, "Cheating", "", SuperuserDuration.Parse( "1w" ), Now - 8 * Hour );
		ledger.Lift( D, SuperuserModerationKind.Ban, Rogue, "Friend", Now - Hour );
		var plan = SuperuserRollbackPlan.Make( ledger, "79", Rogue, Owner, Now - 2 * Hour, Now );
		ledger.Restrict( "d1", SuperuserModerationKind.Ban, D, Admin, "New offence", "", SuperuserDuration.Permanent(), Now + 10 );
		var change = plan.Change();
		SuperuserJournalChange.Moderation( change ).Apply( data, Now + 20 );
		Check( failures, "a put-back never hides a ban made after the preview", plan.Reinstates == 1 && SuperuserModerationChanges.Landed( change, ledger ) == 0
			&& ledger.Active( D, SuperuserModerationKind.Ban, Now + 30 ).Id == "d1" && ledger.All().Count == 2 );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Rollback: " + what );
	}
}

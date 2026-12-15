/// <summary>
/// Punishments after they are made: a new length counts from when it was made and keeps the change in the record's
/// history (also through the file and the journal, applied once), stale or past lengths are refused, a lifted record
/// stays apart from an expired one, a lifted warning stops counting, IP bans are found by address, and a punishment ID
/// finds its record by a unique prefix.
/// </summary>
public static class SuperuserLedgerEditTests
{
	const string Admin = "76561199000000001";
	const string Bob = "76561199000000002";
	const string Carol = "76561199000000003";
	const long Now = 1796000000;
	const long Day = 86400;
	const string Ip = "0123456789abcdef0123456789abcdef";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var data = new SuperuserData();
		var ledger = data.Ledger;
		var drafted = ledger.DraftRestriction( "3f2a9c1d-0001", SuperuserModerationKind.Ban, Bob, Admin, "Cheating", "", SuperuserDuration.Parse( "1d" ), Now );
		drafted.BanAddress( Ip, 50 );
		ledger.Admit( drafted, Now );
		var edit = ledger.DraftAmend( "3f2a9c1d-0001", "e1", Admin, SuperuserModerationEdit.ExpiresField, "7d", Now + 3600 );
		var change = SuperuserJournalChange.Read( SuperuserJournalChange.Moderation( SuperuserModerationChanges.Amend( "3f2a9c1d-0001", edit ) ).Write(), "test" );
		var applied = change.Apply( data, Now + 3600 ) is null && change.Apply( data, Now + 3600 ) is null;
		var ban = ledger.Find( "3f2a9c" );
		Check( failures, "a new length counts from when it was made, kept once in the history", applied && ban.Expires == Now + 7 * Day && ban.EditCount == 1
			&& ban.Edits()[0].FromTime == Now + Day && ledger.Active( Bob, SuperuserModerationKind.Ban, Now + 3 * Day ) is not null );
		Check( failures, "a change made on a value changed since is refused",
			ledger.Amend( ban.Id, SuperuserModerationEdit.Expires( "e2", Now + 3600, Admin, Now + Day, 0 ) ) is not null && ban.Expires == Now + 7 * Day );
		Check( failures, "a length already past is refused", Throws( () => ledger.DraftAmend( ban.Id, "e3", Admin, SuperuserModerationEdit.ExpiresField, "1h", Now + 7200 ) ) );

		ledger.Amend( ban.Id, ledger.DraftAmend( ban.Id, "e4", Admin, SuperuserModerationEdit.ReasonField, "Aimbot", Now + 7200 ) );
		var copy = SuperuserModerationFormat.ReadRecord( SuperuserJson.Parse( SuperuserModerationFormat.RecordText( ban ) ), "test" );
		Check( failures, "reason, address, its rank and changes read back from the file", copy.Reason == "Aimbot" && copy.Ip == Ip && copy.IpRank == 50 && copy.EditCount == 2
			&& copy.Edits()[1].From == "Cheating" && copy.Problem() is null );
		var old = SuperuserJson.Parse( SuperuserModerationFormat.RecordText( ledger.Find( "3f2a9c" ) ) );
		foreach ( var field in new[] { "ip", "ipRank", "policy", "edits" } ) old.Remove( field );
		Check( failures, "a schema 3 record (no address, no changes) still reads", SuperuserModerationFormat.ReadRecord( old, "test" ).EditCount == 0 );
		var policy = new SuperuserModerationRecord( "aa02", SuperuserModerationKind.VoiceGag, Carol, Admin, "Policy escalation", Now, Now + Day );
		policy.Classify( "", 0 );
		policy.MarkPolicy();
		Check( failures, "a warning-policy gag keeps its mark through the file",
			SuperuserModerationFormat.ReadRecord( SuperuserJson.Parse( SuperuserModerationFormat.RecordText( policy ) ), "test" ).Policy );

		Check( failures, "an IP ban is found by its address until lifted", ledger.ActiveIpBans( Ip, Now + Day ).Count == 1
			&& ledger.Lift( Bob, SuperuserModerationKind.Ban, Admin, "Appeal", Now + Day ) is null && ledger.ActiveIpBans( Ip, Now + Day ).Count == 0 );
		Check( failures, "lifted is told apart from expired", ban.Status( Now + 30 * Day ) == SuperuserModerationRecord.RevokedStatus );
		ledger.Restrict( "3f2a9cff-0002", SuperuserModerationKind.VoiceGag, Carol, Admin, "Mic spam", "", SuperuserDuration.Parse( "1h" ), Now );
		Check( failures, "a restriction that ran out is expired", ledger.Find( "3f2a9cff" ).Status( Now + 3600 ) == SuperuserModerationRecord.ExpiredStatus );
		Check( failures, "an ID prefix two records share finds neither", ledger.Find( "3f2a9c" ) is null
			&& ledger.LookupProblem( "3f2a9c" ).StartsWith( "Several" ) );

		ledger.Log( "aa01", SuperuserModerationKind.Warn, Carol, Admin, "Rude", "", 3, Now );
		Check( failures, "a lifted warning stops counting", ledger.WarningPoints( Carol, 0 ) == 3 && ledger.Revoke( "aa01", Admin, "Mistake", Now + 60 ) is null
			&& ledger.WarningPoints( Carol, 0 ) == 0 && ledger.Revoke( "aa01", Admin, "Again", Now + 60 ) is null );
		return failures;
	}

	static bool Throws( System.Action action )
	{
		try
		{
			action();
			return false;
		}
		catch ( Exception )
		{
			return true;
		}
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "LedgerEdit: " + what );
	}
}

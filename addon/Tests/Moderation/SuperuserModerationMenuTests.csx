/// <summary>
/// Punishment-management menu helpers: SeesBans with unban.own, own-ban lift/amend gating, searching restrictions by
/// short ID/name/Steam ID/reason/actor, record state (active/expired/revoked), punishment metadata and edit JSON,
/// /amend line formatting, and edit display formatting.
/// </summary>
public static class SuperuserModerationMenuTests
{
	const string ModA = "76561199000000001";
	const string ModB = "76561199000000002";
	const string Admin = "76561199000000003";
	const string Target = "76561199000000004";
	const string User = "76561199000000005";
	const string IpHash = "0123456789abcdef0123456789abcdef";
	const long Now = 1796000000;
	const long Day = 86400;

	public static List<string> Run()
	{
		var failures = new List<string>();
		CheckVisibilityAndUnbanOwn( failures );
		CheckSearchAndMeta( failures );
		CheckRecordState( failures );
		CheckAmendLinesAndFormat( failures );
		CheckRefusals( failures );
		return failures;
	}

	static void CheckVisibilityAndUnbanOwn( List<string> failures )
	{
		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddGroup( new SuperuserGroup( "unban_own", 20 ).Allow( SuperuserPermissions.UnbanOwn ) );
		ranks.AddGroup( new SuperuserGroup( "full_admin", 50 ).Allow( SuperuserPermissions.Unban ) );
		ranks.AddUser( new SuperuserRankUser( ModA ).Join( "unban_own" ) );
		ranks.AddUser( new SuperuserRankUser( ModB ).Join( "unban_own" ) );
		ranks.AddUser( new SuperuserRankUser( Admin ).Join( "full_admin" ) );
		var resolver = new SuperuserRankResolver( ranks, new SuperuserOwners(), SuperuserPermissions.All(), false );

		Check( failures, "SeesBans allows unban.own and denies plain users",
			SuperuserModerationMenu.SeesBans( resolver, ModA )
			&& SuperuserModerationMenu.SeesBans( resolver, Admin )
			&& !SuperuserModerationMenu.SeesBans( resolver, User ) );

		var ownBan = new SuperuserModerationRecord( "84fb94ee-0001", SuperuserModerationKind.Ban, Target, ModA, "Griefing", Now, Now + Day );
		var policyBan = new SuperuserModerationRecord( "84fb94ee-0002", SuperuserModerationKind.Ban, Target, ModA, "Escalation", Now, Now + Day );
		policyBan.MarkPolicy();

		Check( failures, "CanUnban lets unban.own lift only own non-policy bans",
			SuperuserModerationMenu.CanUnban( resolver, ModA, ownBan ) == SuperuserPermissions.UnbanOwn
			&& SuperuserModerationMenu.CanUnban( resolver, ModB, ownBan ) == ""
			&& SuperuserModerationMenu.CanUnban( resolver, ModA, policyBan ) == ""
			&& SuperuserModerationMenu.CanUnban( resolver, Admin, ownBan ) == SuperuserPermissions.Unban
			&& SuperuserModerationMenu.CanUnban( resolver, Admin, policyBan ) == SuperuserPermissions.Unban );
	}

	static void CheckSearchAndMeta( List<string> failures )
	{
		var record = new SuperuserModerationRecord( "84fb94ee-abcd-0001", SuperuserModerationKind.Ban, Target, ModA, "Prop blocking", Now, Now + Day );
		record.BanAddress( IpHash, 50 );
		record.MarkPolicy();
		var edit = SuperuserModerationEdit.Expires( "e1", Now + 600, Admin, Now + Day, 0 );
		record.Amend( edit );

		Check( failures, "MatchesRestriction searches short ID, #shortId, name, Steam ID, reason and actor",
			SuperuserModerationMenu.MatchesRestriction( "84fb94ee", record, "Bob", "Alice" )
			&& SuperuserModerationMenu.MatchesRestriction( "#84FB94", record, "Bob", "Alice" )
			&& SuperuserModerationMenu.MatchesRestriction( "bob", record, "Bob", "Alice" )
			&& SuperuserModerationMenu.MatchesRestriction( Target, record, "Bob", "Alice" )
			&& SuperuserModerationMenu.MatchesRestriction( "blocking", record, "Bob", "Alice" )
			&& SuperuserModerationMenu.MatchesRestriction( "alice", record, "Bob", "Alice" )
			&& SuperuserModerationMenu.MatchesRestriction( ModA, record, "Bob", "Alice" )
			&& !SuperuserModerationMenu.MatchesRestriction( "#", record, "Bob", "Alice" )
			&& !SuperuserModerationMenu.MatchesRestriction( "nomatch", record, "Bob", "Alice" ) );

		var edits = new JsonArray();
		edits.Add( SuperuserModerationMenu.EditJson( edit, "Chief" ) );
		var json = new JsonObject();
		SuperuserModerationMenu.WritePunishmentMeta( json, record, edits );
		var firstEdit = json["edits"][0] as JsonObject;
		Check( failures, "WritePunishmentMeta writes shortId, ip, policy and edits payload",
			json["shortId"].GetValue<string>() == "84fb94ee"
			&& json["ip"].GetValue<bool>()
			&& json["policy"].GetValue<bool>()
			&& firstEdit is not null
			&& firstEdit["field"].GetValue<string>() == SuperuserModerationEdit.ExpiresField
			&& firstEdit["from"].GetValue<string>() == (Now + Day).ToString()
			&& firstEdit["to"].GetValue<string>() == "0"
			&& firstEdit["actorName"].GetValue<string>() == "Chief"
			&& firstEdit["at"].GetValue<long>() == SuperuserUtc.ToDateTime( Now + 600 ).Ticks );
	}

	static void CheckRecordState( List<string> failures )
	{
		var ban = new SuperuserModerationRecord( "aa112233", SuperuserModerationKind.Ban, Target, ModA, "Test", Now, Now + Day );
		Check( failures, "RecordState distinguishes active and expired restrictions",
			SuperuserModerationMenu.RecordState( ban, Now + 60 ) == "active"
			&& SuperuserModerationMenu.RecordState( ban, Now + Day ) == "expired" );

		ban.Revoke( Admin, "Appeal", Now + 120 );
		Check( failures, "RecordState returns revoked for lifted restrictions even past expiry",
			SuperuserModerationMenu.RecordState( ban, Now + Day * 2 ) == "revoked" );

		var warn = new SuperuserModerationRecord( "bb112233", SuperuserModerationKind.Warn, Target, ModA, "Rude", Now, 0 );
		var activeWarn = SuperuserModerationMenu.RecordState( warn, Now + 60 );
		warn.Revoke( Admin, "Mistake", Now + 120 );
		var revokedWarn = SuperuserModerationMenu.RecordState( warn, Now + 180 );
		Check( failures, "RecordState returns empty for active warnings and revoked when removed",
			activeWarn == "" && revokedWarn == "revoked" );
	}

	static void CheckAmendLinesAndFormat( List<string> failures )
	{
		Check( failures, "AmendLine formats length and reason commands and strips # and control chars",
			SuperuserModerationMenu.AmendLine( "#84fb94ee", "length", " 7d\n" ) == "amend 84fb94ee length 7d"
			&& SuperuserModerationMenu.AmendLine( "84fb94ee", "reason", "Aimbot\tconfirmed" ) == "amend 84fb94ee reason Aimbot confirmed"
			&& SuperuserModerationMenu.AmendLine( "84fb94ee", "other", "x" ) == ""
			&& SuperuserModerationMenu.AmendLine( "84fb 94ee", "reason", "x" ) == ""
			&& SuperuserModerationMenu.AmendLine( "84fb94ee", "reason", "   " ) == "" );

		var longReason = new string( 'a', SuperuserModerationRecord.MaximumReasonLength + 20 );
		var capped = SuperuserModerationMenu.AmendLine( "84fb94ee", "reason", longReason );
		Check( failures, "AmendLine caps value to MaximumReasonLength",
			capped.Length == "amend 84fb94ee reason ".Length + SuperuserModerationRecord.MaximumReasonLength );

		var reasonLine = SuperuserModerationMenu.FormatEdit( SuperuserModerationEdit.ReasonField, "Old", "New", "Alice" );
		var lengthLine = SuperuserModerationMenu.FormatEdit( SuperuserModerationEdit.ExpiresField, (Now + Day).ToString(), "0", "" );
		Check( failures, "FormatEdit formats reason and length edits cleanly",
			reasonLine == "Edited by Alice: reason \"Old\" → \"New\""
			&& lengthLine.StartsWith( "Edited by Server: length " ) && lengthLine.EndsWith( " → permanent" ) );
	}

	static void CheckRefusals( List<string> failures )
	{
		Check( failures, "LiftRefusal allows unban.own only on own non-policy bans",
			SuperuserModerationMenu.LiftRefusal( true, false, true, false, ModA, ModA ) == ""
			&& SuperuserModerationMenu.LiftRefusal( true, false, true, false, ModB, ModA ) != ""
			&& SuperuserModerationMenu.LiftRefusal( true, false, true, true, ModA, ModA ) != ""
			&& SuperuserModerationMenu.LiftRefusal( true, true, false, true, ModB, ModA ) == "" );

		Check( failures, "AmendRefusal enforces amend/amend.own, kind permission, policy and edit cap",
			SuperuserModerationMenu.AmendRefusal( true, false, true, true, false, ModA, ModA, 0 ) == ""
			&& SuperuserModerationMenu.AmendRefusal( true, false, true, false, false, ModA, ModA, 0 ) != ""
			&& SuperuserModerationMenu.AmendRefusal( true, false, true, true, true, ModA, ModA, 0 ) != ""
			&& SuperuserModerationMenu.AmendRefusal( true, false, true, true, false, ModB, ModA, 0 ) != ""
			&& SuperuserModerationMenu.AmendRefusal( true, true, false, true, true, ModB, ModA, 0 ) == ""
			&& SuperuserModerationMenu.AmendRefusal( true, true, false, true, false, ModA, ModA, SuperuserModerationRecord.MaximumEdits ) != "" );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModerationMenu: " + what );
	}
}

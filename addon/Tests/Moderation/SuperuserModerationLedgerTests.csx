/// <summary>Restrictions expire on the second, one per kind is active, lifting keeps history, pages hold 20.</summary>
public static class SuperuserModerationLedgerTests
{
	const string Admin = "76561199000000001";
	const string Bob = "76561199000000002";
	const long Now = 1796000000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ledger = new SuperuserModerationLedger();
		var twoHours = SuperuserDuration.Parse( "2h" );
		Check( failures, "ban", ledger.Restrict( "a1", SuperuserModerationKind.Ban, Bob, Admin, "Cheating", "", twoHours, Now ) is null );
		Check( failures, "active until the last second", ledger.Active( Bob, SuperuserModerationKind.Ban, Now + 7199 ) is not null
			&& ledger.Active( Bob, SuperuserModerationKind.Ban, Now + 7200 ) is null );
		Check( failures, "a ban doesn't gag", ledger.Active( Bob, SuperuserModerationKind.VoiceGag, Now ) is null );
		Check( failures, "no second ban while active",
			ledger.Restrict( "a2", SuperuserModerationKind.Ban, Bob, Admin, "Again", "", twoHours, Now + 60 ) == $"{Bob} is already banned until {SuperuserUtc.Text( Now + 7200 )}." );
		Check( failures, "a new ban once expired", ledger.Restrict( "a3", SuperuserModerationKind.Ban, Bob, Admin, "Again", "", SuperuserDuration.Permanent(), Now + 7200 ) is null );
		Check( failures, "permanent never expires", ledger.Active( Bob, SuperuserModerationKind.Ban, SuperuserUtc.MaximumSeconds ) is not null );
		Check( failures, "lift", ledger.Lift( Bob, SuperuserModerationKind.Ban, Admin, "Appeal accepted", Now + 9000 ) is null
			&& ledger.Active( Bob, SuperuserModerationKind.Ban, Now + 9000 ) is null && ledger.History( Bob, 0 ).Total == 2 );
		Check( failures, "past the year 9999 refused",
			ledger.Restrict( "a4", SuperuserModerationKind.VoiceGag, Bob, Admin, "Spam", "", SuperuserDuration.OfSeconds( SuperuserUtc.MaximumSeconds ), Now ) == "That duration is too long; use perm." );

		const string Carol = "76561199000000003";
		ledger.Restrict( "c1", SuperuserModerationKind.VoiceGag, Carol, Admin, "Mic spam", "", twoHours, Now + 20000 );
		ledger.Lift( Carol, SuperuserModerationKind.VoiceGag, Admin, "Fixed", Now + 19997 );
		Check( failures, "a lift after the clock stepped back still reads back", ledger.History( Carol, 0 ).Records[0].Problem() is null );
		Check( failures, "a new gag made before the last lift's time is enforced",
			ledger.Restrict( "c2", SuperuserModerationKind.VoiceGag, Carol, Admin, "Mic spam", "", twoHours, Now + 19995 ) is null
			&& ledger.Active( Carol, SuperuserModerationKind.VoiceGag, Now + 19996 ) is not null );

		for ( var i = 0; i < 43; i++ ) ledger.Log( "b" + i, SuperuserModerationKind.Warn, Bob, Admin, "Warning " + i, "", 1, Now + 10000 + i );
		var stored = ledger.History( Bob, 0 ).Records[0];
		var changed = true;
		try
		{
			stored.Classify( "Bad", 0 );
		}
		catch ( Exception )
		{
			changed = false;
		}

		Check( failures, "a stored record's template and points can't be changed", !changed && stored.Points == 1 && stored.Problem() is null );
		Check( failures, "a warning without points is refused", ledger.Log( "d1", SuperuserModerationKind.Warn, Bob, Admin, "Rude", "", 0, Now ) is not null );
		var last = ledger.History( Bob, 99 );
		Check( failures, "pages of 20, newest first, clamped to the last", last.PageCount == 3 && last.Page == 2 && last.Records.Count == 5
			&& ledger.History( Bob, 0 ).Records[0].Reason == "Warning 42" && last.Records[4].Id == "a1" );
		Check( failures, "an unwarned warning's points stop counting, its record stays",
			ledger.Unwarn( Bob, "b0", Admin, "Mistake", Now + 20000 ) is null && ledger.WarningPoints( Bob, 0 ) == 42
			&& ledger.Warning( Bob, "b0" ).Problem() is null && ledger.History( Bob, 0 ).Total == 45 );
		Check( failures, "a warning is removed once, and only a warning",
			ledger.Unwarn( Bob, "b0", Admin, "Again", Now + 20001 ) is not null && ledger.Unwarn( Bob, "a1", Admin, "Not one", Now + 20001 ) is not null
			&& ledger.Unwarn( Carol, "b1", Admin, "Someone else's", Now + 20001 ) is not null );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModerationLedger: " + what );
	}
}

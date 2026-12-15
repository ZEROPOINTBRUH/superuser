/// <summary>
/// Player reports: book limits and prefix lookup, journaled file/close with crash replay, A/B persistence with damaged
/// copy fallback, and host-migration handoff.
/// </summary>
public static class SuperuserReportTests
{
	const long Noon = 1796472000;
	const string Staff = "76561199000000001";
	const string Reporter = "76561199000000002";
	const string TargetA = "76561199000000003";
	const string TargetB = "76561199000000004";
	const string TargetC = "76561199000000005";
	const string TargetD = "76561199000000006";

	public static List<string> Run()
	{
		var failures = new List<string>();
		BookRules( failures );
		JournalReplay( failures );
		StorageAndFallback( failures );
		Handoff( failures );
		return failures;
	}

	static void BookRules( List<string> failures )
	{
		var book = new SuperuserReportBook();
		Check( failures, "self-report is refused", book.File( "aaaaaaaa-0001", Reporter, Reporter, "self", Noon ) is not null );
		Check( failures, "empty reason is refused", book.File( "aaaaaaaa-0001", Reporter, TargetA, "", Noon ) is not null );
		Check( failures, "first report files", book.File( "abcdef11-0001", Reporter, TargetA, "RDM in spawn", Noon ) is null );
		Check( failures, "duplicate open target is refused", book.File( "abcdef12-0002", Reporter, TargetA, "again", Noon + 1 ) is not null );
		Check( failures, "second and third targets file", book.File( "abcdef22-0003", Reporter, TargetB, "prop spam", Noon + 2 ) is null
			&& book.File( "12345678-0004", Reporter, TargetC, "mic spam", Noon + 3 ) is null );
		Check( failures, "fourth open report is refused", book.File( "99999999-0005", Reporter, TargetD, "fourth", Noon + 4 ) is not null );

		var byShort = book.Find( "#abcdef11" );
		Check( failures, "Find resolves unique short id with #", byShort is not null && byShort.Target == TargetA && byShort.ShortId == "abcdef11" );
		Check( failures, "ambiguous prefix is refused", book.Find( "abcdef" ) is null && book.LookupProblem( "abcdef" ).Contains( "Several" ) );
		Check( failures, "short prefix is refused", book.Find( "abc" ) is null && book.LookupProblem( "abc" ).Contains( "at least" ) );

		var open = book.Open( 0 );
		Check( failures, "open reports are newest first", open.Count == 3 && open[0].Id == "12345678-0004" && open[2].Id == "abcdef11-0001" );
		Check( failures, "closing frees a reporter slot", book.Close( "abcdef11-0001", Staff, SuperuserReportState.Handled, Noon + 10 ) is null
			&& book.OpenCount() == 2 && book.File( "99999999-0005", Reporter, TargetD, "fourth", Noon + 11 ) is null );
	}

	static void JournalReplay( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );

		var file = SuperuserJournalChange.Report( SuperuserReportChanges.File( "11112222-0001", Reporter, TargetA, "blocking doors", Noon ) );
		var close = SuperuserJournalChange.Report( SuperuserReportChanges.Close( "11112222-0001", Staff, SuperuserReportState.Dismissed, Noon + 30 ) );
		var ok = file.Check( data, Noon ) is null && journal.Commit( store, file ) is null && file.Apply( data, Noon ) is null
			&& close.Check( data, Noon + 30 ) is null && journal.Commit( store, close ) is null && close.Apply( data, Noon + 30 ) is null;
		Check( failures, "closing an already-closed report fails Check", close.Check( data, Noon + 31 ) is not null );
		var tooLong = SuperuserJournalChange.Report( SuperuserReportChanges.File( "11113333-0002", Reporter, TargetB, new string( 'x', SuperuserModerationRecord.MaximumReasonLength + 1 ), Noon ) );
		Check( failures, "over-length report reason fails Check cleanly", tooLong.Check( data, Noon ) is not null );
		var recovered = Replay( store );
		var report = recovered.Reports.ById( "11112222-0001" );
		Check( failures, "journaled report and close survive crash before save", ok && report is not null && !report.IsOpen
			&& report.State == SuperuserReportState.Dismissed && report.ClosedBy == Staff );

		var twice = Replay( store );
		Check( failures, "second replay is idempotent", twice.Reports.Count == 1 && twice.Reports.OpenCount() == 0 );
	}

	static void StorageAndFallback( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		data.Reports.File( "22223333-0001", Reporter, TargetA, "first", Noon );
		data.MarkReports();
		SaveAll( data, store );
		Check( failures, "first save writes reports.a.json", store.Read( "superuser/reports.a.json" ) is not null );

		data.Reports.File( "22224444-0002", Reporter, TargetB, "second", Noon + 5 );
		data.MarkReports();
		SaveAll( data, store );
		Check( failures, "second save writes reports.b.json", store.Read( "superuser/reports.b.json" ) is not null );

		var reloaded = Load( store );
		Check( failures, "reports reload cleanly from A/B storage", reloaded.Reports.Count == 2 && reloaded.Reports.OpenCount() == 2 );

		// Corrupt the newest copy (b): loads copy a with a staff warning
		store.Write( "superuser/reports.b.json", "{damaged" );
		var fallback = Load( store );
		Check( failures, "damaged newest copy falls back with a warning", fallback.Reports.Count == 1 && fallback.HasWarnings );

		// Valid envelope with an invalid report payload in copy b also falls back to copy a
		var badData = new JsonObject();
		badData["reports"] = new JsonArray { new JsonObject() };
		store.Write( "superuser/reports.b.json", SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserReportsFormat.Kind, SuperuserReportsFormat.Schema, 9, badData ) ) );
		var rejected = Load( store );
		Check( failures, "invalid report body in newest copy falls back to copy a", rejected.Reports.Count == 1 && rejected.HasWarnings );
	}

	static void Handoff( List<string> failures )
	{
		Check( failures, "handoff allow-list carries reports copies", SuperuserHandoffFiles.IsCarried( "superuser/reports.a.json" )
			&& SuperuserHandoffFiles.IsCarried( "superuser/reports.b.json" ) );
		var host = new SuperuserHandoffStore( new SuperuserMemoryStore(), true );
		var data = Load( host );
		var journal = new SuperuserJournal();
		journal.Open( host, Noon );
		var saved = SuperuserJournalChange.Report( SuperuserReportChanges.File( "33334444-0001", Reporter, TargetA, "saved report", Noon ) );
		var committed = journal.Commit( host, saved ) is null && saved.Apply( data, Noon ) is null;
		SaveAll( data, host );
		journal.Drain( host, Noon );

		var pending = SuperuserJournalChange.Report( SuperuserReportChanges.File( "33335555-0002", Reporter, TargetB, "journaled report", Noon + 5 ) );
		var journaled = journal.Commit( host, pending ) is null && pending.Apply( data, Noon + 5 ) is null;

		var session = new SuperuserSessionStore();
		var hosts = new List<string>();
		var problem = SuperuserHandoffFiles.Receive( SuperuserHandoffFiles.Schema, true, Staff, 0, host.Carried, session, hosts );
		var taken = Replay( session );
		Check( failures, "saved and journaled reports survive host migration", committed && journaled && problem is null
			&& taken.Reports.OpenCount() == 2 && taken.Reports.ById( "33334444-0001" ) is not null && taken.Reports.ById( "33335555-0002" ) is not null );
	}

	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 60 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static SuperuserData Replay( SuperuserStore store )
	{
		var data = Load( store );
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		for ( var call = 0; call < 20 && !journal.Replay( store, data, Noon ); call++ ) { }
		return data;
	}

	static void SaveAll( SuperuserData data, SuperuserStore store )
	{
		for ( var call = 0; call < 30 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Reports: " + what );
	}
}

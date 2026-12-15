/// <summary>One kind that keeps failing to save never holds back the others, the audit log included.</summary>
public static class SuperuserDataSaveTests
{
	const long Noon = 1796472000;
	const string Player = "76561199000000001";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var data = new SuperuserData();
		for ( var frame = 0; frame < 50 && !data.Step( store, Noon ); frame++ ) { }
		store.RefusePrefix = "superuser/ranks";

		data.Ranks.AddUser( new SuperuserRankUser( Player ).Join( "moderator" ) );
		data.MarkRanks();
		data.Owners.Add( Player );
		data.MarkOwners();
		data.Audit.Append( store, SuperuserAuditEntry.Create( "a1", SuperuserAuditStage.Intent, Noon, Player, "Ralph", "rank", "", null, "", "" ) );
		var failed = 0;
		for ( var call = 0; call < 10; call++ )
			if ( data.SaveNext( store, Noon ) is not null ) failed++;

		Check( failures, "the others save while one keeps failing", data.IsLoaded && failed > 0 && store.Read( "superuser/owners.a.json" ) is not null
			&& store.Read( "superuser/audit/2026-12-05.a.json" ) is not null && store.Read( "superuser/ranks.a.json" ) is null );
		store.RefusePrefix = "";
		var failedAgain = false;
		for ( var call = 0; call < 20 && data.IsDirty; call++ ) failedAgain |= data.SaveNext( store, Noon ) is not null;
		Check( failures, "the failing kind saves once the disk takes it", !failedAgain && !data.IsDirty && store.Read( "superuser/ranks.a.json" ) is not null );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "DataSave: " + what );
	}
}

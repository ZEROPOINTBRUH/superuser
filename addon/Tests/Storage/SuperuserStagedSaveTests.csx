/// <summary>
/// The ledger saves over several frames: a change made while a save is under way isn't claimed by that save (so no
/// admin hears "saved" for it early), stays changed, and the next save writes it.
/// </summary>
public static class SuperuserStagedSaveTests
{
	const long Noon = 1796472000;
	const string Admin = "76561199000000001";
	const string Player = "76561199000000002";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var logged = data.Ledger.Log( "000000a1", SuperuserModerationKind.Note, Player, Admin, "first", "", 0, Noon ) is null;
		data.MarkModeration();
		var first = data.SavesStarted;
		var started = logged && data.SaveNext( store, Noon ) is null && data.LastKind == "" && data.IsDirty;

		started = started && data.Ledger.Log( "000000a2", SuperuserModerationKind.Note, Player, Admin, "second", "", 0, Noon ) is null;
		data.MarkModeration();
		var second = data.SavesStarted;
		for ( var call = 0; call < 10 && data.LastKind != "moderation"; call++ ) data.SaveNext( store, Noon );
		Check( failures, "the save under way holds the change made before it, not the one made during it", started
			&& data.LastSaveStarted > first && data.LastSaveStarted <= second && data.ChangedKinds().Contains( "moderation" )
			&& Load( store ).Ledger.Count == 1 );

		for ( var call = 0; call < 10 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
		Check( failures, "the next save writes the later change", !data.IsDirty && data.LastSaveStarted > second && Load( store ).Ledger.Count == 2 );
		return failures;
	}

	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 50 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "StagedSave: " + what );
	}
}

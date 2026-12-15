/// <summary>What <see cref="SuperuserDataLoadTests"/> keeps between frames.</summary>
public sealed class SuperuserDataLoadState
{
	public SuperuserMemoryStore Store = new SuperuserMemoryStore();
	public SuperuserData Data = new SuperuserData();
	public int Frames;
	public bool Loaded;
	public string Saved = "";
}

/// <summary>
/// A host with every file at its cap starts up frame by frame inside s&amp;box's instruction limit, loads all of it,
/// and saves a changed ledger (archive first) frame by frame too.
/// </summary>
public static class SuperuserDataLoadTests
{
	public const int StepBudget = 8000000;
	const long Noon = 1796472000;

	public static SuperuserDataLoadState Prepare()
	{
		var state = new SuperuserDataLoadState();
		var reason = new string( 'Ж', SuperuserModerationRecord.MaximumReasonLength );
		var ledger = new SuperuserModerationLedger();
		for ( var i = 0; i < SuperuserModerationLedger.MaximumRecords; i++ )
			ledger.Log( i.ToString( "x8" ), SuperuserModerationKind.Note, Player( i ), Player( 0 ), reason, "", 0, 1796000000 + i );
		var ranks = SuperuserDefaultRanks.Create();
		for ( var i = 0; i < SuperuserRanks.MaximumUsers; i++ ) ranks.AddUser( new SuperuserRankUser( Player( i ) ).Join( "admin" ) );
		var owners = new SuperuserOwners();
		owners.Add( Player( 1 ) );

		Save( state.Store, SuperuserModerationFormat.Kind, SuperuserModerationFormat.WriteSingle( ledger ) );
		Save( state.Store, SuperuserRanksFormat.Kind, SuperuserRanksFormat.WriteSingle( ranks ) );
		Save( state.Store, SuperuserOwnersFormat.Kind, SuperuserOwnersFormat.Write( owners ) );
		return state;
	}

	public static bool Step( SuperuserDataLoadState state )
	{
		state.Frames++;
		if ( !state.Loaded )
		{
			state.Loaded = state.Data.Step( state.Store, Noon );
			return false;
		}

		// The ledger is full: one more note prunes the oldest record, which reaches the archive before the ledger is saved
		var data = state.Data;
		if ( state.Saved == "" )
		{
			state.Saved = data.Ledger.Log( "f0000001", SuperuserModerationKind.Note, Player( 1 ), Player( 0 ), "late note", "", 0, Noon ) ?? "logged";
			data.MarkModeration();
			return false;
		}

		var failed = data.SaveNext( state.Store, Noon );
		if ( failed is not null ) state.Saved = failed;
		return failed is not null || !data.IsDirty;
	}

	public static List<string> Run( SuperuserDataLoadState state )
	{
		var failures = new List<string>();
		var data = state.Data;
		Check( failures, "everything at its cap loads", data.Ledger.Count == SuperuserModerationLedger.MaximumRecords
			&& data.Ranks.Users().Count == SuperuserRanks.MaximumUsers && data.Owners.Contains( Player( 1 ) ) );
		Check( failures, "the pruned record is archived and the ledger saved", state.Saved == "logged"
			&& state.Store.Files( "superuser/moderation-archive" ).Count == 1 && state.Data.Ledger.PendingPruned().Count == 0 && state.Store.Read( "superuser/moderation.b.json" ) is not null );
		Check( failures, "startup and the first save take a bounded number of frames", state.Frames < 400 );
		return failures;
	}

	static void Save( SuperuserMemoryStore store, string kind, JsonObject data )
	{
		var file = SuperuserDocumentFile.OfKind( kind, 1 );
		file.Open( store, Noon );
		var failed = file.Save( store, data );
		if ( failed is not null ) throw new Exception( failed );
	}

	static string Player( int index ) => (76561199010000000L + index).ToString();

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "DataLoad: " + what );
	}
}

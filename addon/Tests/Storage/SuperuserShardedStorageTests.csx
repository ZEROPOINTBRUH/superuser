/// <summary>What <see cref="SuperuserShardedStorageTests"/> keeps between frames.</summary>
public sealed class SuperuserShardedStorageState
{
	public SuperuserMemoryStore Store = new SuperuserMemoryStore();
	public SuperuserData Data;
	public int Stage;
	public int Frames;
	public bool Reloading;
	public string Failed;
	public List<string> Results = new List<string>();
}

/// <summary>
/// A full moderation history and full ranks in the single files of an older Superuser loads, is saved as shards (each within the
/// shard cap), loads back from them in the same order frame by frame, saves a new record by writing only the last
/// shard and the manifest, and a save cut short in a shard leaves the last saved state whole.
/// </summary>
public static class SuperuserShardedStorageTests
{
	public const int StepBudget = 8000000;
	const long Noon = 1796472000;

	public static SuperuserShardedStorageState Prepare()
	{
		var state = new SuperuserShardedStorageState();
		var reason = new string( 'Ж', SuperuserModerationRecord.MaximumReasonLength );
		var ledger = new SuperuserModerationLedger();
		for ( var i = 0; i < SuperuserModerationLedger.MaximumRecords; i++ )
			ledger.Log( i.ToString( "x8" ), SuperuserModerationKind.Note, Player( i ), Player( 0 ), reason, "", 0, 1796000000 + i );
		var ranks = SuperuserDefaultRanks.Create();
		for ( var i = 0; i < SuperuserRanks.MaximumUsers; i++ ) ranks.AddUser( new SuperuserRankUser( Player( i ) ).Join( "admin" ) );
		SaveSingle( state.Store, SuperuserModerationFormat.Kind, 2, SuperuserModerationFormat.WriteSingle( ledger ) );
		SaveSingle( state.Store, SuperuserRanksFormat.Kind, 1, SuperuserRanksFormat.WriteSingle( ranks ) );
		state.Data = new SuperuserData();
		return state;
	}

	public static bool Step( SuperuserShardedStorageState state )
	{
		state.Frames++;
		var data = state.Data;
		switch ( state.Stage )
		{
			case 0: if ( data.Step( state.Store, Noon ) ) state.Stage++; return false;
			case 1: return Save( state, true );
			case 2: return Reload( state );
			case 3: return Note( state, "f0000001" );
			case 4: return Save( state, false );
			case 5: return Note( state, "f0000002" );
			case 6: return Cut( state );
			case 7: return Reload( state );
		}

		return true;
	}

	public static List<string> Run( SuperuserShardedStorageState state )
	{
		var failures = new List<string>();
		var expected = new List<string> { "migrated", "reloaded 5000 00000000 00001387 ranks 4000", "wrote last shard and manifest", "cut short", "reloaded 5000 00000001 f0000001 ranks 4000" };
		for ( var i = 0; i < expected.Count; i++ )
			if ( i >= state.Results.Count || state.Results[i] != expected[i] ) failures.Add( $"ShardedStorage: expected {expected[i]}, got {(i < state.Results.Count ? state.Results[i] : "nothing")}" );
		if ( state.Failed is not null ) failures.Add( "ShardedStorage: " + state.Failed );
		return failures;
	}

	// Saves until clean; checks every shard file is within the cap
	static bool Save( SuperuserShardedStorageState state, bool migrating )
	{
		var failed = state.Data.SaveNext( state.Store, Noon );
		if ( failed is not null ) state.Failed = failed;
		if ( failed is not null || state.Data.IsDirty ) return failed is not null;
		if ( migrating ) state.Results.Add( Oversized( state.Store ) ?? "migrated" );
		else state.Results.Add( OnlyTail( state.Store ) );
		state.Stage++;
		return false;
	}

	static bool Reload( SuperuserShardedStorageState state )
	{
		if ( !state.Reloading ) state.Data = new SuperuserData();
		state.Reloading = true;
		if ( !state.Data.Step( state.Store, Noon ) ) return false;
		state.Reloading = false;
		var all = state.Data.Ledger.All();
		state.Results.Add( $"reloaded {all.Count} {all[0].Id} {all[all.Count - 1].Id} ranks {state.Data.Ranks.Users().Count}" );
		state.Stage++;
		return state.Stage > 7;
	}

	// One more note: the full ledger prunes its oldest record (archived first)
	static bool Note( SuperuserShardedStorageState state, string id )
	{
		state.Failed ??= state.Data.Ledger.Log( id, SuperuserModerationKind.Note, Player( 1 ), Player( 0 ), "late note", "", 0, Noon );
		state.Data.MarkModeration();
		state.Store.Written.Clear();
		state.Stage++;
		return false;
	}

	// The next save's first shard write is cut short, as a kill mid-write would
	static bool Cut( SuperuserShardedStorageState state )
	{
		state.Store.CutWrites = state.Store.Written.Count > 0 && state.Store.Written[state.Store.Written.Count - 1].StartsWith( "superuser/moderation-archive" );
		var failed = state.Data.SaveNext( state.Store, Noon );
		if ( failed is null ) return false;
		state.Store.CutWrites = false;
		state.Results.Add( "cut short" );
		state.Stage++;
		return false;
	}

	static string Oversized( SuperuserMemoryStore store )
	{
		var names = store.Files( "superuser/moderation" );
		if ( names.Count < 4 ) return $"only {names.Count} shard files";
		foreach ( var name in names )
			if ( store.Read( "superuser/moderation/" + name ).Length > SuperuserShardList.MaximumChars + 1000 ) return name + " is over the cap";
		return null;
	}

	static string OnlyTail( SuperuserMemoryStore store )
	{
		var shards = 0;
		var manifest = 0;
		foreach ( var path in store.Written )
		{
			if ( path.StartsWith( "superuser/moderation/" ) ) shards++;
			if ( path.StartsWith( "superuser/moderation." ) ) manifest++;
		}

		return shards <= 2 && manifest == 1 ? "wrote last shard and manifest" : $"wrote {shards} shard files, {manifest} manifests";
	}

	static void SaveSingle( SuperuserMemoryStore store, string kind, int schema, JsonObject data )
	{
		var file = SuperuserDocumentFile.OfKind( kind, schema );
		file.Open( store, Noon );
		var failed = file.Save( store, data );
		if ( failed is not null ) throw new Exception( failed );
	}

	static string Player( int index ) => (76561199010000000L + index).ToString();
}

/// <summary>What <see cref="SuperuserModerationSchema3Tests"/> keeps between frames.</summary>
public sealed class SuperuserModerationSchema3State
{
	public SuperuserMemoryStore Store = new SuperuserMemoryStore();
	public SuperuserData Data = new SuperuserData();
	public int Stage;
	public string Failed;
	public List<string> Results = new List<string>();
}

/// <summary>
/// A whole schema 3 moderation store (manifest and shards, records without an address or changes) opens, takes an
/// edit, is saved as schema 4 and reads back with the edit and every other record as it was.
/// </summary>
public static class SuperuserModerationSchema3Tests
{
	const long Noon = 1796472000;
	const int Records = 300;
	const string Admin = "76561199000000001";

	public static SuperuserModerationSchema3State Prepare() => new SuperuserModerationSchema3State();

	public static bool Step( SuperuserModerationSchema3State state )
	{
		switch ( state.Stage )
		{
			case 0: return Load( state );
			case 1: return Fill( state );
			case 2: return Save( state );
			case 3: return Downgrade( state );
			case 4: return Load( state );
			case 5: return Amend( state );
			case 6: return Save( state );
			case 7: state.Data = new SuperuserData(); state.Stage++; return false;
			case 8: return Load( state );
		}

		return true;
	}

	public static List<string> Run( SuperuserModerationSchema3State state )
	{
		var failures = new List<string>();
		if ( state.Failed is not null ) failures.Add( "ModerationSchema3: " + state.Failed );
		var ban = state.Data.Ledger.ById( "00000000" );
		var last = state.Data.Ledger.ById( (Records - 1).ToString( "x8" ) );
		var manifest = (state.Store.Read( "superuser/moderation.a.json" ) ?? "") + (state.Store.Read( "superuser/moderation.b.json" ) ?? "");
		if ( ban is null || ban.Reason != "Cheating, confirmed" || ban.EditCount != 1 || last is null || last.Reason != "Note 299"
			|| state.Data.Ledger.Count != Records || !manifest.Contains( "\"schema\":4" ) || state.Results.Count != 1 || state.Results[0] == "0 record shards" )
			failures.Add( $"ModerationSchema3: reloaded {state.Data.Ledger.Count} records, ban {ban?.Reason} ({ban?.EditCount} changes), results {string.Join( "; ", state.Results )}" );
		return failures;
	}

	static bool Load( SuperuserModerationSchema3State state )
	{
		if ( !state.Data.Step( state.Store, Noon ) ) return false;
		state.Stage++;
		return state.Stage > 8;
	}

	static bool Fill( SuperuserModerationSchema3State state )
	{
		var ledger = state.Data.Ledger;
		state.Failed ??= ledger.Restrict( "00000000", SuperuserModerationKind.Ban, Player( 0 ), Admin, "Cheating", "", SuperuserDuration.Permanent(), Noon - 1000 );
		for ( var i = 1; i < Records; i++ )
			state.Failed ??= ledger.Log( i.ToString( "x8" ), SuperuserModerationKind.Note, Player( i ), Admin, "Note " + i, "", 0, Noon - 1000 + i );
		state.Data.MarkModeration();
		state.Stage++;
		return state.Failed is not null;
	}

	static bool Save( SuperuserModerationSchema3State state )
	{
		var failed = state.Data.SaveNext( state.Store, Noon );
		if ( failed is not null ) state.Failed = failed;
		if ( failed is null && state.Data.IsDirty ) return false;
		state.Stage++;
		return failed is not null;
	}

	// Every moderation file as a schema 3 Superuser wrote it: schema 3, records without "ip" and "edits", no salt check
	static bool Downgrade( SuperuserModerationSchema3State state )
	{
		var store = state.Store;
		var paths = new List<string> { "superuser/moderation.a.json", "superuser/moderation.b.json" };
		foreach ( var name in store.Files( "superuser/moderation" ) ) paths.Add( "superuser/moderation/" + name );
		var records = 0;
		foreach ( var path in paths )
		{
			var text = store.Read( path );
			if ( text is null ) continue;
			var old = text.Replace( "\"schema\":4", "\"schema\":3" ).Replace( ",\"ip\":\"\",\"ipRank\":0,\"policy\":0,\"edits\":[]", "" );
			var check = old.IndexOf( ",\"saltCheck\":" );
			if ( check >= 0 ) old = old.Remove( check, ",\"saltCheck\":\"00000000\"".Length );
			if ( old.Length < text.Length && path.Contains( "/records-" ) ) records++;
			store.Write( path, old );
		}

		state.Results.Add( $"{records} record shards" );
		state.Data = new SuperuserData();
		state.Stage++;
		return false;
	}

	static bool Amend( SuperuserModerationSchema3State state )
	{
		var ledger = state.Data.Ledger;
		if ( ledger.Count != Records || ledger.ById( "00000000" ).Reason != "Cheating" ) state.Failed ??= $"schema 3 store read {ledger.Count} records";
		else
		{
			var edit = ledger.DraftAmend( "00000000", "e1", Admin, SuperuserModerationEdit.ReasonField, "Cheating, confirmed", Noon );
			state.Failed ??= ledger.Amend( "00000000", edit );
			state.Data.MarkModeration();
		}

		state.Stage++;
		return state.Failed is not null;
	}

	static string Player( int i ) => "765611991" + (10000000 + i);
}

/// <summary>
/// Modules' saved state survives a crash: a journaled setting change replays into the next start and then saves into
/// the module's settings file; a module file written through the journal ends at its newest write after a crash
/// (also when the last write never reached its copies, and after a delete); a default grant applies once, so an
/// owner's revoke sticks, and is remembered in the ranks file (older ranks files still load).
/// </summary>
public static class SuperuserModuleStateTests
{
	const long Noon = 1796472000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		Settings( failures );
		GameSettings( failures );
		Files( failures );
		Grants( failures );
		return failures;
	}

	static void Settings( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var journal = Opened( store );
		var change = SuperuserModuleChanges.Setting( "example", new List<string> { "example.maxprops", "example.maxprops" },
			new List<string> { "", "moderator" }, new List<string> { "20", "50" } );
		var committed = journal.Commit( store, SuperuserJournalChange.ModuleState( change ) ) is null
			&& SuperuserJournalChange.ModuleState( change ).Apply( data, Noon ) is null;
		var preset = SuperuserJournalChange.ModuleState( SuperuserModuleChanges.Preset( "example", "night", new Dictionary<string, string> { ["example.maxprops"] = "3" } ) );
		committed = committed && journal.Commit( store, preset ) is null && preset.Apply( data, Noon ) is null;

		var after = Replayed( store );
		var values = after.Settings.Find( "example" );
		Check( failures, "a journaled setting change survives a crash", committed && values is not null && values.Value( "example.maxprops" ) == "20"
			&& values.Override( "example.maxprops", "moderator" ) == "50" && values.HasPreset( "night" ) );
		for ( var call = 0; call < 20 && after.IsDirty; call++ ) after.SaveNext( store, Noon );
		foreach ( var name in store.Files( SuperuserJournal.Folder ) ) store.Delete( SuperuserJournal.Folder + "/" + name );
		var saved = Load( store ).Settings.Find( "example" );
		Check( failures, "settings save into the module's file", store.Read( "superuser/modules/example/settings.a.json" ) is not null && saved is not null
			&& saved.Override( "example.maxprops", "moderator" ) == "50" && saved.Preset( "night" )["example.maxprops"] == "3" );
	}

	static void GameSettings( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var props = new SuperuserSettingDefinition( "sandbox", "sandbox.limit.props", "integer", "200", -1, 400, "", "", "", "Props", "", false );
		var pvp = new SuperuserSettingDefinition( "sandbox", "sandbox.allow.pvp", "bool", "true", 0, 0, "", "", "", "PvP", "", false );
		var journal = Opened( store );
		var saved = journal.Commit( store, SuperuserSettingsFiles.GameChange( props.Key, "-1" ) ) is null
			&& journal.Commit( store, SuperuserSettingsFiles.GameChange( props.Key, "0" ) ) is null;
		var after = Replayed( store );
		Check( failures, "only explicitly changed game settings replay, including zero", saved && after.Settings.GameValue( props ) == "0"
			&& after.Settings.GameValue( pvp ) is null );
		var reset = SuperuserSettingsFiles.GameChange( props.Key, props.Default );
		var toggle = SuperuserSettingsFiles.GameChange( pvp.Key, "false" );
		var applied = reset.Apply( after, Noon ) is null && toggle.Apply( after, Noon ) is null;
		for ( var call = 0; call < 20 && after.IsDirty; call++ ) after.SaveNext( store, Noon );
		var files = Load( store ).Settings;
		Check( failures, "a reset supersedes the old limit and a false toggle survives disk reload", applied
			&& files.GameValue( props ) == "200" && files.GameValue( pvp ) == "false" );

		var values = files.Module( SuperuserSettingsFiles.GameModule );
		values.Set( props.Key, "", "401" );
		values.Set( props.Key, "admin", "10" );
		values.Set( pvp.Key, "", "unknown" );
		var other = new SuperuserSettingDefinition( "example", "example.text", "text", "", 0, 0, "", "", "", "Other", "", false );
		values.Set( other.Key, "", "untyped" );
		Check( failures, "a stale range, a rank override, invalid toggles and untyped entries cannot set game values",
			files.GameValue( props ) is null && files.GameValue( pvp ) is null && files.GameValue( other ) is null );
	}

	static void Files( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var journal = Opened( store );
		var written = Write( store, data, journal, "{\"count\":1}", true ) && Write( store, data, journal, "{\"count\":2}", true )
			&& Write( store, data, journal, "{\"count\":3}", false );
		Check( failures, "a module file ends at its newest write after a crash", written && Replayed( store ).ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":3}"
			&& data.ModuleData.Check( store, "example", "hellos", "[1]", Noon ) is not null && data.ModuleData.Check( store, "example", "settings", "{}", Noon ) is not null );
		var deleted = Write( store, Load( store ), journal, null, true );
		Check( failures, "a deleted module file stays deleted after a crash", deleted && Replayed( store ).ModuleData.Read( store, "example", "hellos", Noon ) is null
			&& Replayed( store ).ModuleData.Names( store, "example" ).Count == 0 );

		// A write the journal holds but the disk refused waits, reads see it, and the next save writes it
		var later = Load( store );
		store.RefusePrefix = "superuser/modules/example/";
		var refused = later.ModuleData.Apply( store, "example", "hellos", "{\"count\":9}", 1, Noon ) is not null;
		later.ModuleData.Defer( "example", "hellos", "{\"count\":9}", 1 );
		var seen = later.ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":9}" && later.IsDirty;
		store.RefusePrefix = "";
		for ( var call = 0; call < 20 && later.IsDirty; call++ ) later.SaveNext( store, Noon );
		Check( failures, "a refused module write waits and saves later", refused && seen && !later.IsDirty
			&& Load( store ).ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":9}" );
		// The disk refuses: two writes wait with the same generation; after a crash the newest one wins
		var crashing = Load( store );
		var log = Opened( store );
		store.RefusePrefix = "superuser/modules/example/";
		var both = Deferred( store, crashing, log, "{\"count\":10}" ) && Deferred( store, crashing, log, "{\"count\":11}" );
		store.RefusePrefix = "";
		Check( failures, "the newest of two waiting writes wins after a crash", both
			&& Replayed( store ).ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":11}" );

		// Replay itself refused: the write waits (unsaved, so the journal keeps it) and lands once the disk takes it
		store.RefusePrefix = "superuser/modules/example/";
		var waiting = Replayed( store );
		var held = waiting.IsDirty && waiting.ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":11}";
		store.RefusePrefix = "";
		for ( var call = 0; call < 20 && waiting.IsDirty; call++ ) waiting.SaveNext( store, Noon );
		Check( failures, "a write replay can't land waits and saves later", held && !waiting.IsDirty
			&& Load( store ).ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":11}" );

		// Both copies damaged: the module can still delete or rewrite the file (the damaged copies are kept aside)
		store.Damage( "superuser/modules/example/hellos.a.json", "{" );
		store.Damage( "superuser/modules/example/hellos.b.json", "{" );
		var fresh = Load( store );
		var rewritten = fresh.ModuleData.Check( store, "example", "hellos", "{\"count\":1}", Noon ) is null
			&& fresh.ModuleData.Apply( store, "example", "hellos", "{\"count\":1}", 1, Noon ) is null;
		Check( failures, "a file with no good copy can be written again", rewritten && Load( store ).ModuleData.Read( store, "example", "hellos", Noon ) == "{\"count\":1}" );

		// A journaled write to a newer Superuser's file never lands: it is reported (the journal keeps it aside), the drain isn't held
		var newer = "{\"kind\":\"moduledata\",\"schema\":99,\"generation\":5,\"data\":{}}";
		store.Damage( "superuser/modules/example/hellos.a.json", newer );
		var aside = Opened( store );
		var queued = aside.Commit( store, SuperuserJournalChange.ModuleState( SuperuserModuleChanges.Data( "example", "hellos", 9, "{\"count\":2}" ) ) ) is null;
		var after = Replayed( store );
		Check( failures, "a write that can never land doesn't hold the journal", queued && !after.IsDirty
			&& after.ModuleData.WriteProblem( "example", "hellos" ) is not null );
	}

	// A live write the disk refused: journaled, then waiting
	static bool Deferred( SuperuserStore store, SuperuserData data, SuperuserJournal journal, string json )
	{
		var files = data.ModuleData;
		var generation = files.NextGeneration( store, "example", "hellos", Noon );
		if ( journal.Commit( store, SuperuserJournalChange.ModuleState( SuperuserModuleChanges.Data( "example", "hellos", generation, json ) ) ) is not null ) return false;
		if ( files.Apply( store, "example", "hellos", json, generation, Noon ) is null ) return false;
		files.Defer( "example", "hellos", json, generation );
		return true;
	}

	// Journals a write; applies it only when asked (else the process "dies" before the copies are written)
	static bool Write( SuperuserStore store, SuperuserData data, SuperuserJournal journal, string json, bool apply )
	{
		var files = data.ModuleData;
		var generation = files.NextGeneration( store, "example", "hellos", Noon );
		if ( journal.Commit( store, SuperuserJournalChange.ModuleState( SuperuserModuleChanges.Data( "example", "hellos", generation, json ) ) ) is not null ) return false;
		return !apply || files.Apply( store, "example", "hellos", json, generation, Noon ) is null;
	}

	static void Grants( List<string> failures )
	{
		var store = new SuperuserMemoryStore();
		var data = Load( store );
		var granted = SuperuserJournalChange.DefaultGrant( "example.hello", "player" ).Apply( data, Noon ) is null
			&& data.Ranks.Group( "player" ).Permissions.Effect( "example.hello" ) == SuperuserPermissionEffect.Allow;
		data.Ranks.Group( "player" ).Permissions.Set( "example.hello", SuperuserPermissionEffect.Unset );
		data.Ranks.Validate();
		SuperuserJournalChange.DefaultGrant( "example.hello", "player" ).Apply( data, Noon );
		Check( failures, "a default grant applies once, so a revoke sticks", granted
			&& data.Ranks.Group( "player" ).Permissions.Effect( "example.hello" ) == SuperuserPermissionEffect.Unset );
		for ( var call = 0; call < 20 && data.IsDirty; call++ ) data.SaveNext( store, Noon );
		Check( failures, "applied grants are remembered in the ranks file", Load( store ).Ranks.IsDefaulted( "example.hello" ) );

		// A schema 2 file (one file, before sharding) with a revoked default grant: migrated to the sharded schema, the revoke holds
		var revoked = SuperuserDefaultRanks.Create();
		revoked.MarkDefaulted( "example.hello" );
		var older = SuperuserRanksFormat.WriteSingle( revoked );
		var oldStore = new SuperuserMemoryStore();
		oldStore.Write( "superuser/ranks.a.json", SuperuserDocumentFormat.Write( new SuperuserDocument( SuperuserRanksFormat.Kind, 2, 1, older ) ) );
		var migrating = Load( oldStore );
		migrating.MarkRanks();
		for ( var call = 0; call < 200 && migrating.IsDirty; call++ ) migrating.SaveNext( oldStore, Noon );
		var migrated = Load( oldStore );
		var manifest = (oldStore.Read( "superuser/ranks.a.json" ) ?? "") + (oldStore.Read( "superuser/ranks.b.json" ) ?? "");
		Check( failures, "a revoked default grant survives the move to sharded ranks", manifest.Contains( "\"schema\":" + SuperuserRanksFormat.Schema )
			&& migrated.Ranks.IsDefaulted( "example.hello" ) && migrated.Ranks.Group( "player" ).Permissions.Effect( "example.hello" ) == SuperuserPermissionEffect.Unset
			&& migrated.Ranks.Group( "moderator" ) is not null );
	}

	static SuperuserJournal Opened( SuperuserStore store )
	{
		var journal = new SuperuserJournal();
		journal.Open( store, Noon );
		return journal;
	}

	static SuperuserData Replayed( SuperuserStore store )
	{
		var data = Load( store );
		var journal = Opened( store );
		for ( var call = 0; call < 20 && !journal.Replay( store, data, Noon ); call++ ) { }
		return data;
	}

	static SuperuserData Load( SuperuserStore store )
	{
		var data = new SuperuserData();
		for ( var frame = 0; frame < 60 && !data.Step( store, Noon ); frame++ ) { }
		return data;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "ModuleState: " + what );
	}
}

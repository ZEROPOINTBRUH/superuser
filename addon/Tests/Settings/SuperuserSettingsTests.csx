/// <summary>
/// Module settings: values are refused outside their kind, range and choices; a player gets the value of their
/// highest rank with one of its own; a saved value that no longer fits falls back to the default; a preset matches
/// on the keys it sets only.
/// </summary>
public static class SuperuserSettingsTests
{
	const string Moderator = "76561199000000001";
	const string Owner = "76561199000000002";
	const string Plain = "76561199000000003";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var limit = new SuperuserSettingDefinition( "example", "example.maxprops", "integer", "10", 0, 100, "", "Limits", "", "Props", "", false );
		var ratio = new SuperuserSettingDefinition( "example", "example.ratio", "number", "0.5", 0, 1, "", "Limits", "", "Ratio", "", false );
		var mode = new SuperuserSettingDefinition( "example", "example.mode", "choice", "normal", 0, 0, "normal,Strict", "Limits", "", "Mode", "", true );
		var exempt = new SuperuserSettingDefinition( "example", "example.exempt", "list", "", 0, 0, "", "Exempt", "", "Exempt", "", false );
		Check( failures, "values outside the kind, range or choices are refused", limit.Refusal( "101" ) is not null && limit.Refusal( "2.5" ) is not null
			&& ratio.Refusal( "1.5" ) is not null && mode.Refusal( "lax" ) is not null && limit.Refusal( "100" ) is null );
		Check( failures, "values are made canonical", mode.Canonical( "strict" ) == "Strict" && ratio.Canonical( "+.50" ) == "0.5"
			&& exempt.Canonical( " admin, moderator ,admin,," ) == "admin,moderator" );
		Check( failures, "a declaration that doesn't fit throws", Throws( () => new SuperuserSettingDefinition( "example", "other.key", "bool", "true", 0, 0, "", "", "", "T", "", false ) )
			&& Throws( () => new SuperuserSettingDefinition( "example", "example.x", "integer", "500", 0, 100, "", "", "", "T", "", false ) ) );

		ListEdits( failures, exempt, mode );

		var files = new SuperuserSettingsFiles();
		var saved = files.Module( "example" );
		saved.Set( "example.maxprops", "", "20" );
		saved.Set( "example.maxprops", "moderator", "50" );
		saved.Set( "example.maxprops", "player", "5" );
		saved.Set( "example.ratio", "", "7" );
		var registry = new SuperuserSettingRegistry();
		registry.Declare( limit, files );
		registry.Declare( ratio, files );
		registry.Declare( mode, files );
		var moderator = new List<string> { "moderator", "player" };
		var admin = new List<string> { "admin", "moderator", "player" };
		Check( failures, "the highest rank with its own value wins", registry.NumberFor( "example.maxprops", moderator ) == 50
			&& registry.NumberFor( "example.maxprops", admin ) == 50 && registry.ValueFor( "example.maxprops", new List<string> { "player" } ) == "5"
			&& registry.Number( "example.maxprops" ) == 20 );
		Check( failures, "a saved value that no longer fits uses the default", registry.Value( "example.ratio" ) == "0.5" );

		registry.DeclarePreset( "example", "strict", "example.maxprops", "20" );
		registry.DeclarePreset( "example", "strict", "example.mode", "Strict" );
		registry.DeclarePreset( "example", "lenient", "example.maxprops", "20" );
		Check( failures, "a preset matches on the keys it sets in the group", registry.PresetOf( "example", "", files ) == "lenient"
			&& registry.PresetOf( "example", "Limits", files ) == "lenient" && registry.PresetOf( "example", "Exempt", files ) == "" );

		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddUser( new SuperuserRankUser( Moderator ).Join( "moderator" ) );
		ranks.AddUser( new SuperuserRankUser( Owner ).Join( "admin" ) );
		var owners = new SuperuserOwners();
		owners.Add( Owner );
		var resolver = new SuperuserRankResolver( ranks, owners, SuperuserPermissions.All(), false );
		Check( failures, "a rank uses its own override, then its parents, owners first", string.Join( ",", resolver.SettingRanks( Moderator ) ) == "moderator,player"
			&& string.Join( ",", resolver.SettingRanks( Plain ) ) == "player" && string.Join( ",", resolver.SettingRanks( Owner ) ) == "owner,admin,moderator,player" );
		var tiny = new SuperuserSettingDefinition( "example", "example.tiny", "number", "0.5", -1, 1, "", "", "", "Tiny", "", false );
		var big = new SuperuserSettingDefinition( "example", "example.big", "integer", "0", -999999999999999, 999999999999999, "", "", "", "Big", "", false );
		Check( failures, "canonical numbers read back", RoundTrips( tiny, "0.00001" ) && RoundTrips( tiny, "-0.5" ) && RoundTrips( tiny, "0.3" )
			&& RoundTrips( big, "-999999999999999" ) && tiny.Canonical( "0.00001" ) == "0.00001" && tiny.Canonical( "-0.5" ) == "-0.5" );

		var many = new SuperuserSettingRegistry();
		var empty = new SuperuserSettingsFiles();
		for ( var m = 0; m < 4; m++ )
			for ( var i = 0; i < SuperuserSettingRegistry.MaximumPerModule; i++ )
				many.Declare( new SuperuserSettingDefinition( "m" + m, $"m{m}.s{i}", "integer", "1", 0, 9, "", "", "", "S", "", false ), empty );
		Check( failures, "every setting the caps allow can be declared in one go", many.Count == SuperuserSettingRegistry.MaximumSettings );

		// "May change any setting" for a full server of players, cold, without walking the setting keys
		var known = SuperuserPermissions.All();
		for ( var i = 0; i < 2560; i++ ) known.Add( $"admin.settings.m.s{i}" );
		var crowd = SuperuserDefaultRanks.Create();
		crowd.AddGroup( new SuperuserGroup( "tuner", 5 ).Inherit( SuperuserRanks.PlayerGroup ).Allow( "admin.settings.m.s7" ) );
		for ( var p = 0; p < 64; p++ ) crowd.AddUser( new SuperuserRankUser( "765611990000001" + (10 + p) ).Join( p == 0 ? "tuner" : "moderator" ) );
		var checker = new SuperuserRankResolver( crowd, new SuperuserOwners(), known, false );
		var allowed = 0;
		for ( var p = 0; p < 64; p++ )
			if ( checker.MayChangeAnySetting( "765611990000001" + (10 + p) ) ) allowed++;
		Check( failures, "who may change any setting is answered per player, not per key", allowed == 1 );

		// A module with an owners-only setting: only owners use its presets (they'd set it too)
		var core = new SuperuserSettingRegistry();
		core.Declare( new SuperuserSettingDefinition( "audit", "audit.retention_days", "integer", "180", 7, 3650, "", "", "", "Days", "", false ).ForOwners(), empty );
		core.Declare( limit, empty );
		Check( failures, "presets of owners-only settings are for owners only", core.PresetRefusal( "audit", false ) is not null
			&& core.PresetRefusal( "audit", true ) is null && core.PresetRefusal( "example", false ) is null );
		return failures;
	}

	static void ListEdits( List<string> failures, SuperuserSettingDefinition exempt, SuperuserSettingDefinition mode )
	{
		var files = new SuperuserSettingsFiles();
		var registry = new SuperuserSettingRegistry();
		var models = new SuperuserSettingDefinition( "propprotection", "propprotection.blocked_models", "list", "", 0, 0, "", "", "", "Models", "", false );
		var key = models.Key;
		var saved = files.Module( models.Module );
		var folder = "models/" + new string( 'a', 180 ) + "/";
		var original = folder + "one.vmdl," + folder + "two.vmdl," + folder + "three.vmdl";
		saved.Set( key, "", original );
		saved.Set( key, "moderator", "own.vmdl" );
		registry.Declare( models, files );
		var first = new SuperuserSettingListEdit( registry, models, "Blue Chair.vmdl", true );
		if ( first.Problem is null ) saved.Set( key, "", first.Value );
		registry.Refresh( files, key );
		var second = new SuperuserSettingListEdit( registry, models, "desk.vmdl", true );
		if ( second.Problem is null ) saved.Set( key, "", second.Value );
		registry.Refresh( files, key );
		var undo = new SuperuserSettingListEdit( registry, models, "blue chair.vmdl", false );
		Check( failures, "one admin's undo keeps another's add on a list longer than a command token",
			first.Value == original + ",Blue Chair.vmdl" && undo.Item == "Blue Chair.vmdl" && undo.Value == original + ",desk.vmdl"
			&& registry.ValueFor( key, new List<string> { "moderator" } ) == "own.vmdl" );
		Check( failures, "repeated adds and stale removals don't replace a list",
			new SuperuserSettingListEdit( registry, models, "DESK.vmdl", true ).NoChange
			&& new SuperuserSettingListEdit( registry, models, "gone.vmdl", false ).NoChange );
		saved.Set( key, "", "a.vmdl; b.vmdl" );
		registry.Refresh( files, key );
		var legacy = new SuperuserSettingListEdit( registry, models, "b.vmdl", false );
		if ( legacy.Problem is null ) saved.Set( key, "", legacy.Value );
		registry.Refresh( files, key );
		Check( failures, "legacy entries can be removed individually, down to an empty list",
			legacy.Value == "a.vmdl" && new SuperuserSettingListEdit( registry, models, "a.vmdl", false ).Value == "" );
		Check( failures, "list edits take one valid entry only", new SuperuserSettingListEdit( registry, mode, "Strict", true ).Problem is not null
			&& new SuperuserSettingListEdit( registry, models, " ", true ).Problem is not null
			&& new SuperuserSettingListEdit( registry, models, "a,b", false ).Problem is not null
			&& new SuperuserSettingListEdit( registry, models, "a;b", true ).Problem is not null
			&& new SuperuserSettingListEdit( registry, models, "a\nb", true ).Problem is not null );
		var full = new List<string>();
		for ( int i = 0; i < 17; i++ ) full.Add( new string( 'x', 250 ) + i );
		Check( failures, "asset paths have room without relaxing unrelated or total storage limits",
			exempt.Refusal( folder ) is not null && models.Refusal( new string( 'x', 256 ) ) is null
			&& models.Refusal( new string( 'x', 257 ) ) is not null && models.Refusal( string.Join( ",", full ) ) is not null );
	}

	static bool RoundTrips( SuperuserSettingDefinition definition, string value )
		=> definition.Refusal( value ) is null && definition.Refusal( definition.Canonical( value ) ) is null;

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
		if ( !ok ) failures.Add( "Settings: " + what );
	}
}

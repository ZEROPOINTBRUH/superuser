/// <summary>Host-only. Check before placement, then check the actual batch as one unit (including expanded dupes).</summary>
public sealed class SuperuserGameplayLimits
{
	public const string Build = "gameplay.build";
	public const string Lift = "gameplay.lift_players";
	public const string BypassRules = "gameplay.bypass_rules";
	const string Bypass = "gameplay.bypass_limits";
	const string Dupe = "gameplay.max_dupe_objects";
	const string PlayerScale = "gameplay.max_player_scale";
	const string EntityScale = "gameplay.max_entity_scale";
	const string BlockRate = "gameplay.block_rate";
	const string RopeRate = "gameplay.rope_rate";
	const string ButtonRate = "gameplay.button_rate";
	const int MaxBatch = 4096;
	static readonly string[] Names = new[] { "props", "entities", "blocks", "buttons", "ropes", "npcs", "vehicles", "lights" };
	static readonly string[] Keys = new[] { "gameplay.max_props", "gameplay.max_entities", "gameplay.max_blocks", "gameplay.max_buttons", "gameplay.max_ropes", "gameplay.max_npcs", "gameplay.max_vehicles", "gameplay.max_lights" };

	public SuperuserGameplayZones Zones { get; private set; } = new SuperuserGameplayZones();
	SuperuserGameplayPlaced _placed = new SuperuserGameplayPlaced();
	int _nativeProps = -1;
	float _readAt = -100f;

	public static void Declare()
	{
		const string group = "Rank limits";
		Superuser.Setting( Build, "bool", "true", 0, 0, "", group, "settings", "Build blocks", "Allow the builder tool, block spawns and blocks in dupes. Leave Sandbox building enabled for rank exceptions.", false );
		Superuser.Setting( Lift, "bool", "true", 0, 0, "", group, "settings", "Lift players", "Let this rank lift players with the physgun. Keep Sandbox’s Physgun Players on and restrict ranks here. Higher ranks remain protected.", false );
		Superuser.Setting( BypassRules, "bool", "false", 0, 0, "", group, "settings", "Bypass gameplay restrictions", "For trusted ranks: ignore Gameplay tool, weapon, spawn, building, carrying, lifting and noclip restrictions. Does not override Sandbox, protection or limits.", false );
		Superuser.Setting( Bypass, "bool", "false", 0, 0, "", group, "settings", "Bypass rank limits", "Ignore Gameplay counts, rates, dupe and scale caps. Sandbox server limits still apply. Set those at the highest allowance needed.", false );
		for ( int i = 0; i < Keys.Length; i++ )
		{
			var initial = DefaultCount( i );
			Superuser.Setting( Keys[i], "integer", initial, 0, 8192, "", group, "settings", "Max " + Names[i],
				"Per player. This number is the saved cap even when Sandbox has no matching limit. 0 allows none. Buttons also use prop slots. Sandbox limits still apply.", false );
		}
		Superuser.Setting( Dupe, "integer", "128", 0, MaxBatch, "", group, "settings", "Max objects per dupe", "Includes nested objects. Zero disables pastes.", false );
		Superuser.Setting( PlayerScale, "number", "2", 1, 100, "", group, "settings", "Max player scale", "Largest scale on any axis. 1 is normal size.", false );
		Superuser.Setting( EntityScale, "number", "5", 1, 100, "", group, "settings", "Max entity scale", "Largest scale on any axis of a player's placed objects, including props.", false );
		Rate( BlockRate, "Blocks", "8" );
		Rate( RopeRate, "Ropes", "3" );
		Rate( ButtonRate, "Buttons", "4" );
	}

	// Saved counts used when the server has no live limit to read. Props, NPCs, vehicles and lights match Sandbox's own.
	static string DefaultCount( int kind )
	{
		if ( kind == SuperuserGameplayBudget.Buttons || kind == SuperuserGameplayBudget.Ropes ) return "32";
		if ( kind == SuperuserGameplayBudget.Npcs ) return "10";
		if ( kind == SuperuserGameplayBudget.Vehicles ) return "4";
		if ( kind == SuperuserGameplayBudget.Lights ) return "8";
		return "200";
	}

	static void Rate( string key, string title, string initial )
	{
		Superuser.Setting( key, "integer", initial, 0, 128, "", "Rank limits", "settings", title + " per second", "Per player, including dupes. How many they may place in a one-second burst. 0 stops them.", false );
	}

	public static bool Allowed( string key, Connection player )
	{
		if ( key is not null && key.StartsWith( "gameplay.spawn_" ) && !Superuser.SettingBool( "gameplay.enforce_spawns" ) ) return true;
		return Superuser.SettingBoolFor( key, player ) || Superuser.SettingBoolFor( BypassRules, player );
	}

	public static bool ToolAllowed( Connection player, string name )
	{
		if ( !Superuser.SettingBool( "gameplay.enforce_tools" ) ) return true;
		if ( Superuser.SettingBoolFor( BypassRules, player ) ) return true;
		return SuperuserGameplayNames.Allows( name, Superuser.SettingFor( SuperuserGameplaySettings.ToolsAllowed, player ), Superuser.SettingFor( SuperuserGameplaySettings.ToolsDenied, player ) );
	}

	public static float Scale( Connection player, bool body ) => Superuser.SettingBoolFor( Bypass, player ) ? 0f : SuperuserGameplaySettings.Number( body ? PlayerScale : EntityScale, player );

	public static void ClampScale( GameObject go, float max )
	{
		if ( max <= 0f || go.IsProxy ) return;
		var scale = go.WorldScale;
		var largest = MathF.Max( MathF.Abs( scale.x ), MathF.Max( MathF.Abs( scale.y ), MathF.Abs( scale.z ) ) );
		if ( !float.IsFinite( largest ) ) go.WorldScale = Vector3.One;
		else if ( largest > max ) go.WorldScale = scale * (max / largest);
	}

	public void Begin( Scene scene )
	{
		Zones.Load( scene );
		_placed.Restore( scene );
	}

	public void Tick( Scene scene )
	{
		if ( !Superuser.IsReady() ) return;
		Zones.Tick( scene );
		_placed.Tick( Zones );
	}

	public void Left( Connection player )
	{
		_placed.Left( player );
		Zones.Left( player );
	}

	// Sandbox charges buttons to constraints, not props. Respect its last known ceiling even without a rank cap.
	int NativeProps()
	{
		if ( RealTime.Now - _readAt < 1f ) return _nativeProps;
		_readAt = RealTime.Now;
		var host = SuperuserHost.Find( Game.ActiveScene );
		var item = host.State.Settings.GameSetting( host, "sandbox.limit.props" );
		if ( item is null ) return -1;
		var value = item["value"] ?? item["last"] ?? item["default"];
		_nativeProps = value is null ? -1 : int.Parse( value.GetValue<string>() );
		return _nativeProps;
	}

	string Check( Connection player, int kind, int count, bool charge )
	{
		if ( kind == SuperuserGameplayBudget.Blocks && !Allowed( Build, player ) ) return "Building blocks are disabled for your rank.";
		if ( kind == SuperuserGameplayBudget.Buttons && !Allowed( SuperuserGameplaySettings.SpawnEntities, player ) ) return "You can't place buttons here.";
		var budget = _placed.Budget( player );
		if ( kind == SuperuserGameplayBudget.Buttons || (kind == SuperuserGameplayBudget.Props && budget.Live[SuperuserGameplayBudget.Buttons] > 0) )
		{
			if ( !Allowed( SuperuserGameplaySettings.SpawnProps, player ) ) return "Buttons and props share prop slots.";
			if ( !budget.Fits( SuperuserGameplayBudget.Props, count, NativeProps() ) ) return "Sandbox prop limit reached (including buttons).";
		}
		if ( Superuser.SettingBoolFor( Bypass, player ) ) return null;
		if ( kind == SuperuserGameplayBudget.Buttons && !budget.Fits( SuperuserGameplayBudget.Props, count, (int)Superuser.SettingNumberFor( Keys[0], player ) ) ) return "Prop limit reached (including buttons).";
		var maximum = (int)Superuser.SettingNumberFor( Keys[kind], player );
		if ( !budget.Fits( kind, count, maximum ) ) return "Your limit for " + Names[kind] + " is " + maximum + ".";
		if ( !charge ) return null;
		var rate = kind == SuperuserGameplayBudget.Blocks ? BlockRate : kind == SuperuserGameplayBudget.Buttons ? ButtonRate : kind == SuperuserGameplayBudget.Ropes ? RopeRate : null;
		if ( rate is not null && !budget.Spend( kind, count, (int)Superuser.SettingNumberFor( rate, player ), RealTime.NowDouble ) ) return "Placement rate exceeded for " + Names[kind] + ".";
		return null;
	}

	public string Tool( IToolActionEvents.ActionData e )
	{
		if ( e.UpdatingExisting || e.Input == ToolInput.Reload ) return null;
		if ( e.Tool is BuilderTool ) return Check( e.Player, SuperuserGameplayBudget.Blocks, 1, true );
		if ( e.Tool is RopeTool ) return Check( e.Player, SuperuserGameplayBudget.Ropes, 1, true );
		if ( e.Tool is ButtonTool ) return Check( e.Player, SuperuserGameplayBudget.Buttons, 1, true );
		if ( e.Tool is LightTool ) return Check( e.Player, SuperuserGameplayBudget.Lights, 1, false );
		return null;
	}

	int MaxDupe( Connection player ) => Superuser.SettingBoolFor( Bypass, player ) ? MaxBatch : (int)Superuser.SettingNumberFor( Dupe, player );

	public string Spawn( Global.ISpawnEvents.SpawnData e )
	{
		var dupe = e.Spawner as DuplicatorSpawner;
		if ( dupe is not null )
		{
			var max = MaxDupe( e.Player );
			if ( max == 0 || dupe.Dupe is null || !SuperuserGameplayBudget.FitsDupe( dupe.Dupe.Objects, max ) ) return $"This rank can paste up to {max} objects at once.";
			var blocks = dupe.BuilderBlocks.Count;
			return blocks > 0 ? Check( e.Player, SuperuserGameplayBudget.Blocks, blocks, true ) : null;
		}
		if ( e.Spawner is BuilderSpawner ) return Check( e.Player, SuperuserGameplayBudget.Blocks, 1, true );
		if ( e.Spawner is PropSpawner || e.Spawner is MountSpawner )
		{
			if ( Zones.Contains( e.Transform.Position, e.Transform.Position ) ) return "This area is prop-free.";
			return Check( e.Player, SuperuserGameplayBudget.Props, 1, false );
		}
		return null;
	}

	public string Placed( Connection player, List<GameObject> roots, bool dupe )
	{
		var max = dupe ? MaxDupe( player ) : MaxBatch;
		var refusal = _placed.Prepare( roots, max, Zones );
		if ( refusal is not null ) return refusal;
		for ( int i = 0; i < SuperuserGameplayBudget.Kinds; i++ )
		{
			var count = _placed.Pending[i];
			if ( count == 0 ) continue;
			// Neither kind is tracked until the entire paste passes. Include both in the shared cap.
			if ( i == SuperuserGameplayBudget.Buttons && _placed.Pending[SuperuserGameplayBudget.Props] > 0 )
			{
				var combined = count + _placed.Pending[SuperuserGameplayBudget.Props];
				refusal = Check( player, SuperuserGameplayBudget.Props, combined, false );
				if ( refusal is not null ) return refusal;
				if ( !_placed.Budget( player ).Fits( SuperuserGameplayBudget.Props, combined, NativeProps() ) ) return "Sandbox prop limit reached (including buttons).";
			}
			var charge = dupe && i != SuperuserGameplayBudget.Blocks;
			refusal = Check( player, i, count, charge );
			if ( refusal is not null ) return refusal;
		}
		_placed.Accept( player );
		return null;
	}
}

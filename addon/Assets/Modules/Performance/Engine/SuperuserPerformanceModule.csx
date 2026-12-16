/// <summary>Only authorized staff receive telemetry. The host keeps fifteen minutes independently of open menus.</summary>
public sealed class SuperuserPerformanceModule : SuperuserModule
{
	public const string View = "performance.view";
	public const string Purge = "performance.purge";
	public const string Stats = "performance.stats";
	public const string History = "performance.history";
	public const string Spikes = "performance.spikes";
	public const string Resources = "performance.resources";
	SuperuserPerformanceTracker _tracker;
	SuperuserPerformanceResources _resources;

	public override string Id() => "performance";
	public override string Title() => "Performance";
	public override string Description() => "Monitor server health, network traffic, lag spikes, add-ons and player props.";
	public override string Author() => "chomnr";
	public override string Version() => "1.1";

	public static SuperuserCommandDescriptor PurgeCommand()
	{
		return new SuperuserCommandDescriptor( "purgetimeline", Purge, "Clear spike, spawn and cleanup logs from this server's Performance timeline.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "confirmation", "Type confirm to clear the timeline for everyone.", new List<string> { "confirm" } ) );
	}

	public override void Start()
	{
		Superuser.Permission( View, "Server performance", "View live server metrics, diagnostics and performance alerts.", "admin" );
		Superuser.Permission( Purge, "Purge performance timeline", "Clear the server's spike, spawn and cleanup logs without resetting graphs or moderation logs.", "admin" );
		Superuser.Command( PurgeCommand() );
		Superuser.MenuList( Stats, View );
		Superuser.MenuList( History, View );
		Superuser.MenuList( Spikes, View );
		Superuser.MenuList( Resources, View );
		Superuser.Setting( "performance.alerts", "bool", "false", 0, 0, "", "Alerts", "", "Notify staff", "Warn performance viewers after three consecutive bad samples, at most once per minute.", false );
		Superuser.Setting( "performance.fps", "integer", "25", 1, 240, "", "Alerts", "", "Low FPS", "Warn below this host frame rate.", false );
		Superuser.Setting( "performance.awake", "integer", "150", 1, 8192, "", "Alerts", "", "High physics activity", "Warn above this many awake bodies.", false );
		Superuser.Setting( "performance.spike", "integer", "100", 10, 2000, "", "Timeline", "", "Frame spike (ms)", "List seconds with a host frame at least this long.", false );
		Superuser.Setting( "performance.prefixes", "list", "", 0, 0, "", "Add-ons", "", "Component prefixes", "Name add-ons by component prefix, for example MyTools=Acme Tools. Other groups are estimated from type names.", true );
		_resources = new SuperuserPerformanceResources();
		var scene = Game.ActiveScene;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser Performance";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		_tracker = holder.Components.Create<SuperuserPerformanceTracker>();
		_tracker.Begin( _resources );
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
	}

	public override void OnCommand( string command, Connection caller )
	{
		if ( command != "purgetimeline" ) return;
		_tracker.PurgeSpikes();
		Superuser.MenuChanged( Spikes );
		var props = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( props is not null && props.IsRunning )
		{
			props.State.Props.Activity.PurgeEvents();
			Superuser.MenuChanged( "propprotection.events" );
		}
		Superuser.Reply( "Performance timeline cleared for this server." );
	}

	public override void Stop()
	{
		if ( _tracker is not null && _tracker.IsValid() ) _tracker.GameObject.Destroy();
	}

	public override void OnSettingChanged( string key )
	{
		_tracker.Settings();
	}

	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		if ( list == Resources ) return _resources.Read( Game.ActiveScene );
		if ( list != Stats && list != History && list != Spikes ) return null;
		return _tracker.Answer( list, key );
	}

	public static string One( JsonObject item )
	{
		var items = new JsonArray();
		items.Add( item );
		return Page( items );
	}

	public static string Page( JsonArray items )
	{
		var result = new JsonObject();
		result["count"] = JsonValue.Create( items.Count );
		result["items"] = items;
		return result.ToJsonString();
	}
}

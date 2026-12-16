/// <summary>
/// Prop Protection: only a prop's owner, their buddies and higher ranks (propprotection.bypass, by the immunity rules)
/// may physgun, carry, tool, damage or remove it. Players pick their buddies with /buddy or from Sandbox's context
/// menu. Props of players who left stay theirs for a grace period, then are removed or unlocked; models, entities and
/// tools can be blocked per rank; props held or thrown recently can't kill players; a prop spawned inside a player lets
/// them walk out.
/// </summary>
public sealed class SuperuserPropProtectionModule : SuperuserModule
{
	public const string OwnerPermission = "propprotection.owner";
	public const string CleanPermission = "propprotection.clean";
	public const string BuddiesPermission = "propprotection.buddies";
	const string OwnersList = "propprotection.owners";
	const string ModelsList = "propprotection.models";
	const string EventsList = "propprotection.events";
	SuperuserPropProtectionDiagnostics _diagnostics;
	const string BuddiesFile = "propprotection.buddies";
	const float TraceDistance = 4096f;

	public override string Id() => "propprotection";
	public override string Title() => "Prop Protection";
	public override string Description() => "Only owners, their buddies and higher ranks may move, tool, damage or remove a prop.";
	public override string Author() => "chomnr";
	public override string Version() => "1.0";

	public override void Start()
	{
		Superuser.Permission( SuperuserPropProtectionState.Bypass, "Touch others' props",
			"Physgun, carry, tool and damage the props of players with a lower rank (equal ranks follow the equal-rank setting).", "admin" );
		Superuser.Permission( OwnerPermission, "See prop owners", "See who owns a prop, prop and model counts, awake bodies and recent activity.", "moderator" );
		Superuser.Permission( CleanPermission, "Clean up props", "Remove props by player or by model, subject to rank immunity.", "moderator" );
		Superuser.Permission( BuddiesPermission, "Buddies", "Let players share their props: /buddy, /unbuddy, /buddies and the context menu.", "player" );
		Superuser.MenuList( OwnersList, OwnerPermission );
		Superuser.MenuList( ModelsList, OwnerPermission );
		Superuser.MenuList( EventsList, OwnerPermission );
		_diagnostics = new SuperuserPropProtectionDiagnostics();
		SuperuserPropProtectionSettings.Declare();
		Commands();
		var net = Ensure( Game.ActiveScene );
		string problem = null;
		var buddies = new SuperuserPropProtectionBuddies();
		try
		{
			buddies = LoadBuddies();
		}
		catch ( Exception e )
		{
			problem = e.Message;
			Log.Warning( $"Superuser: prop protection couldn't read its buddy list, so buddies can't change until it's fixed: {problem}" );
		}

		net.Begin( buddies, problem );
	}

	// The networked object: kept from an earlier start (its state with it) or spawned now, kept out of map cleanups
	static SuperuserPropProtectionNet Ensure( Scene scene )
	{
		var net = SuperuserPropProtectionNet.Find( scene );
		if ( net is not null ) return net;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser Prop Protection";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		net = holder.Components.Create<SuperuserPropProtectionNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}

	public override void Stop()
	{
		var net = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( net is not null ) net.End();
	}

	public override string MenuPage( Connection caller, string list, string key, string search, int page )
	{
		var net = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( net is null || !net.IsRunning ) return null;
		var props = net.State.Props;
		if ( list == OwnersList ) return _diagnostics.Owners( props, caller, key, search, page );
		if ( list == ModelsList && key == "" ) return _diagnostics.Models( props, caller, search, page );
		if ( list == EventsList && key == "" ) return SuperuserPropProtectionDiagnostics.Events( props.Activity );
		return null;
	}

	static void Commands()
	{
		Superuser.Command( new SuperuserCommandDescriptor( "propowner", OwnerPermission, "Shows who owns the prop you're looking at.",
			SuperuserExecutionPolicy.ReadOnly ) );
		Superuser.Command( new SuperuserCommandDescriptor( "cleanprops", CleanPermission, "Removes every prop a player spawned.",
				SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Whose props to remove (online or by Steam ID).", SuperuserTargetPolicy.PunitiveAnyPlayer ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "cleanmodel", CleanPermission, "Removes copies of a model selected in Performance, except those of protected players.",
				SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Text( "token", "Confirmation from the Models page in Performance." ) ) );
		Superuser.Command( CategoryCommand() );
		Superuser.Command( new SuperuserCommandDescriptor( "buddy", BuddiesPermission, "Lets a player touch your props.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "player", "Who may touch your props.", SuperuserTargetPolicy.AnyPlayer ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "unbuddy", BuddiesPermission, "Stops a player touching your props.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "player", "Who may no longer touch your props.", SuperuserTargetPolicy.AnyPlayer ) ) );
		Superuser.Command( new SuperuserCommandDescriptor( "buddies", BuddiesPermission, "Lists who may touch your props.", SuperuserExecutionPolicy.ReadOnly ) );
	}

	public static SuperuserCommandDescriptor CategoryCommand()
	{
		return new SuperuserCommandDescriptor( "cleancategory", CleanPermission, "Clear player-spawned NPCs or props. Includes your own, never map objects or protected players.",
				SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Choice( "category", "Props, all NPCs or a single NPC type.", new List<string> { "props", "npcs", "npc" } ) )
			.Argument( SuperuserArgumentDescriptor.Choice( "confirmation", "Confirm permanent removal.", new List<string> { "confirm" } ) )
			.Argument( SuperuserArgumentDescriptor.Text( "source", "Exact NPC prefab or class for a single type." ).Optional() );
	}

	public override void OnCommand( string command, Connection caller )
	{
		var net = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( net is null || !net.IsRunning )
		{
			Superuser.Refuse( "unsupported", "Prop protection isn't running." );
			return;
		}

		var state = net.State;
		if ( state.Props.Cleaning && (command == "cleanprops" || command == "cleanmodel" || command == "cleancategory") )
		{
			Superuser.Refuse( "conflict", "A prop cleanup is already running. Wait for it to finish." );
			return;
		}
		switch ( command )
		{
			case "propowner":
				PropOwner( state, caller );
				break;
			case "cleanprops":
				CleanProps( state, caller );
				break;
			case "cleanmodel":
				CleanModel( state, caller );
				break;
			case "cleancategory":
				CleanCategory( state, caller );
				break;
			case "buddy":
				Befriend( state, caller, true );
				break;
			case "unbuddy":
				Befriend( state, caller, false );
				break;
			case "buddies":
				ListBuddies( state, caller );
				break;
		}
	}

	public override void OnSettingChanged( string key )
	{
		var net = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( net is not null && net.IsRunning ) net.State.Settings.Read();
	}

	public override void OnJoin( Connection player )
	{
		var net = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( net is not null && net.IsRunning ) net.State.Joined( player );
	}

	public override void OnLeave( Connection player )
	{
		_diagnostics.Left( player );
		var net = SuperuserPropProtectionNet.Find( Game.ActiveScene );
		if ( net is not null && net.IsRunning ) net.State.Left( player );
	}

	// ---- Commands

	static void PropOwner( SuperuserPropProtectionState state, Connection caller )
	{
		var player = caller is null ? null : Player.FindForConnection( caller );
		if ( player is null )
		{
			Superuser.Refuse( "unsupported", "Look at a prop in the game, then run this." );
			return;
		}

		var eye = player.EyeTransform;
		var trace = player.Scene.Trace.Ray( eye.Position, eye.Position + eye.Rotation.Forward * TraceDistance ).IgnoreGameObjectHierarchy( player.GameObject ).Run();
		var hit = trace.Hit ? trace.GameObject : null;
		if ( hit is null )
		{
			Superuser.Refuse( "notfound", "You aren't looking at anything." );
			return;
		}

		var record = state.Props.Get( hit.Root );
		if ( record is null || !record.IsOwned )
		{
			Superuser.Reply( "Nobody owns that: it's part of the map or was spawned without an owner." );
			return;
		}

		Superuser.Reply( $"{Who( state, record.Owner, caller )} ({record.Owner}) owns that{Model( record )}, tracked for {Minutes( RealTime.Now - record.TrackedAt )}.{Away( state, record.Owner )}" );
	}

	static void CleanProps( SuperuserPropProtectionState state, Connection caller )
	{
		var target = Superuser.ArgPlayer( "target" );
		if ( Superuser.IsHidden( target, caller ) )
		{
			Superuser.Refuse( "nochange", $"{target} has no props." );
			return;
		}

		var name = Who( state, target, caller );
		var queued = state.Props.QueueCleanup( caller, "owner", target, name );
		if ( queued == 0 ) Superuser.Refuse( "nochange", $"{name} has no removable props." );
		else Superuser.Reply( $"Queued {queued} objects of {name} for cleanup." );
	}

	static void CleanCategory( SuperuserPropProtectionState state, Connection caller )
	{
		if ( caller is null || !Superuser.Has( caller, OwnerPermission ) )
		{
			Superuser.Refuse( "denied", "Only staff with prop owner access can clear a category." );
			return;
		}
		var category = Superuser.ArgText( "category" ).ToLowerInvariant();
		var source = Superuser.HasArg( "source" ) ? Superuser.ArgText( "source" ) : "";
		if ( (category == "npc") != (source != "") || Superuser.ArgText( "confirmation" ).ToLowerInvariant() != "confirm" )
		{
			Superuser.Refuse( "invalid", "Choose a category or an exact NPC type in Performance." );
			return;
		}
		var what = category == "props" ? "props" : category == "npcs" ? "NPCs" : source;
		var queued = state.Props.QueueCleanup( caller, category, source, what );
		if ( queued == 0 ) Superuser.Refuse( "nochange", $"No removable objects in {what}." );
		else Superuser.Reply( $"Queued {queued} objects from {what} for cleanup." );
	}

	void CleanModel( SuperuserPropProtectionState state, Connection caller )
	{
		var path = _diagnostics.TakeModel( caller, Superuser.ArgText( "token" ) );
		if ( path is null )
		{
			Superuser.Refuse( "invalid", "Select the model again in Performance. That confirmation is no longer valid." );
			return;
		}
		if ( !Superuser.Has( caller, OwnerPermission ) )
		{
			Superuser.Refuse( "denied", "You can't see prop owners." );
			return;
		}

		var queued = state.Props.QueueCleanup( caller, "model", path, path );
		if ( queued == 0 ) Superuser.Refuse( "nochange", $"No copies of {path} that you can remove." );
		else Superuser.Reply( $"Queued {queued} copies of {path} for cleanup." );
	}

	static void Befriend( SuperuserPropProtectionState state, Connection caller, bool add )
	{
		if ( caller is null )
		{
			Superuser.Refuse( "unsupported", "Only players have buddies." );
			return;
		}

		if ( add && !state.Settings.BuddiesOn )
		{
			Superuser.Refuse( "unsupported", "Buddies are turned off on this server." );
			return;
		}

		if ( state.BuddiesProblem is not null )
		{
			Superuser.Refuse( "failed", "The saved buddy list couldn't be read, so it can't change until an admin fixes it: " + state.BuddiesProblem );
			return;
		}

		var owner = caller.SteamId.ToString();
		var buddy = Superuser.ArgPlayer( "player" );
		var name = Who( state, buddy, caller );
		string problem = null;
		if ( add ) problem = state.Buddies.Add( owner, buddy );
		else if ( !state.Buddies.Remove( owner, buddy ) ) problem = $"{name} isn't your buddy.";
		if ( problem is not null )
		{
			Superuser.Refuse( problem.StartsWith( "They are already" ) || !add ? "nochange" : "invalid", problem );
			return;
		}

		var unsaved = SaveBuddies( state );
		if ( unsaved is not null )
		{
			if ( add ) state.Buddies.Remove( owner, buddy );
			else state.Buddies.Add( owner, buddy );
			Superuser.Refuse( "failed", "Not saved: " + unsaved );
			return;
		}

		Superuser.Reply( add ? $"{name} can now touch your props." : $"{name} can no longer touch your props." );
		Superuser.Undo( (add ? "unbuddy " : "buddy ") + buddy );
		var online = SuperuserPropProtectionState.Online( buddy );
		if ( online is not null ) Superuser.Notify( online, add ? $"{caller.DisplayName} made you their buddy: you can touch their props." : $"{caller.DisplayName} took you off their buddies." );
	}

	static void ListBuddies( SuperuserPropProtectionState state, Connection caller )
	{
		if ( caller is null )
		{
			Superuser.Refuse( "unsupported", "Only players have buddies." );
			return;
		}

		var buddies = state.Buddies.Of( caller.SteamId.ToString() );
		if ( buddies.Count == 0 )
		{
			Superuser.Reply( "Nobody else may touch your props. Add a buddy with /buddy <player>." );
			return;
		}

		var names = new List<string>();
		foreach ( var buddy in buddies ) names.Add( Who( state, buddy, caller ) );
		Superuser.Reply( "Your buddies: " + string.Join( ", ", names ) + "." );
	}

	// ---- Buddies on disk

	static SuperuserPropProtectionBuddies LoadBuddies()
	{
		var text = Superuser.ModuleRead( BuddiesFile );
		if ( string.IsNullOrEmpty( text ) ) return new SuperuserPropProtectionBuddies();
		return SuperuserPropProtectionBuddies.Read( text );
	}

	static string SaveBuddies( SuperuserPropProtectionState state ) => Superuser.ModuleWrite( BuddiesFile, state.Buddies.Write() );

	// ---- Wording

	// A player hidden from the viewer (vanished) reads as if offline
	static string Who( SuperuserPropProtectionState state, string steamId, Connection viewer )
	{
		var online = Superuser.IsHidden( steamId, viewer ) ? null : SuperuserPropProtectionState.Online( steamId );
		if ( online is not null ) return online.DisplayName;
		var owned = state.Props.OwnedBy( steamId );
		return owned.Count > 0 && owned[0].OwnerName != "" ? owned[0].OwnerName : steamId;
	}

	static string Model( SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		var model = body.IsValid() ? body.Model : null;
		return model is null ? "" : " (" + model.ResourcePath + ")";
	}

	static string Away( SuperuserPropProtectionState state, string owner )
	{
		if ( !state.Departures.IsAway( owner ) ) return "";
		var away = SuperuserPropProtectionState.Now() - state.Departures.LeftAt( owner );
		var cleanup = state.Settings.CleanupSeconds;
		var unlock = state.Settings.AfterLeave == SuperuserPropProtectionSettings.AfterLeaveUnlock;
		var due = cleanup <= 0 ? " Their props stay protected until removed by hand."
			: $" Their props {(unlock ? "are unlocked" : "go")} in {Minutes( Math.Max( 0, cleanup - away ) )}.";
		return $" They left {Minutes( away )} ago.{due}";
	}

	static string Minutes( double seconds )
	{
		var minutes = (long)(seconds / 60.0);
		return minutes < 1 ? "under a minute" : minutes == 1 ? "1 minute" : $"{minutes} minutes";
	}
}

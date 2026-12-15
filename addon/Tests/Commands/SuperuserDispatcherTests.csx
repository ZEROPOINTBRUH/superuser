/// <summary>Before a command runs: it exists, the caller holds its permission, and every player it acts on ranks below them.</summary>
public static class SuperuserDispatcherTests
{
	const string Owner = "76561199000000001";
	const string Admin = "76561199000000002";
	const string Mod = "76561199000000003";
	const string Player = "76561199000000004";
	const string Offline = "76561199000000009";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddUser( new SuperuserRankUser( Admin ).Join( "admin" ) );
		ranks.AddUser( new SuperuserRankUser( Mod ).Join( "moderator" ) );
		var owners = new SuperuserOwners();
		owners.Add( Owner );
		var resolver = new SuperuserRankResolver( ranks, owners, SuperuserPermissions.All(), false );
		var online = new List<SuperuserPlayerCandidate>
		{
			new SuperuserPlayerCandidate( Owner, "Hoar" ), new SuperuserPlayerCandidate( Admin, "Anna" ),
			new SuperuserPlayerCandidate( Mod, "Ralph" ), new SuperuserPlayerCandidate( Player, "Maggie" ),
		};

		var dispatcher = new SuperuserDispatcher();
		var kick = new SuperuserCommandDescriptor( "kick", SuperuserPermissions.Kick, "Kick a player.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who.", SuperuserTargetPolicy.PunitiveOnlinePlayer ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "reason", "Why." ).Optional() ).Alias( "boot" );
		var note = new SuperuserCommandDescriptor( "note", SuperuserPermissions.Note, "Note.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Player( "target", "Who.", SuperuserTargetPolicy.PunitiveAnyPlayer ) )
			.Argument( SuperuserArgumentDescriptor.Remainder( "text", "What." ) );
		var claim = new SuperuserCommandDescriptor( "claim", "admin.claim", "Claim ownership.", SuperuserExecutionPolicy.ChangesState )
			.Argument( SuperuserArgumentDescriptor.Text( "code", "The code." ) );
		Check( failures, "commands register once", dispatcher.Register( kick, "superuser", false ) is null && dispatcher.Register( claim, "superuser", true ) is null
			&& dispatcher.Register( note, "superuser", false ) is null && dispatcher.Register( kick, "other", false ) is not null );

		Check( failures, "a moderator kicks a player by name, alias and prefix", Ready( dispatcher.Prepare( Mod, "!boot maggie spam", resolver, online ), Player ) );
		Check( failures, "a player can't kick", Outcome( dispatcher.Prepare( Player, "/kick Ralph", resolver, online ) ) == "denied" );
		Check( failures, "a moderator can't kick an admin", Outcome( dispatcher.Prepare( Mod, "/kick Anna", resolver, online ) ) == "denied" );
		Check( failures, "nobody but an owner acts on an owner", Outcome( dispatcher.Prepare( Admin, "/kick Hoar", resolver, online ) ) == "denied"
			&& Ready( dispatcher.Prepare( Owner, "/kick Anna", resolver, online ), Admin ) );
		Check( failures, "nobody acts on themself", Outcome( dispatcher.Prepare( Mod, "/kick Ralph", resolver, online ) ) == "denied" );
		var quoted = dispatcher.PrepareTokens( SuperuserRankResolver.Console, new List<string> { "kick", Player, "the gun's \"fire rate\"" }, resolver, online );
		Check( failures, "a reason with quotes given as a token reaches the command whole", Ready( quoted, Player ) && quoted.Arguments.Text( "reason" ) == "the gun's \"fire rate\"" );
		Check( failures, "tokens with control characters are refused", Outcome( dispatcher.PrepareTokens( Mod, new List<string> { "kick", Player, "a\nb" }, resolver, online ) ) == "invalid" );
		Check( failures, "an online-only command refuses an offline Steam ID", Outcome( dispatcher.Prepare( Mod, "/kick " + Offline, resolver, online ) ) == "invalid" );
		Check( failures, "an offline action by Steam ID", Ready( dispatcher.Prepare( Mod, "/note " + Offline + " was rude", resolver, online ), Offline ) );
		Check( failures, "unknown commands and bad arguments", Outcome( dispatcher.Prepare( Mod, "/explode Maggie", resolver, online ) ) == "notfound"
			&& Outcome( dispatcher.Prepare( Mod, "/kick", resolver, online ) ) == "invalid" && Outcome( dispatcher.Prepare( Mod, "", resolver, online ) ) == "invalid" );
		Check( failures, "an open command needs no permission", dispatcher.Prepare( Player, "/claim 1234", resolver, online ).IsReady );
		Check( failures, "the catalog lists what the caller may run", dispatcher.Catalog( resolver, Player ).Count == 1 && dispatcher.Catalog( resolver, Mod ).Count == 3 );
		dispatcher.Unregister( "superuser" );
		Check( failures, "a stopped owner's commands are gone", dispatcher.Count == 0 && dispatcher.Find( "boot" ) is null );
		return failures;
	}

	static bool Ready( SuperuserDispatch dispatch, string target ) => dispatch.IsReady && dispatch.Targets.Count == 1 && dispatch.Targets[0] == target;

	static string Outcome( SuperuserDispatch dispatch ) => dispatch.Outcome;

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Dispatcher: " + what );
	}
}

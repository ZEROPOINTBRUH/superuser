/// <summary>Who may do what to whom: permission precedence, owners, immunity and the equal-rank setting.</summary>
public static class SuperuserRankResolverTests
{
	const string Owner = "76561199000000001";
	const string AdminA = "76561199000000002";
	const string AdminB = "76561199000000003";
	const string Mod = "76561199000000004";
	const string Player = "76561199000000005";

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ranks = SuperuserDefaultRanks.Create();
		ranks.Group( "moderator" ).Deny( "admin.chat.read" );
		ranks.AddGroup( new SuperuserGroup( "reader", 0 ).Allow( "admin.chat.read" ) );
		ranks.AddUser( new SuperuserRankUser( AdminA ).Join( "admin" ) );
		ranks.AddUser( new SuperuserRankUser( AdminB ).Join( "admin" ) );
		var mod = new SuperuserRankUser( Mod ).Join( "moderator" ).Join( "reader" );
		mod.Permissions.Set( "admin.players.ban", SuperuserPermissionEffect.Allow );
		ranks.AddUser( mod );
		ranks.Group( "admin" ).Allow( "admin.chat.read" );
		var noclip = SuperuserPermissions.Setting( "sbox.noclip" );
		ranks.Group( "moderator" ).Allow( noclip );
		ranks.AddGroup( new SuperuserGroup( "high", 80 ) );
		ranks.AddGroup( new SuperuserGroup( "trial-owner", 5 ).Inherit( "high" ) );
		ranks.AddGroup( new SuperuserGroup( "helper", 5 ).Allow( SuperuserPermissions.RanksManage ).Allow( "admin.chat.read" ) );
		var owners = new SuperuserOwners();
		owners.Add( Owner );
		var known = new List<string> { "admin.players.kick", "admin.players.ban", "admin.chat.read", SuperuserPermissions.RanksManage };
		known.Add( SuperuserPermissions.SettingsEdit );
		known.AddRange( SuperuserPermissions.Settings( new List<string> { "sbox.noclip", "edit", "Bad Name" } ) );
		var strict = new SuperuserRankResolver( ranks, owners, known, false );
		Check( failures, "one setting's key, or all settings", noclip == "admin.settings.sbox.noclip" && known.Count == 6
			&& strict.MayChangeSetting( Mod, "sbox.noclip" ).IsAllowed && !strict.MayChangeSetting( Mod, "sbox.gravity" ).IsAllowed
			&& strict.MayChangeSetting( AdminA, "sbox.gravity" ).IsAllowed );

		Check( failures, "inherited allow", strict.Explain( AdminA, "admin.players.kick" ).IsAllowed );
		Check( failures, "a group deny beats another group's allow", !strict.Explain( Mod, "admin.chat.read" ).IsAllowed );
		Check( failures, "an ancestor's deny beats the child group's allow", !strict.Explain( AdminA, "admin.chat.read" ).IsAllowed );
		Check( failures, "a direct allow beats the groups", strict.Explain( Mod, "admin.players.ban" ).IsAllowed );
		Check( failures, "denied until granted", !strict.Explain( Player, "admin.players.kick" ).IsAllowed );
		Check( failures, "owners hold every known permission, never an unknown one",
			strict.Explain( Owner, "admin.players.ban" ).IsAllowed && !strict.Explain( Owner, "admin.players.slap" ).IsAllowed );

		Check( failures, "higher rank acts on lower", strict.MayAct( AdminA, "admin.players.kick", Mod ).IsAllowed );
		Check( failures, "lower rank can't act on higher", strict.MayAct( Mod, "admin.players.ban", AdminA ).Outcome == SuperuserRankOutcome.Immune );
		Check( failures, "equal rank refused by default", strict.MayAct( AdminA, "admin.players.kick", AdminB ).Outcome == SuperuserRankOutcome.Immune );
		var equal = new SuperuserRankResolver( ranks, owners, known, true );
		Check( failures, "equal rank allowed by the setting", equal.MayAct( AdminA, "admin.players.kick", AdminB ).IsAllowed );
		Check( failures, "owners protected even with the setting", equal.MayAct( AdminA, "admin.players.kick", Owner ).Outcome == SuperuserRankOutcome.OwnerProtected );
		var coOwners = new SuperuserOwners();
		coOwners.Add( Owner );
		coOwners.Add( AdminB );
		Check( failures, "owners never act on owners, even with the setting", new SuperuserRankResolver( ranks, coOwners, known, true )
			.MayAct( Owner, "admin.players.kick", AdminB ).Outcome == SuperuserRankOutcome.OwnerProtected );
		Check( failures, "no acting on yourself", strict.MayAct( Owner, "admin.players.kick", Owner ).Outcome == SuperuserRankOutcome.SelfTarget );
		Check( failures, "console targets owners", strict.MayAct( SuperuserRankResolver.Console, "admin.players.kick", Owner ).IsAllowed );
		Check( failures, "cached answers stay per target rank", strict.MayAct( AdminA, "admin.players.kick", Owner ).Outcome == SuperuserRankOutcome.OwnerProtected
			&& strict.MayAct( AdminA, "admin.players.kick", Mod ).IsAllowed && strict.MayAct( AdminA, "admin.players.kick", AdminB ).Outcome == SuperuserRankOutcome.Immune );

		Check( failures, "ranks are given below the giver's own", strict.MayChangeRank( AdminA, Mod, "moderator" ).IsAllowed
			&& !strict.MayChangeRank( AdminA, Mod, "admin" ).IsAllowed && !strict.MayChangeRank( AdminA, Mod, SuperuserGroup.OwnerId ).IsAllowed
			&& !strict.MayChangeRank( Mod, Player, "moderator" ).IsAllowed );
		Check( failures, "only owners define ranks, admins with rank management don't", strict.MayEditRanks( Owner ).IsAllowed
			&& !strict.MayEditRanks( AdminA ).IsAllowed && strict.Explain( AdminA, SuperuserPermissions.RanksManage ).IsAllowed );
		Check( failures, "a group in use isn't deleted", ranks.RemoveGroup( "high" ) is not null && ranks.RemoveGroup( "reader" ) is not null
			&& ranks.RemoveGroup( SuperuserRanks.PlayerGroup ) is not null && ranks.RemoveGroup( "helper" ) is null && ranks.Group( "helper" ) is null );
		Check( failures, "a low rank inheriting a high one counts as high", !strict.MayChangeRank( AdminA, Mod, "trial-owner" ).IsAllowed );
		Check( failures, "no rank that grants what the giver lacks", !strict.MayChangeRank( AdminA, Mod, "helper" ).IsAllowed
			&& strict.MayChangeRank( Owner, Mod, "helper" ).IsAllowed );
		Check( failures, "an equal rank can't be demoted, even when equal ranks may act", !equal.MayChangeRank( AdminA, AdminB, SuperuserRanks.PlayerGroup ).IsAllowed );
		Check( failures, "owners give any rank, ownership too", strict.MayChangeRank( Owner, AdminA, SuperuserGroup.OwnerId ).IsAllowed
			&& strict.MayChangeRank( Owner, Mod, "admin" ).IsAllowed && !strict.MayChangeRank( Owner, Mod, "nonexistent" ).IsAllowed );

		const string Promoted = "76561199000000006";
		ranks.AddUser( new SuperuserRankUser( Promoted ).Join( "admin" ) );
		ranks.Group( SuperuserRanks.PlayerGroup ).Inherit( "admin" );
		Check( failures, "inheritance cycles are refused", ( ranks.Validate() ?? "" ).EndsWith( "inherits itself through its parents." ) );
		Check( failures, "edits after it was made don't reach a resolver", strict.Explain( AdminA, "admin.players.kick" ).IsAllowed
			&& strict.Immunity( Promoted ) == 0 && !strict.Explain( Promoted, "admin.players.kick" ).IsAllowed );
		ranks.Group( SuperuserRanks.PlayerGroup ).RemoveParent( "admin" );
		Check( failures, "each validated edit raises the revision", ranks.Revision == 0 && ranks.Validate() is null && ranks.Revision == 1 );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "RankResolver: " + what );
	}
}

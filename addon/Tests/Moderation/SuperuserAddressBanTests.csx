/// <summary>
/// Who an IP ban keeps out: players below its author's rank when it was made (equal ranks only when allowed), never
/// the author and never an owner, console-made included. A lost address salt is reported only while IP bans made under
/// it are in force; once they are lifted the current salt's check is taken.
/// </summary>
public static class SuperuserAddressBanTests
{
	const string Owner = "76561199000000001";
	const string Admin = "76561199000000002";
	const string OtherAdmin = "76561199000000003";
	const string Moderator = "76561199000000004";
	const string Player = "76561199000000005";
	const string GameAdmin = "76561199000000006";
	const string Regular = "76561199000000007";
	const long Now = 1796000000;

	public static List<string> Run()
	{
		var failures = new List<string>();
		var ranks = SuperuserDefaultRanks.Create();
		ranks.AddUser( new SuperuserRankUser( Admin ).Join( "admin" ) );
		ranks.AddUser( new SuperuserRankUser( OtherAdmin ).Join( "admin" ) );
		ranks.AddUser( new SuperuserRankUser( Moderator ).Join( "moderator" ) );
		var owners = new SuperuserOwners();
		owners.Add( Owner );
		var resolver = new SuperuserRankResolver( ranks, owners, SuperuserPermissions.All(), false );
		var console = SuperuserRankResolver.Console;
		Check( failures, "an admin's IP ban keeps out a moderator and a player", resolver.KeptByAddressBan( Admin, 50, Moderator ) && resolver.KeptByAddressBan( Admin, 50, Player ) );
		Check( failures, "never its author, an equal rank (setting off) or a higher one", !resolver.KeptByAddressBan( Admin, 50, Admin )
			&& !resolver.KeptByAddressBan( Admin, 50, OtherAdmin ) && !resolver.KeptByAddressBan( Moderator, 10, Admin ) );
		Check( failures, "the rank it was made at counts, not the author's rank now", !resolver.KeptByAddressBan( Admin, 10, Moderator ) );
		Check( failures, "an owner is never kept out, even by the console", !resolver.KeptByAddressBan( console, SuperuserRankResolver.ConsoleImmunity, Owner )
			&& resolver.KeptByAddressBan( console, SuperuserRankResolver.ConsoleImmunity, OtherAdmin ) );

		var data = new SuperuserData();
		data.Ledger.UseSaltCheck( "deadbeef" );
		const string ip = "0123456789abcdef0123456789abcdef";
		var ban = data.Ledger.DraftRestriction( "b1", SuperuserModerationKind.Ban, Player, Admin, "Alt farm", "", SuperuserDuration.Parse( "1d" ), Now );
		ban.BanAddress( ip, 50 );
		data.Ledger.Admit( ban, Now );
		Check( failures, "a game-admin owner skips the address check at join, while a regular player on that address is still turned away",
			data.Ledger.BanFor( resolver, GameAdmin, ip, true, Now + 30 ) is null
			&& data.Ledger.BanFor( resolver, GameAdmin, ip, false, Now + 30 ) == ban
			&& data.Ledger.BanFor( resolver, Regular, ip, false, Now + 30 ) == ban
			&& data.Ledger.BanFor( resolver, Player, ip, true, Now + 30 ) == ban );
		var stale = data.UseCurrentSalt( Now + 60 );
		data.Ledger.Lift( Player, SuperuserModerationKind.Ban, Admin, "Salt lost", Now + 120 );
		Check( failures, "a lost salt is reported while its IP bans are in force, then the current one is taken", stale is not null && stale.StartsWith( "1 IP ban" )
			&& data.UseCurrentSalt( Now + 180 ) is null && data.Ledger.SaltCheck == SuperuserModerationLedger.SaltCheckOf( data.Identities.Salt ) );
		return failures;
	}

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "AddressBan: " + what );
	}
}

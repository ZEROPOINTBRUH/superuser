/// <summary>What <see cref="SuperuserEvasionAtCapTests"/> keeps between frames.</summary>
public sealed class SuperuserEvasionAtCapState
{
	public SuperuserEvasionCheck Check;
	public int Frames;
}

/// <summary>
/// A joining player with every name and identifier checked against a full ban list, each account with every name and
/// identifier: each frame stays under 4M instructions, and the oldest ban's link is still found.
/// </summary>
public static class SuperuserEvasionAtCapTests
{
	public const int StepBudget = 4000000;
	const long Now = 1796000000;

	public static SuperuserEvasionAtCapState Prepare()
	{
		var banned = new SuperuserEvasionBanList();
		for ( var i = 0; i < SuperuserEvasionBanList.MaximumAccounts; i++ )
		{
			Require( banned.Add( new SuperuserEvasionBannedAccount( Full( i ), "Cheating", Now - 100000 + i ) ) );
		}

		var player = new SuperuserEvasionProfile( Player( 999999 ), "Joining player one" );
		for ( var n = 1; n < SuperuserEvasionProfile.MaximumNames; n++ ) player.AddName( $"Earlier name number {n}" );
		for ( var n = 0; n < SuperuserEvasionProfile.MaximumFriends; n++ ) player.AddFriend( Player( 300000 + n ) );
		player.Identify( Player( 400000 ), Hex( 0, 0, 0 ), Hex( 9, 9, 9 ), Hex( 9, 9, 8 ) );
		return new SuperuserEvasionAtCapState { Check = new SuperuserEvasionCheck( player, banned, new SuperuserEvasionSettings(), false, Now ) };
	}

	public static bool Step( SuperuserEvasionAtCapState state )
	{
		state.Frames++;
		return state.Check.Step();
	}

	public static List<string> Run( SuperuserEvasionAtCapState state )
	{
		var failures = new List<string>();
		var result = state.Check.Result;
		if ( result is null || result.BannedSteamId != Player( 0 ) ) failures.Add( "EvasionAtCap: the oldest ban's shared token wasn't found." );
		if ( state.Frames > 60 ) failures.Add( $"EvasionAtCap: {state.Frames} frames for one join." );
		return failures;
	}

	/// <summary>An identity with every list full; account 0's first token is the one the joining player has.</summary>
	public static SuperuserEvasionIdentity Full( int i )
	{
		var identity = new SuperuserEvasionIdentity( Player( i ) );
		for ( var n = 0; n < SuperuserEvasionIdentity.MaximumNames; n++ ) identity.AddName( $"Name {i} {n} xyz" + new string( 'Ж', 20 ) );
		for ( var n = 0; n < SuperuserEvasionIdentity.MaximumSeen; n++ )
		{
			identity.AddToken( Hex( 1, i, n ) );
			identity.AddIp( Hex( 2, i, n ) );
			identity.AddSubnet( Hex( 3, i, n ) );
		}

		for ( var n = 0; n < SuperuserEvasionIdentity.MaximumFamilyOwners; n++ ) identity.AddFamilyOwner( Player( 100000 + n ) );
		for ( var n = 0; n < SuperuserEvasionIdentity.MaximumLinks; n++ ) identity.AddLink( Player( 200000 + n ) );
		if ( i == 0 ) identity.AddToken( Hex( 0, 0, 0 ) );
		identity.Seen( Now - i );
		identity.Pin( true );
		return identity;
	}

	static string Hex( int kind, int account, int n ) => kind.ToString( "x8" ) + account.ToString( "x16" ) + n.ToString( "x8" );

	static string Player( int index ) => "765611990" + (10000000 + index);

	static void Require( string problem )
	{
		if ( problem is not null ) throw new Exception( problem );
	}
}

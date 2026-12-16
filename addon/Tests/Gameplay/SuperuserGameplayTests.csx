/// <summary>Gameplay: who is protected from whom, weapon and tool lists, damage scaling and the movement text players read.</summary>
public static class SuperuserGameplayTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		Check( failures, "players aren't protected from each other", !SuperuserGameplayImmunity.Refuses( 0, 0, false ) && !SuperuserGameplayImmunity.Refuses( 10, 0, false ) );
		Check( failures, "a higher rank is protected", SuperuserGameplayImmunity.Refuses( 0, 10, true ) && SuperuserGameplayImmunity.Refuses( 10, 50, true ) );
		Check( failures, "equal staff ranks follow the setting", SuperuserGameplayImmunity.Refuses( 50, 50, false ) && !SuperuserGameplayImmunity.Refuses( 50, 50, true ) );
		Check( failures, "owners are protected even from owners", SuperuserGameplayImmunity.Refuses( 100, 100, true ) && !SuperuserGameplayImmunity.Refuses( 100, 50, false ) );

		Check( failures, "names match in any form", SuperuserGameplayNames.Normal( "weapons/M4a1/m4a1.prefab" ) == "m4a1" && SuperuserGameplayNames.Normal( "RemoverTool" ) == "remover" && SuperuserGameplayNames.Normal( "Tool" ) == "tool" );
		Check( failures, "a denied name loses to the allow list", !SuperuserGameplayNames.Allows( "M4a1Weapon", "m4a1, physgun", "M4A1" ) );
		Check( failures, "an allow list keeps everything else out", SuperuserGameplayNames.Allows( "physgun", " physgun ,toolgun", "" ) && !SuperuserGameplayNames.Allows( "rpg", "physgun", "" ) && SuperuserGameplayNames.Allows( "rpg", "", "" ) );

		Check( failures, "damage scales multiply", Near( SuperuserGameplayDamage.Scaled( 10f, 2f, 0.5f, true, 3f ), 30f ) && Near( SuperuserGameplayDamage.Scaled( 10f, 2f, 0.5f, false, 3f ), 10f ) );
		Check( failures, "bad damage numbers can't heal or break", SuperuserGameplayDamage.Scaled( float.NaN, 1f, 1f, false, 1f ) == 0f && SuperuserGameplayDamage.Scaled( -5f, 1f, 1f, false, 1f ) == 0f
			&& Near( SuperuserGameplayDamage.Scaled( 10f, float.NaN, -1f, false, 1f ), 10f ) && SuperuserGameplayDamage.Scaled( float.PositiveInfinity, 100f, 100f, true, 100f ) == SuperuserGameplayDamage.MaximumDamage );

		var values = new int[SuperuserGameplayMovement.Values];
		var text = SuperuserGameplayMovement.Entry( "76561199000000011", new[] { 200, 400, 0, 500, 250, 0, 0 } ) + ";" + SuperuserGameplayMovement.Entry( "76561199000000001", new[] { 1, 2, 3, 4, 5, -9, 175 } );
		Check( failures, "movement round trip", SuperuserGameplayMovement.Find( text, "76561199000000001", values ) && values[0] == 1 && values[5] == 0 && values[6] == 175 );
		Check( failures, "movement finds whole ids only", !SuperuserGameplayMovement.Find( text, "6561199000000001", values ) && SuperuserGameplayMovement.Find( text, "76561199000000011", values ) && values[3] == 500 );
		Check( failures, "malformed movement is ignored", !SuperuserGameplayMovement.Find( "1:1,2,x,4,5,6,7", "1", values ) && values[0] == 0 );

		var ranks = new SuperuserGameplayRanks();
		var read = ranks.Read( "{\"players\":[{\"steamId\":\"1\",\"rank\":\"admin\",\"immunity\":50}]}" );
		Check( failures, "ranks are read", read is null && ranks.Immunity( "1" ) == 50 && ranks.Rank( "1" ) == "admin" && ranks.Immunity( "2" ) == 0 );
		Check( failures, "unreadable ranks protect nobody", ranks.Read( "{\"players\":5}" ) is not null && ranks.Immunity( "1" ) == 0 );
		return failures;
	}

	static bool Near( float a, float b ) => Math.Abs( a - b ) < 0.001f;

	static void Check( List<string> failures, string what, bool ok )
	{
		if ( !ok ) failures.Add( "Gameplay: " + what );
	}
}

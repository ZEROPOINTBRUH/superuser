/// <summary>An address seen again becomes the newest (what /banip bans for an offline player), and the cap drops the one seen longest ago.</summary>
public static class SuperuserEvasionSeenTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var seen = new SuperuserEvasionSeen( 3 );
		seen.Add( "home" );
		seen.Add( "cafe" );
		var moved = seen.Add( "home" );
		var unchanged = !seen.Add( "home" );
		seen.Add( "phone" );
		seen.Add( "work" );
		var values = seen.Values();
		if ( !moved || !unchanged || values.Count != 3 || values[0] != "home" || values[2] != "work" || seen.Has( "cafe" ) )
			failures.Add( "EvasionSeen: expected home, phone, work after re-seeing home; got " + string.Join( ", ", values ) );
		return failures;
	}
}

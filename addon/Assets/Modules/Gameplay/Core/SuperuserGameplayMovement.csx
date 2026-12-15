/// <summary>
/// Each online player's movement settings as the host publishes them to every machine (the owner moves their own
/// player): "steamid:walk,run,crouch,jump,accel,decel;…", whole numbers, speeds in units per second and the two
/// times in milliseconds. 0 keeps the game's own value. Whole numbers keep it free of number formats.
/// </summary>
public static class SuperuserGameplayMovement
{
	public const int Values = 6;
	public const int Walk = 0;
	public const int Run = 1;
	public const int Crouch = 2;
	public const int Jump = 3;
	public const int Acceleration = 4;
	public const int Deceleration = 5;
	public const int MaximumValue = 100000;
	public const int MaximumPlayers = 256;

	/// <summary>One player's entry.</summary>
	public static string Entry( string steamId, int[] values )
	{
		var parts = new string[Values];
		for ( var i = 0; i < Values; i++ ) parts[i] = Math.Clamp( values[i], 0, MaximumValue ).ToString();
		return steamId + ":" + string.Join( ",", parts );
	}

	/// <summary>Fills <c>values</c> with this player's entry; false (and zeros) when they have none or it is malformed.</summary>
	public static bool Find( string text, string steamId, int[] values )
	{
		for ( var i = 0; i < Values; i++ ) values[i] = 0;
		if ( string.IsNullOrEmpty( text ) || string.IsNullOrEmpty( steamId ) ) return false;
		var start = (";" + text).IndexOf( ";" + steamId + ":" );
		if ( start < 0 ) return false;
		var from = start + steamId.Length + 1;
		var end = text.IndexOf( ';', from );
		var parts = text.Substring( from, (end < 0 ? text.Length : end) - from ).Split( ',' );
		if ( parts.Length != Values ) return false;
		for ( var i = 0; i < Values; i++ )
		{
			var value = Number( parts[i] );
			if ( value < 0 )
			{
				for ( var j = 0; j < Values; j++ ) values[j] = 0;
				return false;
			}

			values[i] = value;
		}

		return true;
	}

	// A whole number from 0 to MaximumValue, or -1
	static int Number( string text )
	{
		if ( text.Length == 0 || text.Length > 6 ) return -1;
		var value = 0;
		foreach ( var c in text )
		{
			if ( c < '0' || c > '9' ) return -1;
			value = value * 10 + (c - '0');
		}

		return value > MaximumValue ? -1 : value;
	}
}

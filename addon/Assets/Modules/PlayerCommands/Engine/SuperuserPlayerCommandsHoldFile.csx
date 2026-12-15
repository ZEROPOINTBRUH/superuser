/// <summary>
/// The held players' module file (playercommands.held, <see cref="SuperuserPlayerCommandsHolds"/>) on the host: written
/// after every change to a hold, read when the module starts, with the map the positions belong to.
/// </summary>
public static class SuperuserPlayerCommandsHoldFile
{
	public const string Name = "playercommands.held";

	/// <summary>Saves every hold that holds something (a freed player is never written); null when saved, else why not.</summary>
	public static string Save( IEnumerable<SuperuserPlayerCommandsHeld> all )
	{
		SuperuserPlayerCommandsHolds holds;
		try
		{
			holds = new SuperuserPlayerCommandsHolds( SuperuserPlayerCommandsServer.CurrentMap() );
			foreach ( var held in all )
				if ( held.Frozen || held.Jailed ) holds.Add( Record( held ) );
		}
		catch ( Exception e )
		{
			return e.Message;
		}

		return Superuser.ModuleWrite( Name, holds.Write().ToJsonString() );
	}

	/// <summary>The saved holds, or null when there are none or the file can't be read (reported).</summary>
	public static SuperuserPlayerCommandsHolds Load()
	{
		try
		{
			var saved = Superuser.ModuleRead( Name );
			return saved is null ? null : SuperuserPlayerCommandsHolds.Read( SuperuserJson.Parse( saved ) );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser player commands: the held players couldn't be read, nobody is held: " + e.Message );
			return null;
		}
	}

	/// <summary>Position <c>first</c>..<c>first</c>+2 of a placed record.</summary>
	public static Vector3 At( SuperuserPlayerCommandsHoldRecord record, int first )
		=> new Vector3( record.Tenths( first ) / 10f, record.Tenths( first + 1 ) / 10f, record.Tenths( first + 2 ) / 10f );

	public static long Tenths( float value ) => (long)MathF.Round( value * 10f );

	static SuperuserPlayerCommandsHoldRecord Record( SuperuserPlayerCommandsHeld held )
	{
		if ( !held.Frozen && !held.Jailed ) throw new Exception( $"{held.SteamId} holds nothing." );
		var mode = held.Frozen && held.Jailed ? "b" : held.Frozen ? "f" : "j";
		var tenths = new List<long>();
		if ( held.Placed )
		{
			foreach ( var spot in new List<Vector3> { held.FreezeSpot, held.Cell, held.Before } )
			{
				tenths.Add( Tenths( spot.x ) );
				tenths.Add( Tenths( spot.y ) );
				tenths.Add( Tenths( spot.z ) );
			}
		}

		return new SuperuserPlayerCommandsHoldRecord( held.SteamId, mode, tenths );
	}
}

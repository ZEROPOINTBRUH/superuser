/// <summary>Host-only map loads. The host calls <see cref="Game.ChangeSceneAsync"/> so every connected client follows.</summary>
public static class SuperuserPlayerCommandsMap
{
	/// <summary>
	/// Loads <paramref name="map"/> (an sbox.game package ident). Returning players are saved first so a locked server
	/// lets them back in. Does nothing when this machine is not the host.
	/// </summary>
	public static void LoadNow( SuperuserPlayerCommandsServer server, string map )
	{
		if ( server is null || !SuperuserHost.IsHostMachine() ) return;
		map = (map ?? "").Trim().ToLowerInvariant();
		if ( map == "" ) map = SuperuserPlayerCommandsServer.CurrentMap();
		if ( !SuperuserMapsLists.IsIdent( map ) )
		{
			Log.Warning( $"Superuser player commands: '{map}' isn't a map package ident, so nothing loaded." );
			return;
		}

		var unsaved = server.Reload.Leaving( SuperuserUtc.Seconds( DateTime.UtcNow ) );
		if ( unsaved is not null )
		{
			Log.Warning( "Superuser player commands: the map couldn't load because returning players couldn't be saved: " + unsaved );
			return;
		}

		_ = LoadAsync( map );
	}

	static async Task LoadAsync( string target )
	{
		try
		{
			var ok = await Game.ChangeSceneAsync( target );
			if ( !ok ) Log.Warning( $"Superuser player commands: the map change to {target} didn't succeed." );
		}
		catch ( Exception e )
		{
			Log.Warning( $"Superuser player commands: the map change to {target} failed: {e.Message}" );
		}
	}
}

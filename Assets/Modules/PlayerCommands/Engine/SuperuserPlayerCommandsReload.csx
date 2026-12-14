/// <summary>
/// What a map change or restart carries over, saved in playercommands.reload: a /map or /restart still waiting for its
/// delay (so a module restart in those seconds doesn't drop it), and the players who were on when the map was loaded,
/// whom a locked or whitelisted server lets back in for <see cref="ReturnSeconds"/>. Saved as
/// {"map":"…","at":unix,"players":["7656…"],"until":unix}.
/// </summary>
public sealed class SuperuserPlayerCommandsReload
{
	public const string File = "playercommands.reload";
	public const long ReturnSeconds = 300;
	public const long StaleSeconds = 60;
	public const int MaximumPlayers = 256;

	List<string> _returning = new List<string>();
	long _until;

	/// <summary>The map waiting to load ("" for none) and when (unix seconds).</summary>
	public string Pending { get; private set; } = "";
	public long PendingAt { get; private set; }

	public bool IsReturning( string steamId, long now ) => now < _until && _returning.Contains( steamId );

	/// <summary>Reads the saved file; a missing one leaves nothing pending, a bad one is reported and ignored.</summary>
	public void Load( long now )
	{
		try
		{
			var text = Superuser.ModuleRead( File );
			if ( text is null ) return;
			var data = SuperuserJson.Parse( text );
			SuperuserJson.Fields( data, "map,at,players,until", "reload" );
			var map = SuperuserJson.Text( data, "map", 128, "reload" );
			var at = SuperuserJson.Long( data, "at", "reload" );
			if ( map != "" && at >= now - StaleSeconds )
			{
				Pending = map;
				PendingAt = at;
			}

			_until = SuperuserJson.Long( data, "until", "reload" );
			_returning = SuperuserJson.Texts( data, "players", MaximumPlayers, 20, "reload" );
		}
		catch ( Exception e )
		{
			Log.Warning( "Superuser player commands: the pending map load and returning players couldn't be read: " + e.Message );
		}
	}

	/// <summary>Forgets a pending map load (maps can't be loaded on this Sandbox version); null when saved, else why not.</summary>
	public string Drop()
	{
		Pending = "";
		return Save();
	}

	/// <summary>
	/// The map loads now: nothing is pending any more and the players on now may come back for a while. Null when saved;
	/// otherwise the load mustn't happen (the saved pending load would run again after it).
	/// </summary>
	public string Leaving( long now )
	{
		Pending = "";
		_returning = new List<string>();
		foreach ( var connection in Connection.All )
			if ( !connection.IsHost && _returning.Count < MaximumPlayers ) _returning.Add( connection.SteamId.ToString() );
		_until = now + ReturnSeconds;
		return Save();
	}

	string Save()
	{
		var data = new JsonObject();
		data["map"] = JsonValue.Create( Pending );
		data["at"] = JsonValue.Create( PendingAt );
		data["players"] = SuperuserJson.TextArray( _returning );
		data["until"] = JsonValue.Create( _until );
		return Superuser.ModuleWrite( File, data.ToJsonString() );
	}
}

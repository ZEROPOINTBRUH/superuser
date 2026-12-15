/// <summary>
/// Honeypots: an object the host spawns while the honeypot check is on, named like a server's admin tools, whose
/// network calls are named like what a cheat menu looks for (god mode, noclip, give, console commands, convars,
/// becoming admin). Nothing in the game, Superuser or its modules ever calls them; a player's machine that does was
/// made to by something that searched the game's network calls for them. Each call is kept on the host for the check
/// (<see cref="Trips"/>), rate-limited and capped per caller so one spammer cannot drop another player's trip, with
/// control characters stripped from client arguments. Self-destructs if the check stops ticking.
/// </summary>
public sealed class CAnticheatHoneypot : Component
{
	public const int MostQueued = 256;
	public const int MostPerCaller = 2;
	public const int MostCallsPerSecond = 4;
	const int MostArgument = 64;
	const int MostScanned = 256;
	const double AcceptIdle = 0.35;
	const double IdleSeconds = 1.0;

	CAnticheatInbox _inbox = new CAnticheatInbox( MostQueued, MostPerCaller, MostCallsPerSecond, 1.0 );
	List<Connection> _callers = new List<Connection>();
	List<Guid> _callerIds = new List<Guid>();
	List<string> _calls = new List<string>();
	double _idle;

	public int Dropped => _inbox.Dropped;

	/// <summary>Tells the object the honeypot check is active on this tick.</summary>
	public void Keep()
	{
		_idle = 0.0;
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost || !IsHostObject( GameObject ) ) return;
		_idle += Math.Min( (double)Time.Delta, 0.1 );
		if ( _idle >= IdleSeconds ) GameObject.Destroy();
	}

	[Rpc.Host]
	public void SetGodMode( bool enabled )
	{
		Trip( "SetGodMode", enabled ? "true" : "false" );
	}

	[Rpc.Host]
	public void SetNoclip( bool enabled )
	{
		Trip( "SetNoclip", enabled ? "true" : "false" );
	}

	[Rpc.Host]
	public void SetHealth( float health )
	{
		Trip( "SetHealth", float.IsFinite( health ) ? Math.Round( health ).ToString() : "?" );
	}

	[Rpc.Host]
	public void GiveWeapon( string weapon )
	{
		Trip( "GiveWeapon", weapon );
	}

	[Rpc.Host]
	public void GiveAll()
	{
		Trip( "GiveAll", "" );
	}

	[Rpc.Host]
	public void RunConsoleCommand( string command )
	{
		Trip( "RunConsoleCommand", command );
	}

	[Rpc.Host]
	public void SetConVar( string name, string value )
	{
		Trip( "SetConVar", (name ?? "") + " " + (value ?? "") );
	}

	[Rpc.Host]
	public void SetAdmin( bool enabled )
	{
		Trip( "SetAdmin", enabled ? "true" : "false" );
	}

	[Rpc.Host]
	public void KillAll()
	{
		Trip( "KillAll", "" );
	}

	void Trip( string call, string argument )
	{
		var caller = Rpc.Caller;
		if ( !Networking.IsHost || !IsHostObject( GameObject ) || caller is null || caller.IsHost || _idle >= AcceptIdle ) return;
		if ( !_inbox.Admit( caller.Id, (double)RealTime.Now ) ) return;
		_callers.Add( caller );
		_callerIds.Add( caller.Id );
		_calls.Add( call + "(" + Clean( argument ) + ")" );
	}

	static string Clean( string text )
	{
		text = text ?? "";
		if ( text.Length > MostArgument ) text = text.Substring( 0, MostArgument );
		var dirty = false;
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			if ( c < ' ' || c == 127 )
			{
				dirty = true;
				break;
			}
		}

		if ( !dirty ) return text;
		var chars = new char[text.Length];
		for ( int i = 0; i < text.Length; i++ )
		{
			var c = text[i];
			chars[i] = c < ' ' || c == 127 ? ' ' : c;
		}

		return new string( chars );
	}

	/// <summary>Calls not yet judged.</summary>
	public int Trips => _calls.Count;

	public Connection Caller( int index ) => _callers[index];

	/// <summary>The call as made: "GiveWeapon(rpg)".</summary>
	public string Call( int index ) => _calls[index];

	/// <summary>Forgets the first <paramref name="count"/> calls (judged).</summary>
	public void Take( int count )
	{
		count = Math.Min( count, _calls.Count );
		if ( count <= 0 ) return;
		for ( int i = 0; i < count; i++ ) _inbox.Release( _callerIds[i] );
		_callers.RemoveRange( 0, count );
		_callerIds.RemoveRange( 0, count );
		_calls.RemoveRange( 0, count );
	}

	public void Forget( Connection player )
	{
		if ( player is not null ) _inbox.Forget( player.Id );
	}

	static bool IsHostObject( GameObject go )
	{
		if ( go is null || go.IsDestroyed || go.Network.Owner is not null ) return false;
		var creator = Connection.Find( go.Network.CreatorId );
		return creator is null || creator.IsHost;
	}

	public static CAnticheatHoneypot Find( Scene scene )
	{
		if ( scene is null ) return null;
		var scanned = 0;
		foreach ( var trap in scene.GetAllComponents<CAnticheatHoneypot>() )
		{
			if ( ++scanned > MostScanned ) break;
			if ( IsHostObject( trap.GameObject ) ) return trap;
		}

		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static CAnticheatHoneypot Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null || scene is null || !Networking.IsActive ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Admin Tools";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var trap = holder.Components.Create<CAnticheatHoneypot>();
		holder.NetworkSpawn( true, null );
		return trap;
	}

	public static void Remove( Scene scene )
	{
		if ( scene is null ) return;
		var scanned = 0;
		foreach ( var trap in scene.GetAllComponents<CAnticheatHoneypot>() )
		{
			if ( ++scanned > MostScanned ) break;
			if ( IsHostObject( trap.GameObject ) ) trap.GameObject.Destroy();
		}
	}
}

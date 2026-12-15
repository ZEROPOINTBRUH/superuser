/// <summary>
/// CAnticheat's part on players' machines: an object the host spawns while the heartbeat or camera check runs. The
/// host sends a player's machine a heartbeat challenge (<see cref="Ask"/>) or a view poll (<see cref="AskView"/>), only
/// to that player; the machine answers at once from the network callback (no frame of its own needed, so a stalled or
/// unfocused game still answers when it catches up). Heartbeat answers go through a per-caller bounded queue and rate
/// limit (<see cref="CAnticheatInbox"/>) so one spamming client never starves other players; camera view polls update
/// each player's last view on a separate per-caller rate limit without touching the heartbeat queue.
/// </summary>
public sealed class CAnticheatBeat : Component
{
	public const int MostQueued = 512;
	public const int MostPerCaller = 6;
	public const int MostAnswersPerSecond = 8;
	public const int MostViewsPerSecond = 4;
	const int MostViews = 256;
	const int MostScanned = 256;
	const double AcceptIdle = 0.35;
	const double IdleSeconds = 1.0;

	// Host only: per-caller admission, answers not yet judged (oldest first), and each connection's last reported view
	CAnticheatInbox _inbox = new CAnticheatInbox( MostQueued, MostPerCaller, MostAnswersPerSecond, 1.0 );
	CAnticheatInbox _viewLimit = new CAnticheatInbox( 0, 0, MostViewsPerSecond, 1.0 );
	List<Connection> _from = new List<Connection>();
	List<Guid> _callerIds = new List<Guid>();
	List<string> _nonces = new List<string>();
	List<string> _proofs = new List<string>();
	List<Vector3> _views = new List<Vector3>();
	List<double> _at = new List<double>();
	Dictionary<Guid, Vector3> _lastView = new Dictionary<Guid, Vector3>();
	Dictionary<Guid, double> _lastViewAt = new Dictionary<Guid, double>();
	double _beatIdle;
	double _viewIdle;

	/// <summary>Answers or view reports the host dropped due to per-caller rate limits or full queues.</summary>
	public int Dropped => _inbox.Dropped + _viewLimit.Dropped;

	/// <summary>Tells the object the heartbeat check is active on this tick.</summary>
	public void KeepBeat()
	{
		_beatIdle = 0.0;
	}

	/// <summary>Tells the object the camera check is active on this tick.</summary>
	public void KeepView()
	{
		_viewIdle = 0.0;
	}

	protected override void OnUpdate()
	{
		if ( !Networking.IsHost || !IsHostObject( GameObject ) ) return;
		var step = Math.Min( (double)Time.Delta, 0.1 );
		_beatIdle += step;
		_viewIdle += step;
		if ( _beatIdle >= IdleSeconds && _viewIdle >= IdleSeconds ) GameObject.Destroy();
	}

	/// <summary>A heartbeat challenge for this machine (only the player it is sent to receives it): answered at once.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Ask( string nonce )
	{
		if ( Networking.IsHost || (Rpc.Caller is not null && !Rpc.Caller.IsHost) ) return;
		if ( Scene is null || nonce is null || nonce.Length > CAnticheatBeatBook.MostNonce ) return;
		var camera = Scene.Camera;
		var view = camera is null ? Vector3.Zero : camera.WorldPosition;
		Answer( nonce, CAnticheatProof.Of( nonce, view.x, view.y, view.z ), view );
	}

	/// <summary>A view-only poll for the camera check: answered without hashing or touching the heartbeat queue.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void AskView()
	{
		if ( Networking.IsHost || (Rpc.Caller is not null && !Rpc.Caller.IsHost) ) return;
		if ( Scene is null ) return;
		var camera = Scene.Camera;
		ReportView( camera is null ? Vector3.Zero : camera.WorldPosition );
	}

	/// <summary>A machine's heartbeat answer, rate-limited and queue-capped per caller on the host.</summary>
	[Rpc.Host( NetFlags.Reliable )]
	public void Answer( string nonce, string proof, Vector3 view )
	{
		var caller = Rpc.Caller;
		if ( !Networking.IsHost || !IsHostObject( GameObject ) || caller is null || caller.IsHost || _beatIdle >= AcceptIdle ) return;
		if ( !float.IsFinite( view.x ) || !float.IsFinite( view.y ) || !float.IsFinite( view.z ) ) return;
		var now = (double)RealTime.Now;
		if ( !_inbox.Admit( caller.Id, now ) ) return;

		_from.Add( caller );
		_callerIds.Add( caller.Id );
		_nonces.Add( Cut( nonce, CAnticheatBeatBook.MostNonce + 1 ) );
		_proofs.Add( Cut( proof, CAnticheatProof.Length + 1 ) );
		_views.Add( view );
		_at.Add( now );
		RecordView( caller.Id, view, now );
	}

	/// <summary>A machine's camera view report, rate-limited per caller on the host.</summary>
	[Rpc.Host( NetFlags.Reliable )]
	public void ReportView( Vector3 view )
	{
		var caller = Rpc.Caller;
		if ( !Networking.IsHost || !IsHostObject( GameObject ) || caller is null || caller.IsHost || _viewIdle >= AcceptIdle ) return;
		if ( !float.IsFinite( view.x ) || !float.IsFinite( view.y ) || !float.IsFinite( view.z ) ) return;
		var now = (double)RealTime.Now;
		if ( !_viewLimit.Admit( caller.Id, now ) ) return;
		RecordView( caller.Id, view, now );
	}

	void RecordView( Guid id, Vector3 view, double now )
	{
		if ( !_lastView.ContainsKey( id ) && _lastView.Count >= MostViews ) return;
		_lastView[id] = view;
		_lastViewAt[id] = now;
	}

	/// <summary>The host: sends <paramref name="player"/>'s machine a heartbeat challenge.</summary>
	public void SendAsk( Connection player, string nonce )
	{
		if ( player is null || nonce is null ) return;
		using ( Rpc.FilterInclude( player ) )
		{
			Ask( nonce );
		}
	}

	/// <summary>The host: asks <paramref name="player"/>'s machine for its current camera view.</summary>
	public void SendAskView( Connection player )
	{
		if ( player is null ) return;
		using ( Rpc.FilterInclude( player ) )
		{
			AskView();
		}
	}

	/// <summary>Answers waiting to be judged.</summary>
	public int Waiting => _nonces.Count;

	public Connection From( int index ) => _from[index];
	public string Nonce( int index ) => _nonces[index];
	public string Proof( int index ) => _proofs[index];
	public Vector3 Reported( int index ) => _views[index];
	public double At( int index ) => _at[index];

	/// <summary>Forgets the first <paramref name="count"/> answers (the heartbeat check judged them).</summary>
	public void Take( int count )
	{
		count = Math.Min( count, _nonces.Count );
		if ( count <= 0 ) return;
		for ( int i = 0; i < count; i++ ) _inbox.Release( _callerIds[i] );
		_from.RemoveRange( 0, count );
		_callerIds.RemoveRange( 0, count );
		_nonces.RemoveRange( 0, count );
		_proofs.RemoveRange( 0, count );
		_views.RemoveRange( 0, count );
		_at.RemoveRange( 0, count );
	}

	/// <summary>Whether a view from <paramref name="player"/> came at or after <paramref name="since"/> (RealTime).</summary>
	public bool HasView( Connection player, double since ) => player is not null && _lastViewAt.ContainsKey( player.Id ) && _lastViewAt[player.Id] >= since;

	/// <summary>The player's last reported view (zero before one).</summary>
	public Vector3 View( Connection player ) => player is not null && _lastView.ContainsKey( player.Id ) ? _lastView[player.Id] : Vector3.Zero;

	/// <summary>When the player's last view came (RealTime; -1 before one).</summary>
	public double ViewAt( Connection player ) => player is not null && _lastViewAt.ContainsKey( player.Id ) ? _lastViewAt[player.Id] : -1;

	public void Forget( Connection player )
	{
		if ( player is null ) return;
		_lastView.Remove( player.Id );
		_lastViewAt.Remove( player.Id );
		_inbox.Forget( player.Id );
		_viewLimit.Forget( player.Id );
	}

	static string Cut( string text, int most )
	{
		text = text ?? "";
		return text.Length > most ? text.Substring( 0, most ) : text;
	}

	static bool IsHostObject( GameObject go )
	{
		if ( go is null || go.IsDestroyed || go.Network.Owner is not null ) return false;
		var creator = Connection.Find( go.Network.CreatorId );
		return creator is null || creator.IsHost;
	}

	/// <summary>The host-spawned object in the scene (never a client-spawned spoof), or null.</summary>
	public static CAnticheatBeat Find( Scene scene )
	{
		if ( scene is null ) return null;
		var scanned = 0;
		foreach ( var beat in scene.GetAllComponents<CAnticheatBeat>() )
		{
			if ( ++scanned > MostScanned ) break;
			if ( IsHostObject( beat.GameObject ) ) return beat;
		}

		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static CAnticheatBeat Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null || scene is null || !Networking.IsActive ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "CAnticheat client";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var beat = holder.Components.Create<CAnticheatBeat>();
		holder.NetworkSpawn( true, null );
		return beat;
	}

	/// <summary>The host: removes every host-owned beat object (CAnticheat stopped).</summary>
	public static void Remove( Scene scene )
	{
		if ( scene is null ) return;
		var scanned = 0;
		foreach ( var beat in scene.GetAllComponents<CAnticheatBeat>() )
		{
			if ( ++scanned > MostScanned ) break;
			if ( IsHostObject( beat.GameObject ) ) beat.GameObject.Destroy();
		}
	}
}

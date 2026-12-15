/// <summary>
/// Maps on the network: one object the host spawns while the module runs. Staff ask the host for the maps state
/// (<see cref="AskState"/>), to change the map or restart it (<see cref="AskChange"/>) and to stop a countdown
/// (<see cref="AskCancel"/>); the host checks each request (permission, rate, values) in <see cref="Host"/> and answers
/// only the staff who asked, by RPC (nothing here is synced to every player). What this machine heard is in
/// <see cref="Seen"/>.
/// </summary>
public sealed class SuperuserMapsNet : Component
{
	SuperuserMapsHost _host;
	bool _halted;
	SuperuserMapsSeen _seen = new SuperuserMapsSeen();

	/// <summary>The host's state (made on first use, once Superuser is ready); null on other machines and until then.</summary>
	public SuperuserMapsHost Host
	{
		get
		{
			if ( _host is not null || _halted || !SuperuserHost.IsHostMachine() || !Superuser.IsReady() ) return _host;
			_host = new SuperuserMapsHost();
			_host.Load();
			return _host;
		}
	}

	/// <summary>What this machine heard from the host (every machine; filled only for staff who asked).</summary>
	public SuperuserMapsSeen Seen => _seen;

	protected override void OnUpdate()
	{
		var host = Host;
		if ( host is not null ) host.Tick( this );
	}

	protected override void OnDestroy()
	{
		Halt();
	}

	/// <summary>The module stopped: the host's state goes (a late check is ignored) and no new one is made on this object.</summary>
	public void Halt()
	{
		_halted = true;
		var host = _host;
		_host = null;
		if ( host is not null ) host.Stopped();
	}

	// ---- Staff to the host

	/// <summary>Sends this admin the maps state now and whenever it changes.</summary>
	[Rpc.Host]
	public void AskState()
	{
		var host = Host;
		if ( host is not null ) host.AskState( this, Caller() );
	}

	/// <summary>Changes the map to <paramref name="map"/> (an sbox.game ident; "" restarts the current map) after <paramref name="seconds"/> (0, 10, 30 or 60).</summary>
	[Rpc.Host]
	public void AskChange( string map, int seconds )
	{
		var host = Host;
		if ( host is not null ) host.AskChange( this, Caller(), map, seconds );
	}

	/// <summary>Stops a map change that is being checked or counting down.</summary>
	[Rpc.Host]
	public void AskCancel()
	{
		var host = Host;
		if ( host is not null ) host.AskCancel( this, Caller() );
	}

	static Connection Caller() => Rpc.Caller ?? Connection.Local;

	// ---- The host to one admin

	/// <summary>The maps state (only the admin it is sent to receives it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Told( string json )
	{
		if ( !FromHost() ) return;
		_seen.Told( json );
	}

	/// <summary>Why the host didn't do what this admin asked, in plain words.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Refused( string text )
	{
		if ( !FromHost() ) return;
		_seen.Refused( text );
	}

	public void SendState( Connection to, string json )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Told( json );
	}

	public void SendRefusal( Connection to, string text )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) Refused( text );
	}

	static bool FromHost() => Rpc.Caller is null || Rpc.Caller.IsHost;

	// ---- The host checks a map on sbox.game (async: the answer comes in a later tick)

	/// <summary>Asks sbox.game about <paramref name="map"/>; the host hears back with the same <paramref name="token"/>.</summary>
	public void Check( int token, string map )
	{
		var task = Fetch( token, map );
	}

	async Task Fetch( int token, string map )
	{
		var package = await Package.Fetch( map, false );
		var host = _host;
		if ( host is not null ) host.Checked( this, token, package );
	}

	/// <summary>The object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserMapsNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserMapsNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static SuperuserMapsNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser maps";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserMapsNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}
}

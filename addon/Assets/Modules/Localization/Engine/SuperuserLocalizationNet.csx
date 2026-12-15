/// <summary>
/// Localization on the network: one object the host spawns while the module runs. Syncs the server's default language
/// (<c>localization.default</c>) to every connected machine, ensures the lazy language packs are registered on clients,
/// loads each admin's saved local language preference, and delivers per-caller <c>/language</c> changes from the host.
/// </summary>
public sealed class SuperuserLocalizationNet : Component
{
	/// <summary>The server's default menu language code; only the host writes it.</summary>
	[Sync( SyncFlags.FromHost )] public string DefaultLanguage { get; set; } = SuperuserLocale.DefaultCode;

	bool _ready;
	string _appliedDefault = "";

	/// <summary>The module's object in a scene (not one being destroyed), or null.</summary>
	public static SuperuserLocalizationNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<SuperuserLocalizationNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: creates and networks the object once while the module is running.</summary>
	public static SuperuserLocalizationNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser Localization";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<SuperuserLocalizationNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn( true, null );
		return net;
	}

	/// <summary>The host: removes the object when the module stops.</summary>
	public static void Remove( Scene scene )
	{
		var net = Find( scene );
		if ( net is not null ) net.GameObject.Destroy();
	}

	protected override void OnUpdate()
	{
		if ( GameObject.IsDestroyed ) return;
		if ( SuperuserHost.IsHostMachine() && Networking.IsActive && !GameObject.Network.Active )
			GameObject.NetworkSpawn( true, null );
		InitLocal();
		ApplyServerDefault();
	}

	protected override void OnDestroy()
	{
		SuperuserLocale.SetEnabled( false );
		SuperuserLocale.SetServerDefault( SuperuserLocale.DefaultCode );
	}

	void InitLocal()
	{
		if ( _ready ) return;
		_ready = true;
		SuperuserLocale.SetEnabled( true );
		SuperuserLocalizationPacks.RegisterAll();
		var local = Connection.Local;
		if ( local is null || !local.IsDedicatedServer ) SuperuserLocaleMemory.Load();
	}

	void ApplyServerDefault()
	{
		var synced = SuperuserLocale.Normalize( DefaultLanguage );
		if ( synced == "" ) synced = SuperuserLocale.DefaultCode;
		if ( synced == _appliedDefault ) return;
		_appliedDefault = synced;
		SuperuserLocale.SetServerDefault( synced );
	}

	/// <summary>The host: updates one caller's local language after they ran <c>/language</c> on the host.</summary>
	public void SendLanguage( Connection to, string code )
	{
		if ( to is null ) return;
		using ( Rpc.FilterInclude( to ) ) TellLanguage( code ?? "" );
	}

	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void TellLanguage( string code )
	{
		if ( Rpc.Caller is not null && !Rpc.Caller.IsHost ) return;
		SuperuserLocalizationPacks.RegisterAll();
		SuperuserLocaleMemory.Set( code );
	}
}

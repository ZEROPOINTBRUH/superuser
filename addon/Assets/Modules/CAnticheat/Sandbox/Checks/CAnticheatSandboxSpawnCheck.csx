/// <summary>
/// Shared base of the Sandbox checks that watch what players spawn (the spawn and dupe guard); not a check itself (no
/// id). Puts a <see cref="CAnticheatSpawnHook"/> on CAnticheat's object, which hands it Sandbox's spawn events while
/// CAnticheat runs.
/// </summary>
public class CAnticheatSandboxSpawnCheck : CAnticheatCheck
{
	/// <summary>
	/// The <see cref="CAnticheatSpawnHook"/> on CAnticheat's object. A public property typed Component: Breen refuses a
	/// base method writing a private field of a derived instance, and a script base class naming a script type.
	/// </summary>
	public Component Hook { get; private set; }

	/// <summary>A player is about to spawn something; set <c>e.Cancelled</c> to stop it.</summary>
	public virtual void Spawning( Global.ISpawnEvents.SpawnData e )
	{
	}

	/// <summary>A player spawned these objects.</summary>
	public virtual void Spawned( Global.ISpawnEvents.PostSpawnData e )
	{
	}

	/// <summary>Called each tick after the hook is in place: the check's own periodic work.</summary>
	public virtual void Scan( int budget )
	{
	}

	public override void OnTick( int budget )
	{
		if ( Hook is null || !Hook.IsValid() )
		{
			var home = Home();
			if ( home is null ) return;
			var hook = home.Components.Create<CAnticheatSpawnHook>();
			hook.Flags = hook.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
			hook.Check = this;
			Hook = hook;
		}

		Scan( budget );
	}

	public override void OnStop()
	{
		if ( Hook is not null && Hook.IsValid() ) Hook.Destroy();
		Hook = null;
	}

	/// <summary>How a spawn's content can be trusted: "dupe" (a player's saved build), "cloud" (a package from sbox.game) or "local" (the game's own).</summary>
	public static string Source( ISpawner spawner )
	{
		if ( spawner is DuplicatorSpawner ) return "dupe";
		return string.IsNullOrEmpty( spawner?.FullIdent ) ? "local" : "cloud";
	}
}

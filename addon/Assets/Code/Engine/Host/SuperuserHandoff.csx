/// <summary>
/// What Superuser hands the next host when the host leaves a player-hosted game (host migration). The host keeps one on
/// an object of its own that is never networked (NetworkMode.Never), so players never receive it; the engine's handoff
/// snapshot, sent only to the successor as the host leaves, is the one snapshot that includes such objects. It points at
/// the host's carried files (<see cref="SuperuserHandoffStore.Carried"/>, the live map: nothing is copied per change).
/// The successor takes it in <see cref="SuperuserHost"/>'s OnBecameHost and removes the object.
/// </summary>
public sealed class SuperuserHandoff : Component
{
	/// <summary>The handoff format (<see cref="SuperuserHandoffFiles.Schema"/>).</summary>
	[Property] public int Schema { get; set; }

	/// <summary>Whether the host's Superuser had loaded and every required file is carried.</summary>
	[Property] public bool Complete { get; set; }

	/// <summary>The players who hosted the game, comma separated (its owners on the next host).</summary>
	[Property] public string Hosts { get; set; } = "";

	/// <summary>Module files left behind because module files passed their share.</summary>
	[Property] public int LeftOut { get; set; }

	/// <summary>Superuser's carried files by data path.</summary>
	[Property] public Dictionary<string, string> Files { get; set; }

	protected override void OnStart()
	{
		if ( !IsHostCarrier( Scene, this ) ) Destroy();
	}

	/// <summary>The host: the carrier, made when missing, pointing at what the state would hand over now. Cheap enough for every frame.</summary>
	public static SuperuserHandoff Keep( Scene scene, SuperuserHandoff carrier, SuperuserHostState state )
	{
		if ( !IsHostCarrier( scene, carrier ) ) carrier = Make( scene );
		var handoff = state.Handoff;
		carrier.Schema = SuperuserHandoffFiles.Schema;
		carrier.Files = handoff.Carried;
		carrier.Complete = (state.IsReady || state.IsMigrated) && state.HasHandoff && handoff.IsComplete;
		carrier.Hosts = state.HandoffHosts;
		carrier.LeftOut = state.HandoffLeftOut;
		return carrier;
	}

	/// <summary>Whether a carrier is a host-only root object (the only kind the engine's host-handoff snapshot can place).</summary>
	public static bool IsHostCarrier( Scene scene, SuperuserHandoff carrier )
	{
		if ( scene is null || carrier is null || carrier.GameObject is null || carrier.GameObject.IsDestroyed ) return false;
		var holder = carrier.GameObject;
		return holder.Parent == scene && holder.NetworkMode == NetworkMode.Never && !holder.Network.Active;
	}

	/// <summary>
	/// Every host-only carrier in the scene other than <c>own</c> (what a previous host handed over); any stray
	/// <see cref="SuperuserHandoff"/> on another object is removed.
	/// </summary>
	public static List<SuperuserHandoff> Received( Scene scene, SuperuserHandoff own )
	{
		var found = new List<SuperuserHandoff>();
		if ( scene is null ) return found;
		foreach ( var carrier in scene.GetAllComponents<SuperuserHandoff>().ToList() )
		{
			if ( carrier == own || carrier is null || carrier.GameObject is null || carrier.GameObject.IsDestroyed ) continue;
			if ( IsHostCarrier( scene, carrier ) ) found.Add( carrier );
			else carrier.Destroy();
		}

		return found;
	}

	// Host-only, kept out of saves and of Sandbox's map cleanup (hidden)
	static SuperuserHandoff Make( Scene scene )
	{
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser handoff";
		holder.NetworkMode = NetworkMode.Never;
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.Hidden;
		return holder.Components.Create<SuperuserHandoff>();
	}
}

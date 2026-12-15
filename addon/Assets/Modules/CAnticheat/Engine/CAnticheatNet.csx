/// <summary>
/// CAnticheat on the network: one object the host spawns while a check needs it, to ask a player's own machine to put
/// their body back (movement is simulated there). Only the host may send; the player it is sent to moves their own
/// body, nobody else's. A cheat can ignore it, but then the movement checks see the player stay where they were.
/// </summary>
public sealed class CAnticheatNet : Component
{
	/// <summary>Puts this machine's own player at <paramref name="position"/> and stops them (only the player it is sent to receives it).</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void PutBack( Vector3 position )
	{
		if ( Rpc.Caller is not null && !Rpc.Caller.IsHost ) return;
		if ( float.IsNaN( position.x ) || float.IsNaN( position.y ) || float.IsNaN( position.z ) ) return;
		foreach ( var controller in Scene.GetAllComponents<PlayerController>() )
		{
			if ( controller.IsProxy || controller.Network.Owner != Connection.Local ) continue;
			controller.GameObject.WorldPosition = position;
			controller.GameObject.Transform.ClearInterpolation();
			if ( controller.Body is not null ) controller.Body.Velocity = Vector3.Zero;
			return;
		}
	}

	/// <summary>The host: asks <paramref name="player"/>'s machine to put their body at <paramref name="position"/>.</summary>
	public void SendPutBack( Connection player, Vector3 position )
	{
		if ( player is null ) return;
		using ( Rpc.FilterInclude( player ) )
		{
			PutBack( position );
		}
	}

	/// <summary>The object in the scene (not one being destroyed), or null.</summary>
	public static CAnticheatNet Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var net in scene.GetAllComponents<CAnticheatNet>() )
			if ( !net.GameObject.IsDestroyed ) return net;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static CAnticheatNet Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null || scene is null ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "CAnticheat net";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var net = holder.Components.Create<CAnticheatNet>();
		if ( Networking.IsActive ) holder.NetworkSpawn();
		return net;
	}

	/// <summary>The host: removes the object (CAnticheat stopped).</summary>
	public static void Remove( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) existing.GameObject.Destroy();
	}
}

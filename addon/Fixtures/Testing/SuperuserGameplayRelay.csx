/// <summary>
/// Dev-only (outside Assets/, never shipped): a test on the host asks a joined player's own machine what the Gameplay
/// module did there (movement values, game speed) and has it try Sandbox's own toolgun selection, physgun grab check
/// and spawn request against another player, as that player.
/// </summary>
public sealed class SuperuserGameplayRelay : Component
{
	/// <summary>The host asks the player named <c>name</c> to run <c>what</c> ("move", "tool Bob", "grab Bob", "spawn prop:…").</summary>
	[Rpc.Broadcast( NetFlags.HostOnly )]
	public void Ask( string name, string what )
	{
		if ( Networking.IsHost || Connection.Local is null || Connection.Local.DisplayName != name ) return;
		Report( what + " => " + Answer( what ) );
	}

	string Answer( string what )
	{
		var player = Player.FindLocalPlayer();
		if ( player is null ) return "no local player";
		if ( what == "move" )
		{
			var c = player.Controller;
			return $"walk={c.WalkSpeed} run={c.RunSpeed} crouch={c.DuckedSpeed} jump={c.JumpSpeed} accel={c.AccelerationTime} decel={c.DeaccelerationTime} timescale={Scene.TimeScale}";
		}

		if ( what == "pvp" ) return "AllowPvp=" + ServerSettings.AllowPvp + " SpawnProtection=" + Player.SpawnProtection;

		if ( what.StartsWith( "spawn " ) )
		{
			GameManager.Spawn( what.Substring( 6 ) );
			return "asked";
		}

		var target = Target( what.Substring( what.IndexOf( ' ' ) + 1 ) );
		if ( target is null ) return "no such player";
		if ( what.StartsWith( "grab " ) )
		{
			var grab = new IPhysgunEvent.GrabEvent { Grabber = Connection.Local };
			target.GameObject.Root.RunEvent<IPhysgunEvent>( x => x.OnPhysgunGrab( grab ) );
			return grab.Cancelled ? "refused" : "allowed";
		}

		var tool = player.GetComponentInChildren<InflatorTool>( true );
		if ( tool is null ) return "no inflator";
		var eye = player.EyeTransform.Position;
		var aim = target.WorldPosition + Vector3.Up * 40f;
		var point = tool.TraceFromRay( new Ray( eye, (aim - eye).Normal ), 4096f, player.GameObject );
		return point.IsValid() ? "selected " + point.GameObject.Root.Name : "refused";
	}

	Player Target( string name )
	{
		foreach ( var p in Scene.GetAllComponents<Player>() )
			if ( p.Network.Owner is not null && p.Network.Owner.DisplayName == name ) return p;
		return null;
	}

	[Rpc.Host]
	public void Report( string text )
	{
		Log.Info( $"[gprelay {Rpc.Caller?.DisplayName}] {text}" );
	}
}

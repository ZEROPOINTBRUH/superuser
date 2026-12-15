/// <summary>
/// Sandbox's own values for one player, kept on the player's object by each machine itself (never networked or saved),
/// recorded the first time Gameplay is about to change them: the movement values on the player's own machine, the
/// maximum health and armour on the host. Kept beside the player rather than in Gameplay's object, so a restart of the
/// module (a new object while the old one is still going away) reads the game's values, not Gameplay's.
/// </summary>
public sealed class SuperuserGameplayOriginals : Component
{
	public bool HasMovement { get; set; }
	public float Walk { get; set; }
	public float Run { get; set; }
	public float Crouch { get; set; }
	public float Jump { get; set; }
	public float Acceleration { get; set; }
	public float Deceleration { get; set; }

	public bool HasMaxima { get; set; }
	public float MaxHealth { get; set; }
	public float MaxArmour { get; set; }

	/// <summary>The record on this player's object, made (empty) when missing.</summary>
	public static SuperuserGameplayOriginals Of( GameObject player )
	{
		var originals = player.Components.Get<SuperuserGameplayOriginals>();
		if ( originals is not null ) return originals;
		originals = player.Components.Create<SuperuserGameplayOriginals>();
		originals.Flags = originals.Flags | ComponentFlags.NotNetworked | ComponentFlags.NotSaved;
		return originals;
	}

	/// <summary>On the player's own machine, before Gameplay first changes the controller.</summary>
	public void RememberMovement( PlayerController controller )
	{
		if ( HasMovement ) return;
		HasMovement = true;
		Walk = controller.WalkSpeed;
		Run = controller.RunSpeed;
		Crouch = controller.DuckedSpeed;
		Jump = controller.JumpSpeed;
		Acceleration = controller.AccelerationTime;
		Deceleration = controller.DeaccelerationTime;
	}

	/// <summary>On the host, before Gameplay first changes the maximums.</summary>
	public void RememberMaxima( Player player )
	{
		if ( HasMaxima ) return;
		HasMaxima = true;
		MaxHealth = player.MaxHealth;
		MaxArmour = player.MaxArmour;
	}
}

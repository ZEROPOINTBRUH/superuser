/// <summary>Opt-in restrictions. Sandbox records the endpoints, not who placed a wire. Use the source's
/// Ownable, as Sandbox does for signal delivery, then the device's owner for ownerless sources.</summary>
public static class SuperuserGameplayWire
{
	public const string Players = "gameplay.wire_players";
	public const string Explosives = "gameplay.wire_explosives";
	public const string Lights = "gameplay.wire_lights";
	public const string Igniters = "gameplay.wire_igniters";
	public const string Denied = "gameplay.wire_inputs_denied";
	public const string Radius = "gameplay.max_light_radius";
	public const string Fires = "gameplay.max_fires";

	public static void Declare()
	{
		const string group = "Wiring and effects";
		Superuser.Setting( Players, "bool", "true", 0, 0, "", group, "settings", "Target players",
			"Allow signals into players and their equipment, camera tracking of other players, and player detection by Wirebox target finders and rangers.", false );
		Superuser.Setting( Explosives, "bool", "true", 0, 0, "", group, "settings", "Wire explosives",
			"Allow wires that trigger grenades, rockets, dynamite or Wirebox explosives. Turning this off disconnects these inputs, not the rest of the contraption.", false );
		Superuser.Setting( Lights, "bool", "true", 0, 0, "", group, "settings", "Wire lights",
			"Allow signals to switch lights and control Wirebox lamps. Turn off to disconnect strobe circuits without removing the lights.", false );
		Superuser.Setting( Igniters, "bool", "true", 0, 0, "", group, "settings", "Wire igniters",
			"Allow the ignition input on Wirebox igniters. Extinguish still works.", false );
		Superuser.Setting( Denied, "list", "", 0, 0, "", group, "settings", "Blocked wire inputs",
			"Disconnect specific inputs by component and port ID, e.g. MotorEntity.Toggle, PointLightEntity.TurnOn, WireIgniter.A. Wire rules use the signal source owner's rank, then the device owner's if there is no source owner.", true );
		Superuser.Setting( Radius, "integer", "0", 0, 10000, "", group, "settings", "Maximum light reach",
			"Limit the radius of player-owned point lights, spotlights and Wirebox lamps, even when unwired. 0 leaves the range alone.", false );
		Superuser.Setting( Fires, "integer", "-1", -1, 1000, "", group, "settings", "Burning objects per owner",
			"Put out excess ignite effects on objects. Sandbox doesn't report the inspector user: the object's owner sets the limit. Unowned objects share the server limit. 0 puts them all out; -1 is unlimited.", false );
	}
}

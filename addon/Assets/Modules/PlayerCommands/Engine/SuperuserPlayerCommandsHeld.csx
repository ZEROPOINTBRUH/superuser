/// <summary>
/// A player the host holds in place: frozen where they stood, jailed in a cage, or both. Kept by Steam ID, so it
/// holds through death, respawn and a reconnect, and saved, so it holds through a module restart, a script reload and a
/// server restart.
/// </summary>
public sealed class SuperuserPlayerCommandsHeld
{
	public string SteamId { get; private set; }
	public bool Frozen { get; set; }
	public bool Jailed { get; set; }

	/// <summary>False for a hold carried over from another map: it is placed where the player is next seen.</summary>
	public bool Placed { get; set; } = true;

	/// <summary>Where a frozen player is held: their feet when frozen (or moved by an admin since).</summary>
	public Vector3 FreezeSpot { get; set; }

	/// <summary>The floor in the middle of the jail cell.</summary>
	public Vector3 Cell { get; set; }

	/// <summary>Where the player stood when jailed; unjail returns them there.</summary>
	public Vector3 Before { get; set; }

	public GameObject Cage { get; set; }

	/// <summary>When the host last put them back (RealTime), so a slow machine isn't flooded with moves.</summary>
	public float CorrectedAt { get; set; } = -100f;

	public SuperuserPlayerCommandsHeld( string steamId )
	{
		SteamId = steamId;
	}

	/// <summary>Where they must stay: the freeze spot while frozen (inside the cell when also jailed), else the cell.</summary>
	public Vector3 Anchor => Frozen ? FreezeSpot : Cell;

	/// <summary>A copy of the hold (not its cage), to put back when a change to it can't be saved.</summary>
	public SuperuserPlayerCommandsHeld Copy()
	{
		var copy = new SuperuserPlayerCommandsHeld( SteamId );
		copy.Restore( this );
		return copy;
	}

	/// <summary>Takes the state of <c>from</c> (not its cage).</summary>
	public void Restore( SuperuserPlayerCommandsHeld from )
	{
		Frozen = from.Frozen;
		Jailed = from.Jailed;
		Placed = from.Placed;
		FreezeSpot = from.FreezeSpot;
		Cell = from.Cell;
		Before = from.Before;
	}
}

/// <summary>The server as a whole, as the menu shows it. Plain data, kept in <see cref="SuperuserMenuData"/> by its feed.</summary>
public sealed class SuperuserMenuServer
{
	public string Name { get; set; } = "";
	public string Map { get; set; } = "";
	public int Players { get; set; }
	public int MaxPlayers { get; set; }

	/// <summary>When the server started (UTC ticks); 0 unknown.</summary>
	public long StartedTicks { get; set; }

	/// <summary>Superuser's version on the host.</summary>
	public string Version { get; set; } = "";

	/// <summary>Whether the host is a dedicated server.</summary>
	public bool Dedicated { get; set; }
}

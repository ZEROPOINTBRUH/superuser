/// <summary>An account linked to a player (an alt), with why it is linked. Plain data, filled by the menu's data feed.</summary>
public sealed class SuperuserMenuLinked
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";

	/// <summary>Why they are linked, one line ("Family-share owner", "Same client token", "Same network").</summary>
	public string Why { get; set; } = "";

	/// <summary>Whether that account is banned now.</summary>
	public bool Banned { get; set; }
}

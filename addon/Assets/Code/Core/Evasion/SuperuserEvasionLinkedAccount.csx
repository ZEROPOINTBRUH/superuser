/// <summary>One account linked to a player for the admin menu: Steam ID, plain-English reason (never raw IPs or hashes) and strength order.</summary>
public sealed class SuperuserEvasionLinkedAccount
{
	public string SteamId { get; private set; }
	public string Why { get; private set; }
	public int Priority { get; private set; }

	public SuperuserEvasionLinkedAccount( string steamId, string why, int priority )
	{
		SteamId = steamId ?? "";
		Why = why ?? "";
		Priority = priority;
	}
}

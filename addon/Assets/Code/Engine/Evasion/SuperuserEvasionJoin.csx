/// <summary>
/// One join waiting for its ban-evasion score: who, the connection (by its id), and what the join showed, hashes
/// only. Waits a few seconds for the player's client token unless it is in already.
/// </summary>
public sealed class SuperuserEvasionJoin
{
	public string Key { get; private set; }
	public string SteamId { get; private set; }
	public string Name { get; private set; }
	public string Owner { get; private set; }
	public string Ip { get; private set; }
	public string Subnet { get; private set; }
	public string Token { get; private set; } = "";

	/// <summary>Real time it was queued, for the token wait.</summary>
	public float Since { get; private set; }

	/// <summary>Staff asked for it: the score is kept, never alerted or acted on.</summary>
	public bool Quiet { get; private set; }

	public SuperuserEvasionJoin( string key, string steamId, string name, string owner, string ip, string subnet, float since, bool quiet )
	{
		Quiet = quiet;
		Key = key;
		SteamId = steamId;
		Name = name ?? "";
		Owner = owner ?? "";
		Ip = ip ?? "";
		Subnet = subnet ?? "";
		Since = since;
	}

	/// <summary>The client token the player's machine reported.</summary>
	public void Tokened( string token )
	{
		Token = token ?? "";
	}
}

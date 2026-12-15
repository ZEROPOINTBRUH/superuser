/// <summary>A player a player argument can name: one online now, or one who left this session (offline).</summary>
public sealed class SuperuserPlayerCandidate
{
	public string SteamId { get; private set; }
	public string DisplayName { get; private set; }

	/// <summary>False for a player who left this session (recently disconnected).</summary>
	public bool IsOnline { get; private set; } = true;

	public SuperuserPlayerCandidate( string steamId, string displayName )
	{
		SteamId = steamId;
		DisplayName = displayName;
	}

	/// <summary>A player who left this session: named only by arguments that don't need the player online.</summary>
	public static SuperuserPlayerCandidate Offline( string steamId, string displayName )
	{
		var candidate = new SuperuserPlayerCandidate( steamId, displayName );
		candidate.IsOnline = false;
		return candidate;
	}
}

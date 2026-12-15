/// <summary>What a player argument may name; parsing checks only whether the player must be online.</summary>
public enum SuperuserTargetPolicy
{
	/// <summary>Not a player argument.</summary>
	None,
	/// <summary>A player who is online now.</summary>
	OnlinePlayer,
	/// <summary>Any Steam ID, online or not.</summary>
	AnyPlayer,
	/// <summary>An online player the caller acts against (rank and immunity are checked when it runs).</summary>
	PunitiveOnlinePlayer,
	/// <summary>Any Steam ID the caller acts against (rank and immunity are checked when it runs).</summary>
	PunitiveAnyPlayer,
}

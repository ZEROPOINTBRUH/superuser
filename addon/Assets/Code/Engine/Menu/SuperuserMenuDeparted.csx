/// <summary>A player who left this session, as the menu's "recent" list shows them (kept in memory, newest first).</summary>
public sealed class SuperuserMenuDeparted
{
	public string SteamId { get; private set; }
	public string Name { get; private set; }

	/// <summary>When they joined and left (UTC Unix seconds).</summary>
	public long Joined { get; private set; }
	public long Left { get; private set; }
	public bool Vanished { get; private set; }

	public SuperuserMenuDeparted( string steamId, string name, long joined, long left, bool vanished )
	{
		SteamId = steamId;
		Name = name ?? "";
		Joined = joined;
		Left = left;
		Vanished = vanished;
	}
}

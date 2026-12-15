/// <summary>One player online, as the menu shows them. Plain data, kept in <see cref="SuperuserMenuData"/> by its feed.</summary>
public sealed class SuperuserMenuPlayer
{
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";

	/// <summary>The rank's key ("moderator") and its title ("Moderator").</summary>
	public string Rank { get; set; } = "";
	public string RankTitle { get; set; } = "";

	/// <summary>When a temporary rank ends (UTC ticks); 0 for a rank held for good.</summary>
	public long RankEndsTicks { get; set; }

	/// <summary>Whether the rank holds any admin permission.</summary>
	public bool IsStaff { get; set; }

	/// <summary>Round trip in milliseconds.</summary>
	public int Ping { get; set; }

	/// <summary>When they joined this session (UTC ticks).</summary>
	public long JoinedTicks { get; set; }

	/// <summary>Voice gagged now.</summary>
	public bool Gagged { get; set; }

	/// <summary>The prefix shown before their name ("[MOD]"); "" for none.</summary>
	public string Prefix { get; set; } = "";

	/// <summary>Warnings on record; -1 when this admin may not read history (the count isn't shown).</summary>
	public int Warnings { get; set; } = -1;

	/// <summary>Whether they are connected now (false in the "recent" list), and when they left (UTC ticks).</summary>
	public bool Online { get; set; } = true;
	public long LeftTicks { get; set; }

	/// <summary>Banned now (a player who just left, or whose ban is being enforced as they go).</summary>
	public bool Banned { get; set; }

	/// <summary>When the ban and the gag end (UTC ticks; 0: permanent or none), who made them and why: the state icons' tooltips, and what Undo puts back after a lift.</summary>
	public long BanEndsTicks { get; set; }
	public string BanBy { get; set; } = "";
	public string BanReason { get; set; } = "";
	public long GagEndsTicks { get; set; }
	public string GagBy { get; set; } = "";
	public string GagReason { get; set; } = "";

	/// <summary>Why staff should look at them (a ban-evasion score, anticheat flags), one line; "" when nothing.</summary>
	public string Flag { get; set; } = "";

	/// <summary>What this admin may do to them now (the host's permission and immunity check): "kick", "gag", "ungag", "warn", "ban", "unban", "note".</summary>
	public List<string> Actions { get; set; } = new List<string>();

	/// <summary>Why actions this admin's rank has are refused on them ("Same or higher rank"); "" when none is.</summary>
	public string Refused { get; set; } = "";
}

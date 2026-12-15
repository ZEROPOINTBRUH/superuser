/// <summary>
/// The head of one player's profile, online or not (the "profile" list keyed by their Steam ID: its only item): who
/// they are, their rank and state, the restrictions in force (a ban and a gag at most), what they did here, how many
/// items each of the profile's own lists holds, and what this admin may do to them. The lists themselves (history,
/// notes, linked, evidence, flags, addresses) are pages of their own, asked for when their section opens. Counts the
/// admin may not read come as -1. Plain data, filled by the menu's data feed.
/// </summary>
public sealed class SuperuserMenuProfile
{
	public string SteamId { get; set; } = "";

	/// <summary>Whether the host knows this Steam ID at all (seen once, or has records); false: only the ID is shown.</summary>
	public bool Known { get; set; }

	public string Name { get; set; } = "";

	/// <summary>Earlier names, newest first (at most 16).</summary>
	public List<string> Names { get; set; } = new List<string>();

	public string Rank { get; set; } = "";
	public string RankTitle { get; set; } = "";

	/// <summary>When a temporary rank ends (UTC ticks); 0 for a rank held for good.</summary>
	public long RankEndsTicks { get; set; }

	/// <summary>The prefix shown before their name ("[MOD]"); "" for none.</summary>
	public string Prefix { get; set; } = "";

	public bool Online { get; set; }
	public int Ping { get; set; }

	/// <summary>The Steam account that lent them the game by family sharing; "" when it is their own (or unknown).</summary>
	public string FamilyOwner { get; set; } = "";
	public string FamilyOwnerName { get; set; } = "";

	/// <summary>First and last seen (UTC ticks; last seen is now while online), how many sessions and the playtime.</summary>
	public long FirstSeenTicks { get; set; }
	public long LastSeenTicks { get; set; }
	public int Sessions { get; set; }
	public long PlaytimeMinutes { get; set; }

	/// <summary>The ban and the gag in force now (at most one of each).</summary>
	public List<SuperuserMenuRecord> Restrictions { get; set; } = new List<SuperuserMenuRecord>();

	/// <summary>Warning points counting now (toward the escalation rules); -1 when this admin may not read history.</summary>
	public int WarningPoints { get; set; } = -1;

	/// <summary>How many items the profile's lists hold: history and notes (-1: this admin may not read history), linked accounts, addresses (-1: this admin lacks admin.players.ip). Anticheat flags are a module's own list ("canticheat.flags").</summary>
	public int HistoryCount { get; set; } = -1;
	public int NotesCount { get; set; } = -1;
	public int LinkedCount { get; set; }
	public int AddressCount { get; set; } = -1;

	/// <summary>The ban-evasion score (0-100), its evidence being the "evidence" list; -1 when it was never scored.</summary>
	public int EvasionScore { get; set; } = -1;
	public int EvasionThreshold { get; set; }
	/// <summary>What the admin may do to this player now (the host's permission and immunity check): "kick", "gag", "ungag", "warn", "ban", "unban", "note".</summary>
	public List<string> Actions { get; set; } = new List<string>();

	/// <summary>Why actions the admin's rank has are refused on this player ("Same or higher rank"), "" when none is.</summary>
	public string Refused { get; set; } = "";
}

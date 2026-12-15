/// <summary>
/// One moderation record of a player, as the profile lists it (an active restriction, a history row or a note). Plain
/// data, filled by the menu's data feed.
/// </summary>
public sealed class SuperuserMenuRecord
{
	/// <summary>The record's id on the host (unique per server).</summary>
	public string Id { get; set; } = "";

	/// <summary>The short punishment ID (first 8 characters of Id).</summary>
	public string ShortId { get; set; } = "";

	/// <summary>"ban", "gag", "warn", "note" or "kick".</summary>
	public string Kind { get; set; } = "";

	public string Reason { get; set; } = "";

	/// <summary>Who did it: their name and Steam ID ("Server" and "" for the console).</summary>
	public string ActorName { get; set; } = "";
	public string ActorSteamId { get; set; } = "";

	/// <summary>When it was made (UTC ticks).</summary>
	public long CreatedTicks { get; set; }

	/// <summary>When a ban or gag ends (UTC ticks); 0 for permanent and for kinds without a length.</summary>
	public long ExpiresTicks { get; set; }

	/// <summary>"active", "expired" or "revoked" ("lifted" from older hosts) for bans and gags; "revoked" for a removed warning; "" otherwise.</summary>
	public string State { get; set; } = "";

	/// <summary>Warning points (warnings only).</summary>
	public int Points { get; set; }

	/// <summary>Whether the ban also bans the player's network address.</summary>
	public bool Ip { get; set; }

	/// <summary>Whether it was made by the warning policy (not owned by any one staff member).</summary>
	public bool Policy { get; set; }

	/// <summary>Changes made to this record after it was issued, oldest first.</summary>
	public List<SuperuserMenuEdit> Edits { get; set; } = new List<SuperuserMenuEdit>();
}

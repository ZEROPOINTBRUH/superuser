/// <summary>
/// One restriction in force (a ban or a voice gag), as the Bans section lists it. Plain data, filled by the menu's
/// data provider with the active restrictions this admin may see (bans with ban, unban or history permission; gags
/// with gag, ungag or history), newest first.
/// </summary>
public sealed class SuperuserMenuRestriction
{
	/// <summary>The moderation record's id: unique and stable while it lasts.</summary>
	public string Id { get; set; } = "";

	/// <summary>The short punishment ID shown to staff and players (first 8 characters of Id).</summary>
	public string ShortId { get; set; } = "";

	/// <summary>"ban" or "gag".</summary>
	public string Kind { get; set; } = "ban";

	/// <summary>The restricted player's Steam ID and last known name ("" when never seen).</summary>
	public string SteamId { get; set; } = "";
	public string Name { get; set; } = "";

	/// <summary>Why, as the player was told.</summary>
	public string Reason { get; set; } = "";

	/// <summary>Who issued it: their Steam ID ("" for the server console) and name ("Server" for the console).</summary>
	public string ActorSteamId { get; set; } = "";
	public string ActorName { get; set; } = "";

	/// <summary>When it was made, and when it ends (UTC ticks; 0: permanent).</summary>
	public long CreatedTicks { get; set; }
	public long ExpiresTicks { get; set; }

	/// <summary>Whether the ban also bans the player's network address.</summary>
	public bool Ip { get; set; }

	/// <summary>Whether it was made by the warning policy (not owned by any one staff member).</summary>
	public bool Policy { get; set; }

	/// <summary>Changes made to this restriction after it was issued, oldest first.</summary>
	public List<SuperuserMenuEdit> Edits { get; set; } = new List<SuperuserMenuEdit>();
}

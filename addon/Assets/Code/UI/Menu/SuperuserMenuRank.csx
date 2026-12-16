/// <summary>
/// One rank (group) as the menu shows it, owner and player included: its immunity, the ranks it inherits, the
/// permission keys it allows or denies itself (not inherited), how many players hold it, and the longest ban and gag
/// it may give. The "ranks" list fills the summary (id, title, immunity, parents, members); a rank's own entries and
/// limits come with its details (the "rank" page). Plain data, answered in <see cref="SuperuserMenuPage"/>s.
/// </summary>
public sealed class SuperuserMenuRank
{
	/// <summary>Its key ("moderator"); "owner" and "player" are the fixed ones.</summary>
	public string Id { get; set; } = "";

	/// <summary>Its name as shown ("Moderator").</summary>
	public string Title { get; set; } = "";

	/// <summary>0-99; owners are 100. Nobody acts on a higher rank.</summary>
	public int Immunity { get; set; }

	/// <summary>Including inherited immunity, as checked when assigning rank-specific settings.</summary>
	public int EffectiveImmunity { get; set; }

	/// <summary>The ranks whose permissions it inherits.</summary>
	public List<string> Parents { get; set; } = new List<string>();

	/// <summary>The keys it allows, and denies, itself.</summary>
	public List<string> Allowed { get; set; } = new List<string>();
	public List<string> Denied { get; set; } = new List<string>();

	/// <summary>How many players hold it (the player rank: 0, everyone without one holds it).</summary>
	public int Members { get; set; }

	/// <summary>The longest ban and gag it may give ("1d"); "" for no limit.</summary>
	public string BanLimit { get; set; } = "";
	public string GagLimit { get; set; } = "";
}

/// <summary>
/// One page of a list as the host answered a <see cref="SuperuserMenuQuery"/>, with the counts for the whole match.
/// Kept by <see cref="SuperuserMenuData"/>: the same query gets the same page object back, filled in place when the
/// answer comes and again whenever the list changes on the host (the last items stay until the new ones land), so
/// screens rebuild when <see cref="Stamp"/> moves. Pages are dropped when the menu closes (a pinned screen asks again):
/// screens keep showing their last answered rows while a new page is pending. A failed page is asked for again a few
/// seconds later, up to three times. Plain data.
/// </summary>
public sealed class SuperuserMenuPage
{
	/// <summary>Items a page.</summary>
	public const int PageSize = 20;

	/// <summary>What it answers (never change it).</summary>
	public SuperuserMenuQuery Query { get; set; } = new SuperuserMenuQuery();

	/// <summary>"pending" until the first answer, then "ok" or "failed" (<see cref="Problem"/> says why).</summary>
	public string State { get; set; } = "pending";

	public string Problem { get; set; } = "";

	/// <summary>How many items match the query in all, and in how many pages (at least 1).</summary>
	public int Count { get; set; }
	public int Pages { get; set; } = 1;

	/// <summary>
	/// At most <see cref="PageSize"/> items; cast each with <c>as</c> to the list's row class (restrictions:
	/// <see cref="SuperuserMenuRestriction"/>; players and recent: SuperuserMenuPlayer; …) or, for a module's own list,
	/// <c>JsonObject</c>.
	/// </summary>
	public List<object> Items { get; set; } = new List<object>();

	/// <summary>A new number each time an answer landed (<see cref="SuperuserMenuData.Answered"/>): rebuild when it moves.</summary>
	public int Stamp { get; set; }

	/// <summary>When a screen last asked for it (RealTime.Now): the page asked for longest ago is dropped first.</summary>
	public float AskedAt { get; set; }

	/// <summary>Feeds: whether the current ask went to the host (cleared to ask again after the list changed).</summary>
	public bool Sent { get; set; }

	/// <summary>Feeds: the host's version of the list this answer was cut from.</summary>
	public int Version { get; set; }

	/// <summary>Feeds: the list changed on the host since this answer; the next <see cref="SuperuserMenuData.Page"/> for it fetches it again.</summary>
	public bool Stale { get; set; }

	/// <summary>When the last answer landed (RealTime.Now), and how many times a failed answer was asked for again in a row.</summary>
	public float AnsweredAt { get; set; }
	public int Retries { get; set; }
}

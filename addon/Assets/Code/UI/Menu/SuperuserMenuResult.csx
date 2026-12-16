/// <summary>Where one request to the host stands (the command line without its /). Plain data, kept by <see cref="SuperuserMenuData"/>.</summary>
public sealed class SuperuserMenuResult
{
	public int Request { get; set; }

	/// <summary>The command line asked for.</summary>
	public string Command { get; set; } = "";

	/// <summary>"pending" until the host answers, then "ok" or "failed".</summary>
	public string State { get; set; } = "pending";

	/// <summary>The host's answer ("Kicked Ralph."), "" while pending.</summary>
	public string Text { get; set; } = "";

	public JsonObject Listing { get; set; }

	/// <summary>When it was asked (RealTime.Now).</summary>
	public float AskedAt { get; set; }

	/// <summary>Feeds: whether it went to the host.</summary>
	public bool Sent { get; set; }

	/// <summary>
	/// Command lines that undo it ('\n' between them, run in order; "" when it can't be undone or needs none), set by the
	/// feed before it answers: "unban 7656…" after a ban, the old rank after a rank change.
	/// </summary>
	public string Undo { get; set; } = "";

	/// <summary>A listing's column titles (empty: no table); set by the feed before it answers.</summary>
	public List<string> Columns { get; set; } = new List<string>();

	/// <summary>
	/// A listing's rows, cells in column order (a cell with a Steam id in <c>SteamIds</c> shows the player's avatar and
	/// name; <c>Tones</c> colour outcomes); at most 200.
	/// </summary>
	public List<SuperuserTableRow> Rows { get; set; } = new List<SuperuserTableRow>();
}

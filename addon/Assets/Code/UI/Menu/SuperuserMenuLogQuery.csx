/// <summary>
/// Which page of which log the Logs section asks for (<see cref="SuperuserMenuData.Log"/>). Filters are matched by
/// the host; "" matches everything. Plain data.
/// </summary>
public sealed class SuperuserMenuLogQuery
{
	/// <summary>Most characters a text filter keeps.</summary>
	public const int MostFilter = 64;

	/// <summary>The log: "audit", "connections", "kills", "spawns" or "tools" (one of <see cref="SuperuserMenuData.LogKinds"/>).</summary>
	public string Kind { get; set; } = "audit";

	/// <summary>Audit only: the command's key ("ban").</summary>
	public string Command { get; set; } = "";

	/// <summary>The actor's Steam ID, or part of their name (any case).</summary>
	public string Actor { get; set; } = "";

	/// <summary>The target's Steam ID, or part of their name (any case).</summary>
	public string Target { get; set; } = "";

	/// <summary>
	/// Audit only: "success", "nochange", "refused" (invalid, denied, notfound, unsupported, cancelled, conflict),
	/// "failed" (failed, storage) or "unknown" (no outcome written).
	/// </summary>
	public string Outcome { get; set; } = "";

	/// <summary>The page, from 0 (newest first, <see cref="SuperuserMenuLogPage.PageSize"/> entries a page).</summary>
	public int Page { get; set; }

	/// <summary>The outcome filter an audit outcome falls under (see <see cref="Outcome"/>): "" (unknown) is "unknown", never "success".</summary>
	public static string OutcomeGroup( string outcome )
	{
		switch ( outcome ?? "" )
		{
			case "success": return "success";
			case "nochange": return "nochange";
			case "invalid":
			case "denied":
			case "notfound":
			case "unsupported":
			case "cancelled":
			case "conflict": return "refused";
			case "failed":
			case "storage": return "failed";
		}
		return "unknown";
	}

	/// <summary>Whether <paramref name="other"/> asks for exactly the same page.</summary>
	public bool Same( SuperuserMenuLogQuery other )
		=> other is not null && other.Kind == Kind && other.Command == Command && other.Actor == Actor && other.Target == Target
			&& other.Outcome == Outcome && other.Page == Page;
}

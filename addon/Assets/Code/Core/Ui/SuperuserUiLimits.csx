/// <summary>
/// The fixed upper bounds the UI's loops run to (safety rule 2), engine-free. A loop that could meet more stops at its
/// bound: a list shows at most this much, a walk up the panel tree stops this high.
/// </summary>
public static class SuperuserUiLimits
{
	/// <summary>How far up the panel tree a walk to an ancestor goes.</summary>
	public const int MostDepth = 64;

	/// <summary>The most rows a table holds (sorting, filtering, paging run over at most these).</summary>
	public const int MostTableRows = 10000;

	/// <summary>The most choices a dropdown, menu, segmented control or suggestion list holds.</summary>
	public const int MostChoices = 500;

	/// <summary>The most characters the code editor holds (64 KB): line counts, finds and edits stay inside the budget.</summary>
	public const int MostCodeLength = 65536;

	/// <summary>The most columns a table has.</summary>
	public const int MostColumns = 16;
}

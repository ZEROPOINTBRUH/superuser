/// <summary>
/// One row a table shows (<c>SuperuserTable.SetRows</c>): a key unique in its table (a Steam id, a ban id), the text
/// of each cell in column order, optionally a sort key per cell (a time as ticks, a size in bytes; empty: the cells
/// sort by their text) and, for player columns, the Steam id whose avatar sits before the name. Plain data, engine-free.
/// </summary>
public sealed class SuperuserTableRow
{
	public string Key { get; set; } = "";
	public List<string> Cells { get; set; } = new List<string>();
	public List<string> SortKeys { get; set; } = new List<string>();

	/// <summary>Per cell, the Steam id of the player it names (null or "": none); read by player columns only.</summary>
	public List<string> SteamIds { get; set; } = new List<string>();

	/// <summary>
	/// Per cell, the status colour of its text: "" (none), "ok" (green), "warn" (amber), "error" (red) or "muted"
	/// (secondary). Status is the coloured words themselves, never a dot beside them.
	/// </summary>
	public List<string> Tones { get; set; } = new List<string>();

	/// <summary>Per cell, the words shown on hover (an exact UTC time under a relative one); null or "": none.</summary>
	public List<string> Tips { get; set; } = new List<string>();

	/// <summary>The text cell <paramref name="column"/> sorts by: its sort key when it has one, else its text; "" past the end.</summary>
	public string SortKeyAt( int column )
	{
		if ( column < 0 ) return "";
		if ( SortKeys is not null && column < SortKeys.Count && SortKeys[column] is not null ) return SortKeys[column];
		return Cells is not null && column < Cells.Count ? Cells[column] ?? "" : "";
	}

	/// <summary>The text of cell <paramref name="column"/>; "" past the end.</summary>
	public string CellAt( int column ) => Cells is not null && column >= 0 && column < Cells.Count ? Cells[column] ?? "" : "";

	/// <summary>The Steam id of the player cell <paramref name="column"/> names; "" for none or past the end.</summary>
	public string SteamIdAt( int column ) => SteamIds is not null && column >= 0 && column < SteamIds.Count ? SteamIds[column] ?? "" : "";

	/// <summary>The tone of cell <paramref name="column"/>; "" for none or past the end.</summary>
	public string ToneAt( int column ) => Tones is not null && column >= 0 && column < Tones.Count ? Tones[column] ?? "" : "";

	/// <summary>The hover words of cell <paramref name="column"/>; "" for none or past the end.</summary>
	public string TipAt( int column ) => Tips is not null && column >= 0 && column < Tips.Count ? Tips[column] ?? "" : "";
}

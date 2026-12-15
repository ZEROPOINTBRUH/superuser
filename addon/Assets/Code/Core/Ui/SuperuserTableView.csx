/// <summary>
/// Which rows a table shows and in what order, engine-free: the rows whose cells contain the search text (ignoring
/// case; "" matches all), sorted by one column (stable: ties keep the owner's order), at most
/// <see cref="SuperuserUiLimits.MostTableRows"/>. Run on a change of rows, search or sort, never per frame.
/// </summary>
public static class SuperuserTableView
{
	/// <summary>
	/// The positions in <paramref name="rows"/> to show, in order. <paramref name="query"/> is lower case and trimmed;
	/// <paramref name="sortColumn"/> below 0 keeps the owner's order.
	/// </summary>
	public static List<int> Arrange( List<SuperuserTableRow> rows, string query, int sortColumn, bool descending )
	{
		var matching = new List<int>();
		if ( rows is null ) return matching;
		var count = Math.Min( rows.Count, SuperuserUiLimits.MostTableRows );
		for ( int i = 0; i < count; i++ )
		{
			if ( rows[i] is not null && Matches( rows[i], query ?? "" ) ) matching.Add( i );
		}
		if ( sortColumn < 0 ) return matching;

		var keys = new List<string>( matching.Count );
		for ( int i = 0; i < matching.Count; i++ ) keys.Add( rows[matching[i]].SortKeyAt( sortColumn ) );
		var order = SuperuserTableSort.Order( keys, descending );
		var arranged = new List<int>( order.Count );
		for ( int i = 0; i < order.Count; i++ ) arranged.Add( matching[order[i]] );
		return arranged;
	}

	/// <summary>Whether any cell of <paramref name="row"/> contains <paramref name="query"/> (lower case), "" always.</summary>
	public static bool Matches( SuperuserTableRow row, string query )
	{
		if ( query == "" ) return true;
		if ( row.Cells is null ) return false;
		var cells = Math.Min( row.Cells.Count, SuperuserUiLimits.MostColumns );
		for ( int c = 0; c < cells; c++ )
		{
			var text = row.Cells[c];
			if ( text is not null && text.IndexOf( query, System.StringComparison.OrdinalIgnoreCase ) >= 0 ) return true;
		}
		return false;
	}

	/// <summary>How many pages of <paramref name="pageSize"/> rows <paramref name="count"/> rows make (at least 1).</summary>
	public static int PageCount( int count, int pageSize ) => pageSize <= 0 ? 1 : Math.Max( 1, (count + pageSize - 1) / pageSize );

	/// <summary>Whether two rows' cells read the same (both cut at <see cref="SuperuserUiLimits.MostColumns"/>).</summary>
	public static bool SameCells( List<string> a, List<string> b ) => SameExcept( a, b, null );

	/// <summary>
	/// As <see cref="SameCells"/>, ignoring the columns marked true in <paramref name="skip"/> (null skips none); a
	/// different count of cells always differs.
	/// </summary>
	public static bool SameExcept( List<string> a, List<string> b, List<bool> skip )
	{
		var countA = a is null ? 0 : Math.Min( a.Count, SuperuserUiLimits.MostColumns );
		var countB = b is null ? 0 : Math.Min( b.Count, SuperuserUiLimits.MostColumns );
		if ( countA != countB ) return false;
		for ( int i = 0; i < countA; i++ )
		{
			if ( skip is not null && i < skip.Count && skip[i] ) continue;
			if ( (a[i] ?? "") != (b[i] ?? "") ) return false;
		}
		return true;
	}
}

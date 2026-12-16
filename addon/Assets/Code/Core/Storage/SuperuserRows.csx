/// <summary>
/// A table of typed cells. No JSON: columns are named, a row is cells separated by one character that cannot appear
/// in a cell, and numbers and yes/no values are checked when the row is written. Engine-free.
/// </summary>
public static class SuperuserRows
{
	public const char Split = '\u001e';

	public static string Schema( List<string> columns, List<string> kinds )
	{
		if ( columns is null || kinds is null || columns.Count == 0 || columns.Count != kinds.Count )
			throw new Exception( "A table needs one kind for every column." );
		var names = new StringBuilder();
		var types = new StringBuilder();
		for ( var i = 0; i < columns.Count; i++ )
		{
			var name = columns[i] ?? "";
			var kind = kinds[i] ?? "";
			if ( !SuperuserKey.IsValid( name ) ) throw new Exception( "A column name must be a lowercase key." );
			if ( kind != "text" && kind != "int" && kind != "bool" ) throw new Exception( "A column is text, int, or bool." );
			if ( i > 0 )
			{
				names.Append( Split );
				types.Append( Split );
			}
			names.Append( name );
			types.Append( kind );
		}
		return names.ToString() + "\n" + types.ToString();
	}

	public static void Columns( string schema, List<string> columns, List<string> kinds )
	{
		columns.Clear();
		kinds.Clear();
		var breakAt = (schema ?? "").IndexOf( '\n' );
		if ( breakAt <= 0 ) throw new Exception( "This table has no columns." );
		SplitInto( schema.Substring( 0, breakAt ), columns );
		SplitInto( schema.Substring( breakAt + 1 ), kinds );
		if ( columns.Count == 0 || columns.Count != kinds.Count ) throw new Exception( "This table's columns are damaged." );
	}

	public static string Row( List<string> columns, List<string> kinds, List<string> cells )
	{
		if ( columns is null || kinds is null || cells is null || cells.Count != columns.Count )
			throw new Exception( "A row needs one cell for every column." );
		var body = new StringBuilder();
		for ( var i = 0; i < cells.Count; i++ )
		{
			var cell = cells[i] ?? "";
			var problem = Check( kinds[i], cell );
			if ( problem is not null ) throw new Exception( columns[i] + ": " + problem );
			if ( i > 0 ) body.Append( Split );
			body.Append( cell );
		}
		return body.ToString();
	}

	public static List<string> Cells( string row, int count )
	{
		var cells = new List<string>();
		SplitInto( row ?? "", cells );
		if ( cells.Count != count ) throw new Exception( "This row does not match the table." );
		return cells;
	}

	public static string Check( string kind, string cell )
	{
		if ( (cell ?? "").IndexOf( Split ) >= 0 ) return "a cell cannot contain the column break.";
		if ( kind == "text" ) return null;
		if ( kind == "bool" ) return cell == "true" || cell == "false" ? null : "expected true or false.";
		if ( kind != "int" ) return "unknown column kind.";
		if ( string.IsNullOrEmpty( cell ) ) return "expected a whole number.";
		var start = cell[0] == '-' ? 1 : 0;
		if ( start == cell.Length ) return "expected a whole number.";
		for ( var i = start; i < cell.Length; i++ )
			if ( cell[i] < '0' || cell[i] > '9' ) return "expected a whole number.";
		return null;
	}

	static void SplitInto( string text, List<string> into )
	{
		var start = 0;
		for ( var i = 0; i <= text.Length; i++ )
		{
			if ( i != text.Length && text[i] != Split ) continue;
			into.Add( text.Substring( start, i - start ) );
			start = i + 1;
		}
	}
}

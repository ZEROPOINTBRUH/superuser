/// <summary>Typed table rows round-trip without JSON, and a bad number is refused.</summary>
public static class SuperuserTableTests
{
	public static List<string> Run()
	{
		var failures = new List<string>();
		var columns = new List<string> { "steam", "name", "points" };
		var kinds = new List<string> { "text", "text", "int" };
		var schema = SuperuserRows.Schema( columns, kinds );
		var backColumns = new List<string>();
		var backKinds = new List<string>();
		SuperuserRows.Columns( schema, backColumns, backKinds );
		if ( backColumns.Count != 3 || backColumns[2] != "points" || backKinds[2] != "int" ) failures.Add( "schema" );
		var cells = new List<string> { "76561198000000001", "Ada", "3" };
		var row = SuperuserRows.Row( columns, kinds, cells );
		var read = SuperuserRows.Cells( row, 3 );
		if ( read[0] != cells[0] || read[1] != "Ada" || read[2] != "3" ) failures.Add( "row" );
		if ( row.IndexOf( '{' ) >= 0 || schema.IndexOf( '{' ) >= 0 ) failures.Add( "json slipped in" );
		try
		{
			SuperuserRows.Row( columns, kinds, new List<string> { "1", "Ada", "nope" } );
			failures.Add( "bad number was accepted" );
		}
		catch ( Exception )
		{
		}
		return failures;
	}
}

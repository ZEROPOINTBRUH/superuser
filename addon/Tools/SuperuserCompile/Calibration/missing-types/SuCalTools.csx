/// <summary>#101 (94a7b46): a type the installed Sandbox doesn't have, named in an `is` test; Breen resolves the types of
/// `is`/`as`/casts/typed declarations when the line runs, so this published clean and threw "Type 'UnbreakableTool' is
/// unavailable" there.</summary>
public static class SuCalTools
{
	public static bool Guards( ToolMode tool, object other )
	{
		var removed = tool is UnbreakableTool; // expect SCR_TYPE
		var cast = other as UnbreakableTool; // expect SCR_TYPE
		var known = tool is RemoverTool;
		return removed || known || cast is not null;
	}
}

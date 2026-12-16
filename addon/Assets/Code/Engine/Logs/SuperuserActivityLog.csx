/// <summary>Recent non-audit lines (connections, chat, spawns, kills, tools) kept in memory for the Logs tabs.</summary>
public static class SuperuserActivityLog
{
	const int Most = 200;
	static readonly Dictionary<string, List<string>> _lines = new Dictionary<string, List<string>>();

	public static void Write( string kind, string text )
	{
		if ( string.IsNullOrEmpty( kind ) || string.IsNullOrEmpty( text ) ) return;
		if ( !_lines.ContainsKey( kind ) ) _lines[kind] = new List<string>();
		var list = _lines[kind];
		if ( list.Count >= Most ) list.RemoveAt( 0 );
		list.Add( text );
	}

	public static List<string> Lines( string kind )
	{
		if ( kind is null || !_lines.ContainsKey( kind ) ) return new List<string>();
		return _lines[kind].ToList();
	}
}

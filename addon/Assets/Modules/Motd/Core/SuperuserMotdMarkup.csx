/// <summary>
/// A block's text as rich text for a label: **bold**, *italic* and [#ff6040]colour[/] become spans, the placeholders
/// {player} and {players} are filled in, and everything else is escaped (no markup of the writer's own gets through).
/// A marker left open runs to the end. Engine-free.
/// </summary>
public static class SuperuserMotdMarkup
{
	const int MostColours = 16;

	public static string Rich( string text, string player, string players )
	{
		var source = Fill( text ?? "", player, players );
		var output = new StringBuilder();
		var run = new StringBuilder();
		var bold = false;
		var italic = false;
		var colours = new List<string>();
		var i = 0;
		while ( i < source.Length && i < SuperuserMotdBlock.MostText * 4 )
		{
			var c = source[i];
			var bracket = c == '[' ? Colour( source, i ) : "";
			var closes = c == '[' && i + 2 < source.Length && source[i + 1] == '/' && source[i + 2] == ']';
			if ( c == '*' || bracket != "" || closes )
			{
				Flush( output, run, bold, italic, colours );
				if ( c == '*' && i + 1 < source.Length && source[i + 1] == '*' )
				{
					bold = !bold;
					i += 2;
					continue;
				}

				if ( c == '*' ) italic = !italic;
				else if ( closes )
				{
					if ( colours.Count > 0 ) colours.RemoveAt( colours.Count - 1 );
					i += 3;
					continue;
				}
				else
				{
					if ( colours.Count < MostColours ) colours.Add( bracket );
					i += bracket.Length + 2;
					continue;
				}

				i++;
				continue;
			}

			run.Append( c );
			i++;
		}

		Flush( output, run, bold, italic, colours );
		return output.ToString();
	}

	/// <summary>The text with its placeholders filled in and its markers taken out (for a tooltip or a list).</summary>
	public static string Plain( string text, string player, string players )
	{
		return Fill( text ?? "", player, players ).Replace( "**", "" ).Replace( "[/]", "" );
	}

	/// <summary>Fills {player}, {name}, {players}, {hostname} and {map}. The same tokens work in the visual message, a page address and HTML.</summary>
	public static string Tokens( string text, string player, string players, string hostname, string map )
	{
		return (text ?? "").Replace( "{player}", player ?? "" ).Replace( "{name}", player ?? "" ).Replace( "{players}", players ?? "" )
			.Replace( "{hostname}", hostname ?? "" ).Replace( "{map}", map ?? "" );
	}

	static string Fill( string text, string player, string players ) => Tokens( text, player, players, "", "" );

	// The colour of a [#rrggbb] at <paramref name="at"/>, or ""
	static string Colour( string text, int at )
	{
		var end = text.IndexOf( ']', at );
		if ( end < 0 || end - at - 1 > 9 ) return "";
		var inside = text.Substring( at + 1, end - at - 1 );
		return SuperuserMotdDocument.IsColour( inside ) ? inside : "";
	}

	static void Flush( StringBuilder output, StringBuilder run, bool bold, bool italic, List<string> colours )
	{
		if ( run.Length == 0 ) return;
		var text = Escape( run.ToString() );
		run.Clear();
		var style = "";
		if ( colours.Count > 0 ) style += "color: " + colours[colours.Count - 1] + "; ";
		if ( bold ) style += "font-weight: bold; ";
		if ( italic ) style += "font-style: italic; ";
		if ( style == "" ) output.Append( text );
		else output.Append( "<span style=\"" ).Append( style.Trim() ).Append( "\">" ).Append( text ).Append( "</span>" );
	}

	static string Escape( string text ) =>
		text.Replace( "&", "&amp;" ).Replace( "<", "&lt;" ).Replace( ">", "&gt;" ).Replace( "\"", "&quot;" ).Replace( "'", "&#39;" );
}

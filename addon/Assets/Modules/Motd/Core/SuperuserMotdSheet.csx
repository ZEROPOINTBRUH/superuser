/// <summary>
/// The message of the day's look as one SCSS stylesheet: first what the editor's controls set (the window, the title
/// bar, each block as .motd-b1, .motd-b2, …), then the admin's own SCSS (<see cref="SuperuserMotdDocument.Css"/>),
/// which comes last and so can change any of it. Every value written here was checked (colours, fonts, numbers), so
/// nothing but the admin's own SCSS is free text. Engine-free.
/// </summary>
public static class SuperuserMotdSheet
{
	/// <summary>The class names a custom stylesheet can use, for the editor's hint.</summary>
	public const string Classes = ".motd-window .motd-bar .motd-title .motd-body .motd-block .motd-heading .motd-text .motd-list .motd-image "
		+ ".motd-divider .motd-spacer .motd-b1 (block 1, …) .motd-line .motd-mark .motd-words .motd-picture .motd-footer .motd-close .motd-close-text .waiting";

	public static string Family( string font ) => font == "mono" ? "Roboto Mono" : font == "gothic" ? "Gothic A1" : "Poppins";

	/// <summary>The whole stylesheet: what the controls set, then the custom SCSS.</summary>
	public static string Make( SuperuserMotdDocument document )
	{
		var css = Generated( document );
		return document.Css.Trim() == "" ? css : css + "\n/* Custom */\n" + document.Css;
	}

	/// <summary>What the editor's controls set, as SCSS.</summary>
	public static string Generated( SuperuserMotdDocument document )
	{
		var text = new StringBuilder();
		text.Append( ".motd-window {\n\tflex-direction: column;\n\toverflow: hidden;\n\tbackground-color: " ).Append( document.Panel )
			.Append( ";\n\tcolor: " ).Append( document.Text ).Append( ";\n\tfont-family: " ).Append( Family( document.Font ) ).Append( ";\n}\n" );
		text.Append( ".motd-bar {\n\tflex-shrink: 0;\n\talign-items: center;\n}\n" );
		text.Append( ".motd-body {\n\tflex-direction: column;\n\tflex-grow: 1;\n\toverflow-y: scroll;\n}\n" );
		text.Append( ".motd-block {\n\tflex-direction: column;\n\tflex-shrink: 0;\n}\n" );
		text.Append( ".motd-line {\n\tflex-direction: row;\n}\n" );
		text.Append( ".motd-mark {\n\tflex-shrink: 0;\n}\n" );
		text.Append( ".motd-words {\n\tflex-grow: 1;\n}\n" );
		text.Append( ".motd-picture {\n\twidth: 100%;\n\theight: 100%;\n\tbackground-size: contain;\n\tbackground-repeat: no-repeat;\n}\n" );
		text.Append( ".motd-empty {\n\talign-items: center;\n\tjustify-content: center;\n\tbackground-color: rgba( 255, 255, 255, 0.06 );\n}\n" );
		text.Append( ".motd-hint {\n\topacity: 0.5;\n}\n" );
		text.Append( ".motd-footer {\n\tflex-shrink: 0;\n\tpadding-left: 20px;\n\tpadding-right: 20px;\n}\n" );
		text.Append( ".motd-close {\n\tcursor: pointer;\n\n\t&.waiting {\n\t\topacity: 0.5;\n\t\tcursor: default;\n\t}\n}\n" );
		// The words let the mouse through to the button, so the button's hand cursor shows over them too
		text.Append( ".motd-close-text {\n\tfont-weight: 700;\n\tpointer-events: none;\n}\n" );
		SuperuserMotdLooks.Sass( text, document );
		for ( var i = 0; i < document.Blocks.Count && i < SuperuserMotdDocument.MostBlocks; i++ ) Block( text, document.Blocks[i], i + 1 );
		return text.ToString();
	}

	static void Block( StringBuilder text, SuperuserMotdBlock block, int number )
	{
		text.Append( ".motd-b" ).Append( number.ToString() ).Append( " {\n" );
		if ( block.HasText )
		{
			text.Append( "\tfont-size: " ).Append( block.Size.ToString() ).Append( "px;\n" );
			text.Append( "\tfont-weight: " ).Append( block.Bold ? "700" : "400" ).Append( ";\n" );
			text.Append( "\tfont-style: " ).Append( block.Italic ? "italic" : "normal" ).Append( ";\n" );
			text.Append( "\ttext-align: " ).Append( block.Align ).Append( ";\n" );
			if ( block.Font != "" ) text.Append( "\tfont-family: " ).Append( Family( block.Font ) ).Append( ";\n" );
			if ( block.Color != "" ) text.Append( "\tcolor: " ).Append( block.Color ).Append( ";\n" );
			if ( block.Kind == SuperuserMotdBlock.List ) text.Append( "\n\t.motd-mark {\n\t\twidth: " ).Append( ((int)(block.Size * 1.6)).ToString() ).Append( "px;\n\t}\n" );
			text.Append( "\n\t.motd-words {\n\t\ttext-align: " ).Append( block.Align ).Append( ";\n\t}\n" );
		}
		else if ( block.Kind == SuperuserMotdBlock.Image || block.Kind == SuperuserMotdBlock.Spacer )
			text.Append( "\theight: " ).Append( block.Height.ToString() ).Append( "px;\n" );

		if ( block.Kind == SuperuserMotdBlock.Image )
			text.Append( "\n\t.motd-picture {\n\t\tbackground-position: " ).Append( block.Align == "center" ? "center" : block.Align ).Append( ";\n\t}\n" );
		text.Append( "}\n" );
	}

	/// <summary>What is wrong with custom Sass that the style parser would quietly drop (with its line), or null.</summary>
	public static string Problem( string css )
	{
		if ( css is null || css.Trim() == "" ) return null;
		if ( css.Length > SuperuserMotdDocument.MostCss ) return $"At most {SuperuserMotdDocument.MostCss} characters.";
		if ( css.Contains( "@import" ) ) return "@import can't load files here: write the rules out.";
		var braces = 0;
		var round = 0;
		var line = 1;
		var openedAt = 0;
		var quote = ' ';
		for ( var i = 0; i < css.Length && i < SuperuserMotdDocument.MostCss; i++ )
		{
			var c = css[i];
			if ( c == '\n' ) line++;
			if ( quote != ' ' )
			{
				if ( c == quote ) quote = ' ';
				else if ( c == '\n' ) return $"Line {line - 1}: a quote isn't closed.";
				continue;
			}

			if ( c == '/' && i + 1 < css.Length && css[i + 1] == '*' )
			{
				var end = css.IndexOf( "*/", i + 2 );
				if ( end < 0 ) return $"Line {line}: a /* comment isn't closed.";
				for ( var j = i; j < end; j++ ) if ( css[j] == '\n' ) line++;
				i = end + 1;
				continue;
			}

			if ( c == '"' || c == '\'' ) quote = c;
			else if ( c == '{' )
			{
				if ( braces == 0 ) openedAt = line;
				braces++;
			}
			else if ( c == '}' && --braces < 0 ) return $"Line {line}: a }} with no {{ before it.";
			else if ( c == '(' ) round++;
			else if ( c == ')' && --round < 0 ) return $"Line {line}: a ) with no ( before it.";
		}

		if ( quote != ' ' ) return $"Line {line}: a quote isn't closed.";
		if ( braces > 0 ) return $"Line {openedAt}: a {{ isn't closed.";
		if ( round > 0 ) return "A ( isn't closed.";
		return null;
	}
}

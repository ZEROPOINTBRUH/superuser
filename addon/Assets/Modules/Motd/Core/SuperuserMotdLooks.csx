/// <summary>
/// Every adjustable part of the message of the day's look, in the editor's order (<see cref="SuperuserMotdLook"/>):
/// the window's corners, border and shadow; the title bar's background, height, line and title text; the body's
/// background and spacing; dividers; bullets; the footer and its close button. A message keeps only what was changed
/// (<see cref="SuperuserMotdDocument.Look"/>); <see cref="Sass"/> writes all of them. Engine-free.
/// </summary>
public static class SuperuserMotdLooks
{
	const string N = SuperuserMotdLook.Number;
	const string C = SuperuserMotdLook.Colour;
	const string W = SuperuserMotdLook.Choice;

	/// <summary>The whole table, made fresh (it is small).</summary>
	public static List<SuperuserMotdLook> All()
	{
		var all = new List<SuperuserMotdLook>();
		Window( all );
		Bar( all );
		Body( all );
		Footer( all );
		return all;
	}

	static SuperuserMotdLook Add( List<SuperuserMotdLook> all, string key, string group, string title, string kind, string selector, string property, string value )
	{
		var look = new SuperuserMotdLook( key, group, title, kind, selector, property, value );
		all.Add( look );
		return look;
	}

	static void Window( List<SuperuserMotdLook> all )
	{
		Add( all, "window.radius", "Window", "Corners", N, ".motd-window", "border-radius", "0" ).Range( 0, 60, "px" );
		Add( all, "window.border", "Window", "Border", N, ".motd-window", "border-width", "0" ).Range( 0, 12, "px" );
		Add( all, "window.bordercolour", "Window", "Border colour", C, ".motd-window", "border-color", "#ffffff33" );
		Add( all, "window.shadow", "Window", "Shadow", W, ".motd-window", "box-shadow", "soft" ).Words( "none,soft,strong" );
	}

	static void Bar( List<SuperuserMotdLook> all )
	{
		Add( all, "bar.show", "Title bar", "Show", W, ".motd-bar", "display", "shown" ).Words( "shown,hidden" );
		Add( all, "bar.background", "Title bar", "Background", C, ".motd-bar", "background-color", "#00000000" );
		Add( all, "bar.height", "Title bar", "Height", N, ".motd-bar", "height", "48" ).Range( 20, 200, "px" );
		Add( all, "bar.padding", "Title bar", "Side space", N, ".motd-bar", "padding-left,padding-right", "20" ).Range( 0, 120, "px" );
		Add( all, "bar.line", "Title bar", "Line", N, ".motd-bar", "border-bottom-width", "2" ).Range( 0, 12, "px" );
		Add( all, "bar.linecolour", "Title bar", "Line colour", C, ".motd-bar", "border-bottom-color", "accent" );
		Add( all, "title.size", "Title bar", "Title size", N, ".motd-title", "font-size", "18" ).Range( 8, 96, "px" );
		Add( all, "title.colour", "Title bar", "Title colour", C, ".motd-title", "color", "" );
		Add( all, "title.weight", "Title bar", "Title weight", W, ".motd-title", "font-weight", "bold" ).Words( "normal,bold" );
		Add( all, "title.align", "Title bar", "Title place", W, ".motd-bar", "justify-content", "left" ).Words( "left,center,right" );
	}

	static void Body( List<SuperuserMotdLook> all )
	{
		Add( all, "body.background", "Body", "Background", C, ".motd-body", "background-color", "#00000000" );
		Add( all, "body.padding", "Body", "Padding", N, ".motd-body", "padding", "20" ).Range( 0, 120, "px" );
		Add( all, "body.gap", "Body", "Space between blocks", N, ".motd-body", "gap", "10" ).Range( 0, 120, "px" );
		Add( all, "divider.thickness", "Body", "Divider thickness", N, ".motd-divider", "height", "1" ).Range( 1, 16, "px" );
		Add( all, "divider.colour", "Body", "Divider colour", C, ".motd-divider", "background-color", "accent" );
		Add( all, "divider.opacity", "Body", "Divider strength", N, ".motd-divider", "opacity", "45" ).Range( 0, 100, "%" );
		Add( all, "divider.space", "Body", "Divider space", N, ".motd-divider", "margin-top,margin-bottom", "4" ).Range( 0, 80, "px" );
		Add( all, "list.marker", "Body", "Bullet colour", C, ".motd-mark", "color", "accent" );
	}

	static void Footer( List<SuperuserMotdLook> all )
	{
		Add( all, "footer.background", "Close button", "Footer background", C, ".motd-footer", "background-color", "#00000000" );
		Add( all, "footer.padding", "Close button", "Footer height", N, ".motd-footer", "padding-top,padding-bottom", "12" ).Range( 0, 80, "px" );
		Add( all, "footer.align", "Close button", "Button place", W, ".motd-footer", "justify-content", "right" ).Words( "left,center,right" );
		Add( all, "close.background", "Close button", "Button colour", C, ".motd-close", "background-color", "accent" );
		Add( all, "close.text", "Close button", "Text colour", C, ".motd-close-text", "color", "#ffffff" );
		Add( all, "close.size", "Close button", "Text size", N, ".motd-close-text", "font-size", "14" ).Range( 8, 48, "px" );
		Add( all, "close.radius", "Close button", "Corners", N, ".motd-close", "border-radius", "0" ).Range( 0, 60, "px" );
		Add( all, "close.width", "Close button", "Width", N, ".motd-close", "padding-left,padding-right", "22" ).Range( 2, 160, "px" );
		Add( all, "close.height", "Close button", "Height", N, ".motd-close", "padding-top,padding-bottom", "8" ).Range( 2, 60, "px" );
	}

	public static SuperuserMotdLook Find( string key )
	{
		var all = All();
		for ( var i = 0; i < all.Count; i++ )
			if ( all[i].Key == key ) return all[i];
		return null;
	}

	/// <summary>Every look as Sass, each with the message's value or its default.</summary>
	public static void Sass( StringBuilder text, SuperuserMotdDocument document )
	{
		var all = All();
		for ( var i = 0; i < all.Count; i++ )
		{
			var look = all[i];
			var value = Css( look, document.LookOf( look.Key ), document );
			if ( value == "" ) continue;
			text.Append( look.Selector ).Append( " {\n" );
			var properties = look.Property.Split( ',' );
			for ( var p = 0; p < properties.Length; p++ ) text.Append( "\t" ).Append( properties[p] ).Append( ": " ).Append( value ).Append( ";\n" );
			text.Append( "}\n" );
		}
	}

	// A value as the property takes it; "" writes nothing (the colour it inherits)
	static string Css( SuperuserMotdLook look, string value, SuperuserMotdDocument document )
	{
		if ( value == "" ) value = look.Default;
		if ( look.Kind == SuperuserMotdLook.Colour ) return value == "accent" ? document.Accent : value;
		if ( look.Kind == SuperuserMotdLook.Number ) return look.Unit == "%" ? Fraction( int.Parse( value ) ) : value + look.Unit;
		if ( value == "left" ) return "flex-start";
		if ( value == "right" ) return "flex-end";
		if ( value == "shown" ) return "flex";
		if ( value == "hidden" ) return "none";
		if ( value == "soft" ) return "0px 12px 40px rgba( 0, 0, 0, 0.6 )";
		if ( value == "strong" ) return "0px 20px 70px rgba( 0, 0, 0, 0.95 )";
		if ( value == "bold" ) return "700";
		if ( value == "normal" ) return "400";
		return value;
	}

	// 45 as 0.45 (the same on every machine, whatever its language)
	static string Fraction( int percent ) => (percent / 100).ToString() + "." + (percent % 100).ToString( "00" );
}

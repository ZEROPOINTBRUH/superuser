/// <summary>
/// One block of the message of the day, top to bottom: a heading, text, a list (one item a line, bullets or numbers),
/// an image from a web address, a divider or empty space. Text takes **bold**, *italic*, [#ff6040]colour[/] and the
/// placeholders {player} and {players} (<see cref="SuperuserMotdMarkup"/>). Plain data; engine-free.
/// </summary>
public sealed class SuperuserMotdBlock
{
	public const string Heading = "heading";
	public const string Text = "text";
	public const string List = "list";
	public const string Image = "image";
	public const string Divider = "divider";
	public const string Spacer = "spacer";
	public const string Kinds = "heading,text,list,image,divider,spacer";
	public const int MostText = 2000;
	public const int MostUrl = 512;
	public const int LeastSize = 10;
	public const int MostSize = 72;
	public const int LeastHeight = 4;
	public const int MostHeight = 600;
	public const int MostName = 32;

	public string Kind { get; set; } = Text;
	public string Body { get; set; } = "";
	public int Size { get; set; } = 16;
	/// <summary>"#rrggbb" or "#rrggbbaa"; "" uses the window's text colour.</summary>
	public string Color { get; set; } = "";
	/// <summary>left, center or right.</summary>
	public string Align { get; set; } = "left";
	public bool Bold { get; set; }
	public bool Italic { get; set; }
	/// <summary>sans, gothic or mono; "" uses the window's.</summary>
	public string Font { get; set; } = "";
	public bool Numbered { get; set; }
	/// <summary>An image's web address (http or https).</summary>
	public string Url { get; set; } = "";
	/// <summary>An image's or a space's height (UI units).</summary>
	public int Height { get; set; } = 24;
	/// <summary>A class of the admin's own for their SCSS (letters, digits, - and _), "" for none.</summary>
	public string Name { get; set; } = "";

	public static SuperuserMotdBlock Make( string kind )
	{
		var block = new SuperuserMotdBlock();
		block.Kind = kind;
		if ( kind == Heading )
		{
			block.Body = "Welcome, {player}";
			block.Size = 28;
			block.Bold = true;
		}
		else if ( kind == Text ) block.Body = "Write something here. **Bold**, *italic* and [#ff6040]colour[/] work.";
		else if ( kind == List ) block.Body = "Be kind to other players\nNo cheating or exploits\nListen to staff";
		else if ( kind == Image ) block.Height = 160;
		else if ( kind == Spacer ) block.Height = 16;
		return block;
	}

	public SuperuserMotdBlock Copy()
	{
		var block = new SuperuserMotdBlock();
		block.Kind = Kind;
		block.Body = Body;
		block.Size = Size;
		block.Color = Color;
		block.Align = Align;
		block.Bold = Bold;
		block.Italic = Italic;
		block.Font = Font;
		block.Numbered = Numbered;
		block.Url = Url;
		block.Height = Height;
		block.Name = Name;
		return block;
	}

	/// <summary>Whether it shows text (heading, text, list): those are edited in place.</summary>
	public bool HasText => Kind == Heading || Kind == Text || Kind == List;

	/// <summary>Why it can't be kept, or null.</summary>
	public string Problem()
	{
		if ( !Kinds.Split( ',' ).Contains( Kind ) ) return $"'{Kind}' isn't a kind of block.";
		if ( Body.Length > MostText ) return $"A block's text is at most {MostText} characters.";
		if ( Size < LeastSize || Size > MostSize ) return $"Text size is {LeastSize} to {MostSize}.";
		if ( Height < LeastHeight || Height > MostHeight ) return $"A height is {LeastHeight} to {MostHeight}.";
		if ( Color != "" && !SuperuserMotdDocument.IsColour( Color ) ) return $"'{Color}' isn't a colour like #ff6040.";
		if ( Align != "left" && Align != "center" && Align != "right" ) return "Align is left, center or right.";
		if ( Font != "" && Font != "sans" && Font != "gothic" && Font != "mono" ) return "Font is sans, gothic or mono.";
		if ( Url.Length > MostUrl ) return $"An image address is at most {MostUrl} characters.";
		if ( Url != "" && !Url.StartsWith( "https://" ) && !Url.StartsWith( "http://" ) ) return "An image address starts with https://.";
		if ( !IsName( Name ) ) return $"A class is up to {MostName} letters, digits, - or _, starting with a letter.";
		return null;
	}

	public static bool IsName( string name )
	{
		if ( name == "" ) return true;
		if ( name.Length > MostName || !char.IsAsciiLetter( name[0] ) ) return false;
		for ( var i = 0; i < name.Length; i++ )
			if ( !char.IsAsciiLetterOrDigit( name[i] ) && name[i] != '-' && name[i] != '_' ) return false;
		return true;
	}
}

/// <summary>
/// The message of the day: its window (title, size, colours, font, close button, how long before it can close) and
/// its blocks, top to bottom. Saved as {"schema":1,"title","width","height","background","panel","text","accent",
/// "font","close","wait","css","blocks":[…]}; every value is checked on read. Engine-free.
/// </summary>
public sealed class SuperuserMotdDocument
{
	public const int Schema = 1;
	public const int MostBlocks = 48;
	public const int MostTitle = 80;
	public const int MostClose = 24;
	public const int LeastWidth = 320;
	public const int MostWidth = 1600;
	public const int LeastHeight = 200;
	public const int MostHeight = 1000;
	public const int MostWait = 60;
	public const int MostSize = 131072;
	public const int MostCss = 16384;

	public string Title { get; set; } = "Welcome";
	public int Width { get; set; } = 640;
	public int Height { get; set; } = 520;
	/// <summary>The dimmed screen behind the window.</summary>
	public string Background { get; set; } = "#000000aa";
	/// <summary>The window itself.</summary>
	public string Panel { get; set; } = "#16171be6";
	public string Text { get; set; } = "#ececee";
	/// <summary>The title bar's line and the close button.</summary>
	public string Accent { get; set; } = "#4c8dff";
	public string Font { get; set; } = "sans";
	public string Close { get; set; } = "Close";
	/// <summary>Seconds before the close button works.</summary>
	public int Wait { get; set; }
	/// <summary>The admin's own SCSS, after what the controls set (<see cref="SuperuserMotdSheet"/>).</summary>
	public string Css { get; set; } = "";
	/// <summary>The looks changed from their defaults (<see cref="SuperuserMotdLooks"/>): key to value.</summary>
	public Dictionary<string, string> Look { get; set; } = new Dictionary<string, string>();
	public List<SuperuserMotdBlock> Blocks { get; set; } = new List<SuperuserMotdBlock>();

	/// <summary>The message a new server starts with: a heading, a line and the rules.</summary>
	public static SuperuserMotdDocument Starter()
	{
		var document = new SuperuserMotdDocument();
		document.Blocks.Add( SuperuserMotdBlock.Make( SuperuserMotdBlock.Heading ) );
		var text = SuperuserMotdBlock.Make( SuperuserMotdBlock.Text );
		text.Body = "Players online right now: {players}. Have fun!";
		document.Blocks.Add( text );
		document.Blocks.Add( SuperuserMotdBlock.Make( SuperuserMotdBlock.Divider ) );
		var rules = SuperuserMotdBlock.Make( SuperuserMotdBlock.Heading );
		rules.Body = "Rules";
		rules.Size = 18;
		document.Blocks.Add( rules );
		var list = SuperuserMotdBlock.Make( SuperuserMotdBlock.List );
		list.Numbered = true;
		document.Blocks.Add( list );
		return document;
	}

	/// <summary>"#rgb", "#rrggbb" or "#rrggbbaa".</summary>
	public static bool IsColour( string text )
	{
		if ( text is null || (text.Length != 4 && text.Length != 7 && text.Length != 9) || text[0] != '#' ) return false;
		for ( var i = 1; i < text.Length; i++ )
			if ( "0123456789abcdefABCDEF".IndexOf( text[i] ) < 0 ) return false;
		return true;
	}

	/// <summary>Why it can't be kept, or null.</summary>
	public string Problem()
	{
		if ( Title.Length > MostTitle ) return $"The title is at most {MostTitle} characters.";
		if ( Close.Length > MostClose || Close.Trim() == "" ) return $"The close button needs 1 to {MostClose} characters.";
		if ( Width < LeastWidth || Width > MostWidth ) return $"The width is {LeastWidth} to {MostWidth}.";
		if ( Height < LeastHeight || Height > MostHeight ) return $"The height is {LeastHeight} to {MostHeight}.";
		if ( Wait < 0 || Wait > MostWait ) return $"The wait is 0 to {MostWait} seconds.";
		if ( !IsColour( Background ) || !IsColour( Panel ) || !IsColour( Text ) || !IsColour( Accent ) ) return "A window colour isn't like #16171b.";
		if ( Font != "sans" && Font != "gothic" && Font != "mono" ) return "Font is sans, gothic or mono.";
		if ( Css.Length > MostCss ) return $"The custom SCSS is at most {MostCss} characters.";
		if ( Blocks.Count > MostBlocks ) return $"At most {MostBlocks} blocks.";
		for ( var i = 0; i < Blocks.Count; i++ )
		{
			var problem = Blocks[i].Problem();
			if ( problem is not null ) return $"Block {i + 1}: {problem}";
		}

		return null;
	}

	/// <summary>A look's value, "" when it is the default.</summary>
	public string LookOf( string key ) => Look.ContainsKey( key ) ? Look[key] : "";

	/// <summary>Sets a look ("" or its default forgets it).</summary>
	public void SetLook( string key, string value )
	{
		var look = SuperuserMotdLooks.Find( key );
		if ( look is null || !look.Takes( value ) ) return;
		if ( value == "" || value == look.Default ) Look.Remove( key );
		else Look[key] = value;
	}

	public SuperuserMotdDocument Copy() => Read( Write() );

	public string Write()
	{
		var root = new JsonObject();
		root["schema"] = JsonValue.Create( Schema );
		root["title"] = JsonValue.Create( Title );
		root["width"] = JsonValue.Create( Width );
		root["height"] = JsonValue.Create( Height );
		root["background"] = JsonValue.Create( Background );
		root["panel"] = JsonValue.Create( Panel );
		root["text"] = JsonValue.Create( Text );
		root["accent"] = JsonValue.Create( Accent );
		root["font"] = JsonValue.Create( Font );
		root["close"] = JsonValue.Create( Close );
		root["wait"] = JsonValue.Create( Wait );
		root["css"] = JsonValue.Create( Css );
		var looks = new JsonObject();
		// In the table's order, so the same looks always write the same text
		var all = SuperuserMotdLooks.All();
		for ( var i = 0; i < all.Count; i++ )
			if ( Look.ContainsKey( all[i].Key ) ) looks[all[i].Key] = JsonValue.Create( Look[all[i].Key] );
		root["look"] = looks;
		var blocks = new JsonArray();
		for ( var i = 0; i < Blocks.Count && i < MostBlocks; i++ ) blocks.Add( WriteBlock( Blocks[i] ) );
		root["blocks"] = blocks;
		return root.ToJsonString();
	}

	static JsonObject WriteBlock( SuperuserMotdBlock block )
	{
		var json = new JsonObject();
		json["kind"] = JsonValue.Create( block.Kind );
		json["body"] = JsonValue.Create( block.Body );
		json["size"] = JsonValue.Create( block.Size );
		json["color"] = JsonValue.Create( block.Color );
		json["align"] = JsonValue.Create( block.Align );
		json["bold"] = JsonValue.Create( block.Bold ? 1 : 0 );
		json["italic"] = JsonValue.Create( block.Italic ? 1 : 0 );
		json["font"] = JsonValue.Create( block.Font );
		json["numbered"] = JsonValue.Create( block.Numbered ? 1 : 0 );
		json["url"] = JsonValue.Create( block.Url );
		json["height"] = JsonValue.Create( block.Height );
		json["class"] = JsonValue.Create( block.Name );
		return json;
	}

	/// <summary>The message from its saved text; throws on a wrong shape or a value out of bounds.</summary>
	public static SuperuserMotdDocument Read( string text )
	{
		if ( text is null || text.Length > MostSize ) throw new Exception( $"message of the day: at most {MostSize} characters." );
		var where = "message of the day";
		var root = SuperuserJson.Parse( text );
		// "look" came after the first messages were saved: one without it has every look at its default
		var hasLooks = root.ContainsKey( "look" );
		SuperuserJson.Fields( root, "schema,title,width,height,background,panel,text,accent,font,close,wait,css,blocks" + (hasLooks ? ",look" : ""), where );
		if ( SuperuserJson.Long( root, "schema", where ) != (long)Schema ) throw new Exception( $"{where}: unknown schema." );
		var document = new SuperuserMotdDocument();
		document.Title = SuperuserJson.Text( root, "title", MostTitle, where );
		document.Width = Whole( root, "width", where );
		document.Height = Whole( root, "height", where );
		document.Background = SuperuserJson.Text( root, "background", 9, where );
		document.Panel = SuperuserJson.Text( root, "panel", 9, where );
		document.Text = SuperuserJson.Text( root, "text", 9, where );
		document.Accent = SuperuserJson.Text( root, "accent", 9, where );
		document.Font = SuperuserJson.Text( root, "font", 8, where );
		document.Close = SuperuserJson.Text( root, "close", MostClose, where );
		document.Wait = Whole( root, "wait", where );
		document.Css = SuperuserJson.Text( root, "css", MostCss, where );
		if ( hasLooks ) ReadLooks( document, SuperuserJson.Object( root, "look", where ), where );
		var blocks = SuperuserJson.Array( root, "blocks", MostBlocks, where );
		for ( var i = 0; i < blocks.Count; i++ ) document.Blocks.Add( ReadBlock( SuperuserJson.Item( blocks, i, where ), where ) );
		var problem = document.Problem();
		if ( problem is not null ) throw new Exception( $"{where}: {problem}" );
		return document;
	}

	static void ReadLooks( SuperuserMotdDocument document, JsonObject looks, string where )
	{
		var all = SuperuserMotdLooks.All();
		var known = 0;
		for ( var i = 0; i < all.Count; i++ )
		{
			var look = all[i];
			if ( !looks.ContainsKey( look.Key ) ) continue;
			known++;
			var value = SuperuserJson.Text( looks, look.Key, 16, where );
			if ( !look.Takes( value ) ) throw new Exception( $"{where}: '{value}' doesn't fit {look.Key}." );
			if ( value != "" && value != look.Default ) document.Look[look.Key] = value;
		}

		if ( looks.Count > known ) throw new Exception( $"{where}: an unknown look." );
	}

	static SuperuserMotdBlock ReadBlock( JsonObject json, string where )
	{
		SuperuserJson.Fields( json, "kind,body,size,color,align,bold,italic,font,numbered,url,height,class", where );
		var block = new SuperuserMotdBlock();
		block.Kind = SuperuserJson.Text( json, "kind", 16, where );
		block.Body = SuperuserJson.Text( json, "body", SuperuserMotdBlock.MostText, where );
		block.Size = Whole( json, "size", where );
		block.Color = SuperuserJson.Text( json, "color", 9, where );
		block.Align = SuperuserJson.Text( json, "align", 8, where );
		block.Bold = Whole( json, "bold", where ) == 1;
		block.Italic = Whole( json, "italic", where ) == 1;
		block.Font = SuperuserJson.Text( json, "font", 8, where );
		block.Numbered = Whole( json, "numbered", where ) == 1;
		block.Url = SuperuserJson.Text( json, "url", SuperuserMotdBlock.MostUrl, where );
		block.Height = Whole( json, "height", where );
		block.Name = SuperuserJson.Text( json, "class", SuperuserMotdBlock.MostName, where );
		return block;
	}

	static int Whole( JsonObject json, string name, string where )
	{
		var value = SuperuserJson.Long( json, name, where );
		if ( value < -100000L || value > 100000L ) throw new Exception( $"{where}: '{name}' is out of range." );
		return (int)value;
	}
}

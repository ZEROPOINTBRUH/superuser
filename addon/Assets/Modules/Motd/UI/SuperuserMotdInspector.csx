/// <summary>
/// The MOTD editor's right-hand column: the picked block's look (kind, size, colour, alignment, bold, italic, font,
/// numbering, picture, height, and moving, copying or deleting it) and the window's (title, size, font, colours, close
/// button and its wait). Every change goes straight into the message being edited and calls <see cref="Edited"/>.
/// </summary>
public sealed class SuperuserMotdInspector : Sandbox.UI.Panel
{
	SuperuserMotdDocument _document;
	SuperuserMotdBlock _block;
	SuperuserPropertySection _blockSection;
	SuperuserPropertySection _windowSection;
	bool _filling;

	/// <summary>Something changed (its kind: "block", "window", "size" while dragging a slider).</summary>
	public System.Action<string> Edited { get; set; }

	/// <summary>A block action: up, down, copy or delete.</summary>
	public System.Action<string> Acted { get; set; }

	public SuperuserMotdInspector()
	{
		Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		Style.Set( "gap", "12px" );
	}

	/// <summary>Shows the window's look and, when one is picked, a block's.</summary>
	public void Show( SuperuserMotdDocument document, SuperuserMotdBlock block )
	{
		_document = document;
		_block = block;
		_filling = true;
		DeleteChildren( true );
		_blockSection = null;
		if ( block is not null )
		{
			_blockSection = AddChild( new SuperuserPropertySection( "Block", true ) );
			BlockRows( _blockSection, block );
		}

		_windowSection = AddChild( new SuperuserPropertySection( "Window", block is null ) );
		WindowRows( _windowSection, document );
		Looks( _windowSection, document );
		_filling = false;
	}

	void Tell( string what )
	{
		if ( _filling || Edited is null ) return;
		Edited.Invoke( what );
	}

	void BlockRows( SuperuserPropertySection section, SuperuserMotdBlock block )
	{
		var kinds = Dropdown( section, "Kind", "What the block is." );
		kinds.Add( "heading", "Heading" );
		kinds.Add( "text", "Text" );
		kinds.Add( "list", "List" );
		kinds.Add( "image", "Image" );
		kinds.Add( "divider", "Divider" );
		kinds.Add( "spacer", "Space" );
		kinds.Set( block.Kind, false );
		System.Action<string> kind = value => { block.Kind = value; Tell( "kind" ); };
		kinds.Changed = kind;
		if ( block.HasText ) TextRows( section, block );
		if ( block.Kind == SuperuserMotdBlock.Image ) ImageRows( section, block );
		if ( block.Kind == SuperuserMotdBlock.Image || block.Kind == SuperuserMotdBlock.Spacer )
		{
			System.Action<float> height = value => { block.Height = (int)value; Tell( "block" ); };
			Slider( section, "Height", "How tall it is.", SuperuserMotdBlock.LeastHeight, SuperuserMotdBlock.MostHeight, block.Height, height );
		}

		var name = Field( section, "Class", "A class of your own for the Sass (letters, digits, - and _): .rules in Sass styles this block.", block.Name, SuperuserMotdBlock.MostName );
		System.Action<string> named = value => { if ( SuperuserMotdBlock.IsName( value.Trim() ) ) { block.Name = value.Trim(); Tell( "block" ); } };
		name.Changed = named;
		Actions( section );
	}

	void TextRows( SuperuserPropertySection section, SuperuserMotdBlock block )
	{
		System.Action<float> size = value => { block.Size = (int)value; Tell( "block" ); };
		Slider( section, "Size", "The text's size.", SuperuserMotdBlock.LeastSize, SuperuserMotdBlock.MostSize, block.Size, size );
		var colour = Colour( section, "Colour", "Empty: the window's text colour.", block.Color, true );
		System.Action<string> tint = value => { block.Color = value; Tell( "block" ); };
		colour.Changed = tint;
		Align( section, block );
		System.Action<bool> bold = value => { block.Bold = value; Tell( "block" ); };
		Toggle( section, "Bold", "The whole block in bold (or **just some words**).", block.Bold, bold );
		System.Action<bool> italic = value => { block.Italic = value; Tell( "block" ); };
		Toggle( section, "Italic", "The whole block in italics (or *just some words*).", block.Italic, italic );
		var fonts = Dropdown( section, "Font", "Empty: the window's font." );
		fonts.Add( "", "Window's" );
		Fonts( fonts );
		fonts.Set( block.Font, false );
		System.Action<string> font = value => { block.Font = value; Tell( "block" ); };
		fonts.Changed = font;
		if ( block.Kind != SuperuserMotdBlock.List ) return;
		System.Action<bool> numbered = value => { block.Numbered = value; Tell( "block" ); };
		Toggle( section, "Numbered", "1. 2. 3. in place of bullets.", block.Numbered, numbered );
	}

	void ImageRows( SuperuserPropertySection section, SuperuserMotdBlock block )
	{
		var row = section.Add( new SuperuserPropertyRow( "Address", "text" ) );
		row.SetTip( "The picture's web address (https://…png or .jpg)." );
		var field = new SuperuserTextField();
		field.AddClass( "superuser-field" );
		field.MaxLength = SuperuserMotdBlock.MostUrl;
		field.Placeholder = "https://";
		field.Text = block.Url;
		field.Style.Width = Sandbox.UI.Length.Pixels( 180f );
		System.Func<string, bool> keys = button =>
		{
			if ( button != "enter" ) return false;
			block.Url = (field.Text ?? "").Trim();
			Tell( "block" );
			return true;
		};
		field.Keys = keys;
		row.AddControl( field );
		Align( section, block );
	}

	void Align( SuperuserPropertySection section, SuperuserMotdBlock block )
	{
		var row = section.Add( new SuperuserPropertyRow( "Align", "choice" ) );
		var align = new SuperuserSegmented();
		align.Add( "left", "Left", "", "Left" );
		align.Add( "center", "Centre", "", "Centre" );
		align.Add( "right", "Right", "", "Right" );
		align.Set( block.Align, false );
		System.Action<string> changed = value => { block.Align = value; Tell( "block" ); };
		align.Changed = changed;
		row.AddControl( align );
	}

	void Actions( SuperuserPropertySection section )
	{
		var row = section.Add( new SuperuserPropertyRow( "Block", "actions" ) );
		Act( row, "up", "Move up" );
		Act( row, "down", "Move down" );
		Act( row, "copy", "Duplicate" );
		Act( row, "delete", "Delete" );
	}

	void Act( SuperuserPropertyRow row, string action, string name )
	{
		var icon = action == "up" ? "chevron-up" : action == "down" ? "chevron-down" : action == "copy" ? "copy" : "delete";
		System.Action press = () => { if ( Acted is not null ) Acted.Invoke( action ); };
		row.AddControl( new SuperuserIconButton( icon, name, "", press ) );
	}

	void WindowRows( SuperuserPropertySection section, SuperuserMotdDocument document )
	{
		var title = Field( section, "Title", "The window's title. {player}, {players}, {hostname} and {map} work.", document.Title, SuperuserMotdDocument.MostTitle );
		System.Action<string> titled = value => { document.Title = value; Tell( "window" ); };
		title.Changed = titled;
		System.Action<float> width = value => { document.Width = (int)value; Tell( "size" ); };
		Slider( section, "Width", "The window's width.", SuperuserMotdDocument.LeastWidth, SuperuserMotdDocument.MostWidth, document.Width, width );
		System.Action<float> height = value => { document.Height = (int)value; Tell( "size" ); };
		Slider( section, "Height", "The window's height.", SuperuserMotdDocument.LeastHeight, SuperuserMotdDocument.MostHeight, document.Height, height );
		var fonts = Dropdown( section, "Font", "The font of every block that doesn't pick its own." );
		Fonts( fonts );
		fonts.Set( document.Font, false );
		System.Action<string> font = value => { document.Font = value; Tell( "window" ); };
		fonts.Changed = font;
		WindowColours( section, document );
		var close = Field( section, "Close button", "The close button's words.", document.Close, SuperuserMotdDocument.MostClose );
		System.Action<string> closed = value => { if ( value.Trim() != "" ) { document.Close = value; Tell( "window" ); } };
		close.Changed = closed;
		System.Action<float> wait = value => { document.Wait = (int)value; Tell( "window" ); };
		Slider( section, "Wait", "Seconds before players can close it (time to read the rules).", 0, SuperuserMotdDocument.MostWait, document.Wait, wait );
	}

	void WindowColours( SuperuserPropertySection section, SuperuserMotdDocument document )
	{
		var text = Colour( section, "Text colour", "Every block's text unless it has its own.", document.Text, false );
		System.Action<string> texted = value => { document.Text = value; Tell( "window" ); };
		text.Changed = texted;
		var panel = Colour( section, "Window colour", "Two more digits make it see-through: #16171be6.", document.Panel, false );
		System.Action<string> paneled = value => { document.Panel = value; Tell( "window" ); };
		panel.Changed = paneled;
		var accent = Colour( section, "Accent", "The title's line, dividers, bullets and the close button.", document.Accent, false );
		System.Action<string> accented = value => { document.Accent = value; Tell( "window" ); };
		accent.Changed = accented;
		var backdrop = Colour( section, "Backdrop", "The screen behind the window: #000000aa dims it, #00000000 leaves it clear.", document.Background, false );
		System.Action<string> backed = value => { document.Background = value; Tell( "window" ); };
		backdrop.Changed = backed;
	}

	// Every adjustable look: the window's go under the window's own rows, the rest in a section per part (folded)
	void Looks( SuperuserPropertySection windowSection, SuperuserMotdDocument document )
	{
		var all = SuperuserMotdLooks.All();
		var section = windowSection;
		var group = "Window";
		for ( var i = 0; i < all.Count; i++ )
		{
			var look = all[i];
			if ( look.Group != group )
			{
				group = look.Group;
				section = AddChild( new SuperuserPropertySection( group, false ) );
			}

			LookRow( section, document, look );
		}
	}

	void LookRow( SuperuserPropertySection section, SuperuserMotdDocument document, SuperuserMotdLook look )
	{
		var key = look.Key;
		var value = document.LookOf( key );
		if ( value == "" ) value = look.Default;
		if ( look.Kind == SuperuserMotdLook.Number )
		{
			System.Action<float> moved = number => { document.SetLook( key, ((int)number).ToString() ); Tell( "window" ); };
			var slider = Slider( section, look.Title, "", look.Least, look.Most, int.Parse( value ), moved );
			slider.Unit = look.Unit;
			return;
		}

		if ( look.Kind == SuperuserMotdLook.Colour )
		{
			var tip = look.Default == "accent" ? "Empty: the accent colour." : look.Default == "" ? "Empty: the window's text colour." : "";
			var colour = Colour( section, look.Title, tip, value == "accent" ? "" : value, true );
			System.Action<string> tinted = hex => { document.SetLook( key, hex ); Tell( "window" ); };
			colour.Changed = tinted;
			return;
		}

		var row = section.Add( new SuperuserPropertyRow( look.Title, "choice" ) );
		var choice = new SuperuserSegmented();
		var words = look.Choices.Split( ',' );
		for ( var w = 0; w < words.Length; w++ ) choice.Add( words[w], char.ToUpperInvariant( words[w][0] ) + words[w].Substring( 1 ), "", "" );
		choice.Set( value, false );
		System.Action<string> picked = word => { document.SetLook( key, word ); Tell( "window" ); };
		choice.Changed = picked;
		row.AddControl( choice );
	}

	static void Fonts( SuperuserDropdown fonts )
	{
		fonts.Add( "sans", "Sans" );
		fonts.Add( "gothic", "Gothic" );
		fonts.Add( "mono", "Mono" );
	}

	static SuperuserDropdown Dropdown( SuperuserPropertySection section, string title, string tip )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "choice" ) );
		row.SetTip( tip );
		return row.AddDropdown();
	}

	static SuperuserSlider Slider( SuperuserPropertySection section, string title, string tip, int least, int most, int value, System.Action<float> changed )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "number" ) );
		row.SetTip( tip );
		var slider = row.AddSlider();
		slider.Min = (float)least;
		slider.Max = (float)most;
		slider.Step = 1f;
		slider.Decimals = 0;
		slider.Set( (float)value, false );
		slider.Default = (float)value;
		slider.Changed = changed;
		return slider;
	}

	static void Toggle( SuperuserPropertySection section, string title, string tip, bool value, System.Action<bool> changed )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "bool" ) );
		row.SetTip( tip );
		var toggle = row.AddToggle();
		toggle.Set( value, false );
		toggle.Default = value;
		toggle.Changed = changed;
	}

	static SuperuserMotdColourField Colour( SuperuserPropertySection section, string title, string tip, string value, bool allowEmpty )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "colour" ) );
		row.SetTip( tip );
		var field = new SuperuserMotdColourField();
		field.AllowEmpty = allowEmpty;
		field.Set( value );
		row.AddControl( field );
		return field;
	}

	static SuperuserMotdTextRow Field( SuperuserPropertySection section, string title, string tip, string value, int most )
	{
		var row = section.Add( new SuperuserPropertyRow( title, "text" ) );
		row.SetTip( tip );
		var field = new SuperuserMotdTextRow( value, most );
		row.AddControl( field );
		return field;
	}
}

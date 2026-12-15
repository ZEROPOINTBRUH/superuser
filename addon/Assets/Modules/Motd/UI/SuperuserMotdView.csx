/// <summary>
/// The message of the day drawn as a window: the title bar, the blocks top to bottom (scrolling when taller than the
/// window) and the close button. The players' window and the editor's preview are this same panel, so the preview is
/// exactly what players see. Every look is one stylesheet made from the message (<see cref="SuperuserMotdSheet"/>:
/// what the editor's controls set, then the admin's own SCSS, which can change anything), parsed onto a fresh inner
/// panel each time it is drawn, so it reaches players joining an editor-hosted game too. In the editor a click on a
/// block picks it (<see cref="Picked"/>) and the picked text block is edited in place (<see cref="Editor"/>).
/// </summary>
public sealed class SuperuserMotdView : Sandbox.UI.Panel
{
	const int MostLines = 64;

	Sandbox.UI.Panel _skin;
	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _close;
	Sandbox.UI.Label _closeText;
	SuperuserMotdDocument _document;
	List<Sandbox.UI.Panel> _blocks = new List<Sandbox.UI.Panel>();
	float _openedAt;
	int _picked = -1;

	/// <summary>Editor: a block was clicked (its index; -1 the window around them).</summary>
	public System.Action<int> Picked { get; set; }

	/// <summary>Player: the close button was pressed once it worked.</summary>
	public System.Action Closed { get; set; }

	/// <summary>Editor: blocks take clicks and the close button never counts down.</summary>
	public bool Editing { get; set; }

	/// <summary>Editor: the picked text block's field, typed into in place; null when none is picked.</summary>
	public Sandbox.UI.TextEntry Editor { get; private set; }

	public SuperuserMotdView()
	{
		Style.FlexShrink = 0;
	}

	/// <summary>Draws <paramref name="document"/> for <paramref name="player"/> (a name for {player}) with <paramref name="players"/> online.</summary>
	public void Show( SuperuserMotdDocument document, string player, string players )
	{
		_document = document;
		_openedAt = RealTime.Now;
		Editor = null;
		Style.Width = Sandbox.UI.Length.Pixels( (float)document.Width );
		Style.Height = Sandbox.UI.Length.Pixels( (float)document.Height );
		if ( _skin is not null ) _skin.Delete( true );
		_skin = AddChild<Sandbox.UI.Panel>( "motd-window" );
		_skin.Style.Width = Sandbox.UI.Length.Percent( 100f );
		_skin.Style.Height = Sandbox.UI.Length.Percent( 100f );
		_skin.StyleSheet.Parse( SuperuserMotdSheet.Make( document ), false );
		var bar = _skin.AddChild<Sandbox.UI.Panel>( "motd-bar" );
		System.Action window = () => { if ( Editing && Picked is not null ) Picked.Invoke( -1 ); };
		bar.AddEventListener( "onclick", window );
		bar.AddChild( new Sandbox.UI.Label( SuperuserMotdMarkup.Plain( document.Title, player, players ), "motd-title" ) );
		_body = _skin.AddChild<Sandbox.UI.Panel>( "motd-body" );
		_blocks.Clear();
		for ( var i = 0; i < document.Blocks.Count && i < SuperuserMotdDocument.MostBlocks; i++ )
			_blocks.Add( Block( document.Blocks[i], i, player, players ) );
		var footer = _skin.AddChild<Sandbox.UI.Panel>( "motd-footer" );
		_close = footer.AddChild<Sandbox.UI.Panel>( "motd-close" );
		_closeText = _close.AddChild( new Sandbox.UI.Label( "", "motd-close-text" ) );
		System.Action press = TryClose;
		_close.AddEventListener( "onclick", press );
		Mark( _picked, false );
		Countdown();
	}

	Sandbox.UI.Panel Block( SuperuserMotdBlock block, int index, string player, string players )
	{
		var holder = _body.AddChild<Sandbox.UI.Panel>( "motd-block" );
		holder.AddClass( "motd-" + block.Kind );
		holder.AddClass( "motd-b" + (index + 1) );
		if ( block.Name != "" ) holder.AddClass( block.Name );
		if ( Editing )
		{
			holder.Style.Cursor = "pointer";
			System.Action pick = () => { if ( Picked is not null ) Picked.Invoke( index ); };
			holder.AddEventListener( "onclick", pick );
		}

		if ( block.Kind == SuperuserMotdBlock.Image ) Picture( holder, block );
		else if ( block.HasText ) Lines( holder, block, player, players );
		return holder;
	}

	static void Picture( Sandbox.UI.Panel holder, SuperuserMotdBlock block )
	{
		if ( block.Url == "" )
		{
			holder.AddClass( "motd-empty" );
			holder.AddChild( new Sandbox.UI.Label( "Image: give it a web address", "motd-hint" ) );
			return;
		}

		var image = holder.AddChild<Sandbox.UI.Image>( "motd-picture" );
		image.SetTexture( block.Url );
	}

	void Lines( Sandbox.UI.Panel holder, SuperuserMotdBlock block, string player, string players )
	{
		var lines = block.Body.Split( '\n' );
		var number = 0;
		for ( var i = 0; i < lines.Length && i < MostLines; i++ )
		{
			if ( block.Kind == SuperuserMotdBlock.List && lines[i].Trim() == "" ) continue;
			var row = holder.AddChild<Sandbox.UI.Panel>( "motd-line" );
			if ( block.Kind == SuperuserMotdBlock.List )
			{
				number++;
				row.AddChild( new Sandbox.UI.Label( block.Numbered ? number + "." : "•", "motd-mark" ) );
			}

			var label = row.AddChild( new Sandbox.UI.Label( "", "motd-words" ) );
			label.IsRich = true;
			label.Text = SuperuserMotdMarkup.Rich( lines[i] == "" ? " " : lines[i], player, players );
		}
	}

	/// <summary>Editor: outlines block <paramref name="index"/> (-1 none) and, for a text block, swaps it for a field typed into in place (focused).</summary>
	public void Pick( int index )
	{
		_picked = index;
		Mark( index, true );
	}

	/// <summary>Editor: which block the next <see cref="Show"/> marks as picked (without taking the keyboard).</summary>
	public void PickQuietly( int index )
	{
		_picked = index;
	}

	void Mark( int index, bool focus )
	{
		Editor = null;
		if ( _document is null || !Editing ) return;
		for ( var i = 0; i < _blocks.Count; i++ )
			_blocks[i].Style.Set( "border", i == index ? "1px solid rgba( 255, 255, 255, 0.55 )" : "1px solid rgba( 255, 255, 255, 0 )" );
		if ( index < 0 || index >= _blocks.Count || !_document.Blocks[index].HasText ) return;
		var block = _document.Blocks[index];
		var holder = _blocks[index];
		holder.DeleteChildren( true );
		var field = holder.AddChild( new Sandbox.UI.TextEntry() );
		field.AddClass( "motd-field" );
		field.Multiline = block.Kind != SuperuserMotdBlock.Heading;
		field.MaxLength = SuperuserMotdBlock.MostText;
		field.Text = block.Body;
		field.Style.Set( "background-color", "rgba( 255, 255, 255, 0.06 )" );
		field.Style.MinHeight = Sandbox.UI.Length.Pixels( block.Size * 1.4f );
		Editor = field;
		if ( focus ) field.Focus();
	}

	/// <summary>Closes it (<see cref="Closed"/>) once its wait is over; the editor's preview never closes.</summary>
	public void TryClose()
	{
		if ( Editing || _document is null || RealTime.Now - _openedAt < _document.Wait ) return;
		if ( Closed is not null ) Closed.Invoke();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _document is not null && !Editing ) Countdown();
	}

	void Countdown()
	{
		var left = Editing ? 0 : (int)MathF.Ceiling( _document.Wait - (RealTime.Now - _openedAt) );
		var text = left > 0 ? $"{_document.Close} ({left})" : _document.Close;
		if ( _closeText.Text != text ) _closeText.Text = text;
		_close.SetClass( "waiting", left > 0 );
	}
}

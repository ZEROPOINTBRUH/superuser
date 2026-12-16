/// <summary>
/// MOTD in the admin menu: the message of the day's editor. A bar to add blocks, undo, switch to Sass, preview it as
/// players see it, show it to everyone, revert and save; under it the message itself (<see cref="SuperuserMotdCanvas"/>),
/// where a click picks a block, a picked text block is typed into in place and the corner sizes the window; beside it
/// the inspector for the picked block and the window or, in Sass mode, the custom Sass (<see cref="SuperuserMotdCode"/>).
/// The preview and the Sass pop out into windows of their own. Saving sends the whole message to the host
/// (<see cref="SuperuserMotdNet.AskSave"/>), which checks it, keeps it and answers.
/// </summary>
public sealed class SuperuserMotdSection : SuperuserMenuSection
{
	const int MostUndo = 40;
	const float MergeSeconds = 1f;

	Sandbox.UI.Panel _body;
	Sandbox.UI.Panel _editor;
	Sandbox.UI.Panel _urlPage;
	Sandbox.UI.Panel _htmlPage;
	SuperuserSegmented _source;
	Sandbox.UI.Label _sourceNote;
	SuperuserTextField _url;
	SuperuserTextField _html;
	string _mode = "blocks";
	string _seenUrl = "";
	string _seenHtml = "";
	SuperuserMotdCanvas _canvas;
	Sandbox.UI.Panel _side;
	SuperuserMotdInspector _inspector;
	SuperuserMotdCode _code;
	SuperuserWindow _previewWindow;
	SuperuserMotdCanvas _poppedCanvas;
	SuperuserWindow _codeWindow;
	SuperuserMotdCode _poppedCode;
	Sandbox.UI.Label _status;
	SuperuserButton _save;
	SuperuserButton _revert;
	SuperuserIconButton _undo;
	SuperuserIconButton _sass;
	SuperuserIconButton _pop;
	Sandbox.UI.Panel _tools;
	SuperuserMotdDocument _document;
	List<string> _history = new List<string>();
	string _loaded;
	string _last = "";
	string _sending = "";
	string _lastKind = "";
	float _lastAt = -100f;
	int _picked = -1;
	int _answers;
	bool _dirty;
	bool _sassMode;
	bool _sizing;
	Vector2 _sizeFrom;

	public override string Id() => "motd";
	public override string Title() => SuperuserLocale.Text( "MOTD" );
	public override string Icon() => "message";
	public override int Order() => 115;
	public override string Permission() => SuperuserMotdModule.EditPermission;
	public override string Module() => "motd";
	public override float PopWidth() => 1120f;
	public override float PopHeight() => 680f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		body.Style.Set( "gap", "10px" );
		BuildBar( body.AddChild<Sandbox.UI.Panel>() );
		BuildSource( body );
		_editor = body.AddChild<Sandbox.UI.Panel>();
		_editor.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		_editor.Style.FlexGrow = 1;
		_editor.Style.MinHeight = Sandbox.UI.Length.Pixels( 0f );
		var main = _editor.AddChild<Sandbox.UI.Panel>();
		main.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		main.Style.FlexGrow = 1;
		main.Style.MinHeight = Sandbox.UI.Length.Pixels( 0f );
		main.Style.Set( "gap", "12px" );
		System.Action<int> picked = Picked;
		_canvas = main.AddChild( new SuperuserMotdCanvas( picked ) );
		System.Action<float, float, bool> sized = Sized;
		_canvas.Sized = sized;
		_side = main.AddChild<Sandbox.UI.Panel>();
		_side.Style.Width = Sandbox.UI.Length.Pixels( 360f );
		_side.Style.FlexShrink = 0;
		_side.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		_side.Style.Set( "overflow-y", "scroll" );
		_inspector = _side.AddChild( new SuperuserMotdInspector() );
		System.Action<string> edited = Edited;
		_inspector.Edited = edited;
		System.Action<string> acted = Acted;
		_inspector.Acted = acted;
		_code = MakeCode( _side );
		System.Action popCode = PopCode;
		_code.PopOut = popCode;
		Arrange();
		ApplySource( "blocks" );
	}

	void BuildSource( Sandbox.UI.Panel body )
	{
		var section = body.AddChild( new SuperuserPropertySection( "What players see", true ) );
		section.SetTip( SuperuserLocale.Text( "Blocks, a web page, or HTML. {player}, {players}, {hostname} and {map} are filled in. When it shows is under Settings, group Showing." ) );
		_source = section.Content.AddChild( new SuperuserSegmented() );
		_source.Add( "blocks", SuperuserLocale.Text( "Blocks" ), "", SuperuserLocale.Text( "Build the window from headings, text, lists and pictures." ) );
		_source.Add( "url", SuperuserLocale.Text( "Web page" ), "", SuperuserLocale.Text( "Open an https page instead of the blocks. Placeholders in the address are filled per player." ) );
		_source.Add( "html", SuperuserLocale.Text( "HTML" ), "", SuperuserLocale.Text( "Show a page you write. The same placeholders are filled before it opens." ) );
		_source.Set( "blocks", false );
		System.Action<string> picked = SourcePicked;
		_source.Changed = picked;
		_sourceNote = section.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_sourceNote.AddClass( "menu-note" );
		_urlPage = body.AddChild<Sandbox.UI.Panel>();
		_urlPage.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		_urlPage.Style.FlexGrow = 1;
		_urlPage.Style.Set( "gap", "8px" );
		_urlPage.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "The address must start with https://. Example: https://example.com/motd?who={player}" ) ) ).AddClass( "menu-note" );
		_url = _urlPage.AddChild( new SuperuserTextField() );
		_url.Placeholder = "https://";
		_url.MaxLength = 256;
		System.Action saveUrl = SaveUrl;
		_urlPage.AddChild( new SuperuserButton( SuperuserLocale.Text( "Save address" ), "primary", saveUrl ) );
		_htmlPage = body.AddChild<Sandbox.UI.Panel>();
		_htmlPage.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		_htmlPage.Style.FlexGrow = 1;
		_htmlPage.Style.Set( "gap", "8px" );
		_htmlPage.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Write the page as HTML. {player}, {players}, {hostname} and {map} are replaced on each player's machine, then the page is shown." ) ) ).AddClass( "menu-note" );
		_html = _htmlPage.AddChild( new SuperuserTextField() );
		_html.Multiline = true;
		_html.MaxLength = 24000;
		_html.Placeholder = "<h1>Welcome, {player}</h1>";
		_html.Style.FlexGrow = 1;
		_html.Style.MinHeight = Sandbox.UI.Length.Pixels( 280f );
		System.Action saveHtml = SaveHtml;
		_htmlPage.AddChild( new SuperuserButton( SuperuserLocale.Text( "Save HTML" ), "primary", saveHtml ) );
	}

	void SourcePicked( string mode )
	{
		if ( mode == _mode ) return;
		SuperuserMenuSections.Change( _body, "set motd.source " + mode, SuperuserLocale.Text( "Source saved." ), "set motd.source " + _mode );
		ApplySource( mode );
	}

	void ApplySource( string mode )
	{
		_mode = mode == "url" || mode == "html" ? mode : "blocks";
		_source.Set( _mode, false );
		var blocks = _mode == "blocks";
		_tools.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_undo.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_sass.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_pop.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_revert.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_save.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_editor.Style.Display = blocks ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_urlPage.Style.Display = _mode == "url" ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_htmlPage.Style.Display = _mode == "html" ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_sourceNote.Text = _mode == "url"
			? SuperuserLocale.Text( "Players get this page instead of the blocks. The address is filled in for each of them." )
			: _mode == "html"
				? SuperuserLocale.Text( "Players get this HTML instead of the blocks. Placeholders are filled in for each of them." )
				: SuperuserLocale.Text( "Add blocks, click one to edit it, then Save. Preview shows it the way a player sees it, with the placeholders filled in." );
	}

	void SaveUrl()
	{
		var url = (_url.Text ?? "").Trim();
		if ( url != "" && !url.StartsWith( "https://", StringComparison.OrdinalIgnoreCase ) )
		{
			_status.Text = "The address has to start with https://";
			return;
		}

		SuperuserMenuSections.Change( _body, "set motd.url " + SuperuserMenuLines.Quote( url ), SuperuserLocale.Text( "Page address saved." ), "" );
	}

	void SaveHtml()
	{
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is null )
		{
			_status.Text = "The MOTD module isn't running.";
			return;
		}

		_status.Text = "Saving...";
		net.AskSaveHtml( _html.Text ?? "" );
	}

	SuperuserMotdCode MakeCode( Sandbox.UI.Panel parent )
	{
		var code = parent.AddChild( new SuperuserMotdCode() );
		System.Action<string> typed = CssTyped;
		code.Changed = typed;
		return code;
	}

	void BuildBar( Sandbox.UI.Panel bar )
	{
		bar.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		bar.Style.AlignItems = Sandbox.UI.Align.Center;
		bar.Style.FlexShrink = 0;
		bar.Style.Set( "gap", "6px" );
		_tools = bar.AddChild<Sandbox.UI.Panel>();
		_tools.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		_tools.Style.AlignItems = Sandbox.UI.Align.Center;
		_tools.Style.Set( "gap", "6px" );
		_tools.Style.FlexShrink = 0;
		AddButton( _tools, SuperuserMotdBlock.Heading, "Heading" );
		AddButton( _tools, SuperuserMotdBlock.Text, "Text" );
		AddButton( _tools, SuperuserMotdBlock.List, "List" );
		AddButton( _tools, SuperuserMotdBlock.Image, "Image" );
		AddButton( _tools, SuperuserMotdBlock.Divider, "Divider" );
		AddButton( _tools, SuperuserMotdBlock.Spacer, "Space" );
		_status = bar.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "row-hint" );
		_status.Style.FlexGrow = 1;
		_status.Style.TextAlign = Sandbox.UI.TextAlign.Right;
		System.Action undo = Undo;
		_undo = bar.AddChild( new SuperuserIconButton( "undo", "Undo", "", undo ) );
		System.Action sass = ToggleSass;
		_sass = bar.AddChild( new SuperuserIconButton( "code", "Sass: style anything with your own SCSS", "", sass ) );
		System.Action popPreview = PopPreview;
		_pop = bar.AddChild( new SuperuserIconButton( "pop-out", "Pop out the preview", "", popPreview ) );
		System.Action preview = Preview;
		bar.AddChild( new SuperuserButton( "Preview", "ghost", preview ) );
		System.Action show = ShowEveryone;
		bar.AddChild( new SuperuserButton( "Show to everyone", "secondary", show ) );
		System.Action revert = Revert;
		_revert = bar.AddChild( new SuperuserButton( "Revert", "ghost", revert ) );
		System.Action save = Save;
		_save = bar.AddChild( new SuperuserButton( "Save", "primary", save ) );
	}

	void AddButton( Sandbox.UI.Panel bar, string kind, string label )
	{
		System.Action add = () => AddBlock( kind );
		var button = bar.AddChild( new SuperuserButton( "+ " + label, "secondary", add ) );
		button.Tooltip = $"Add a {label.ToLowerInvariant()} under the picked block.";
	}

	// Which panes show where: the docked preview unless it popped out; beside it the inspector, or the Sass unless it popped out
	void Arrange()
	{
		var previewOut = _previewWindow is not null && _previewWindow.IsValid();
		var codeOut = _codeWindow is not null && _codeWindow.IsValid();
		_canvas.Style.Display = previewOut ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
		_inspector.Style.Display = _sassMode && !codeOut ? Sandbox.UI.DisplayMode.None : Sandbox.UI.DisplayMode.Flex;
		_code.Style.Display = _sassMode && !codeOut ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
		_side.Style.FlexGrow = previewOut ? 1 : 0;
		if ( previewOut ) _side.Style.Width = null;
		else _side.Style.Width = Sandbox.UI.Length.Pixels( _sassMode ? 440f : 360f );
		_sass.Active = _sassMode;
	}

	void ToggleSass()
	{
		_sassMode = !_sassMode;
		Arrange();
	}

	public override void Update()
	{
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is null )
		{
			_status.Text = "The MOTD module isn't running.";
			return;
		}

		var source = net.Source ?? "blocks";
		if ( source != _mode ) ApplySource( source );
		var page = net.Page ?? "";
		if ( page != _seenUrl && (_url.Text ?? "") == _seenUrl ) { _seenUrl = page; _url.Text = page; }
		var html = net.Html ?? "";
		if ( html != _seenHtml && (_html.Text ?? "") == _seenHtml ) { _seenHtml = html; _html.Text = html; }
		var saved = net.Document ?? "";
		if ( saved != "" && !_dirty && saved != _loaded ) Load( saved );
		if ( _document is null ) return;
		Popped();
		Typed();
		Answered( net );
		_save.SetEnabled( _dirty, "Nothing changed." );
		_revert.SetEnabled( _dirty, "Nothing changed." );
		_undo.SetEnabled( _history.Count > 0, "Nothing to undo." );
		if ( _dirty && saved != _loaded ) _status.Text = "Someone else saved the message: Revert to see theirs.";
	}

	// A pop-out window closed by itself (the menu keeps only so many): its pane docks again
	void Popped()
	{
		var lost = (_previewWindow is not null && !_previewWindow.IsValid()) || (_codeWindow is not null && !_codeWindow.IsValid());
		if ( !lost ) return;
		if ( _previewWindow is not null && !_previewWindow.IsValid() ) _previewWindow = null;
		if ( _codeWindow is not null && !_codeWindow.IsValid() ) _codeWindow = null;
		Arrange();
	}

	void Load( string text )
	{
		try
		{
			_document = SuperuserMotdDocument.Read( text );
		}
		catch ( Exception e )
		{
			_status.Text = e.Message;
			return;
		}

		_loaded = text;
		_last = text;
		_dirty = false;
		_history.Clear();
		if ( _picked >= _document.Blocks.Count ) _picked = -1;
		Render( true );
	}

	void Render( bool inspector )
	{
		var local = Connection.Local;
		var player = local is null ? "Player" : local.DisplayName;
		var players = Connection.All.Count.ToString();
		_canvas.Show( _document, player, players, _picked );
		if ( _poppedCanvas is not null && _poppedCanvas.IsValid() ) _poppedCanvas.Show( _document, player, players, _picked );
		_code.Show( _document );
		if ( _poppedCode is not null && _poppedCode.IsValid() ) _poppedCode.Show( _document );
		if ( inspector ) _inspector.Show( _document, Block() );
	}

	SuperuserMotdBlock Block() => _picked >= 0 && _picked < _document.Blocks.Count ? _document.Blocks[_picked] : null;

	// The preview players' window is typed into in place: the text goes into the message as it is typed
	SuperuserMotdView ActiveView() => _previewWindow is not null && _previewWindow.IsValid() && _poppedCanvas is not null ? _poppedCanvas.View : _canvas.View;

	void Typed()
	{
		var field = ActiveView().Editor;
		var block = Block();
		if ( field is null || block is null ) return;
		var text = field.Text ?? "";
		if ( text == block.Body ) return;
		block.Body = text;
		Edited( "type" );
	}

	void CssTyped( string css )
	{
		if ( _document is null || css == _document.Css || css.Length > SuperuserMotdDocument.MostCss ) return;
		_document.Css = css;
		Edited( "css" );
	}

	void Picked( int index )
	{
		if ( index == _picked ) return;
		_picked = index;
		ActiveView().Pick( index );
		_inspector.Show( _document, Block() );
	}

	void Edited( string kind )
	{
		var now = RealTime.Now;
		if ( kind != _lastKind || now - _lastAt > MergeSeconds ) Remember( _last );
		_lastKind = kind;
		_lastAt = now;
		_last = _document.Write();
		_dirty = _last != _loaded;
		if ( kind == "type" ) return;
		Render( kind == "kind" );
	}

	void Remember( string state )
	{
		if ( state == "" ) return;
		if ( _history.Count >= MostUndo ) _history.RemoveAt( 0 );
		_history.Add( state );
	}

	void Undo()
	{
		if ( _history.Count == 0 ) return;
		var state = _history[_history.Count - 1];
		_history.RemoveAt( _history.Count - 1 );
		_document = SuperuserMotdDocument.Read( state );
		_last = state;
		_lastKind = "";
		_dirty = _last != _loaded;
		if ( _picked >= _document.Blocks.Count ) _picked = -1;
		Render( true );
	}

	void AddBlock( string kind )
	{
		if ( _document is null ) return;
		if ( _document.Blocks.Count >= SuperuserMotdDocument.MostBlocks )
		{
			_status.Text = $"At most {SuperuserMotdDocument.MostBlocks} blocks.";
			return;
		}

		var at = _picked >= 0 ? _picked + 1 : _document.Blocks.Count;
		_document.Blocks.Insert( at, SuperuserMotdBlock.Make( kind ) );
		_picked = at;
		Edited( "kind" );
		ActiveView().Pick( at );
	}

	void Acted( string action )
	{
		var block = Block();
		if ( block is null ) return;
		var blocks = _document.Blocks;
		var at = _picked;
		if ( action == "delete" )
		{
			blocks.RemoveAt( at );
			_picked = -1;
		}
		else if ( action == "copy" && blocks.Count < SuperuserMotdDocument.MostBlocks )
		{
			blocks.Insert( at + 1, block.Copy() );
			_picked = at + 1;
		}
		else if ( action == "up" && at > 0 ) Swap( at, at - 1 );
		else if ( action == "down" && at < blocks.Count - 1 ) Swap( at, at + 1 );
		else return;
		Edited( "kind" );
	}

	void Swap( int from, int to )
	{
		var block = _document.Blocks[from];
		_document.Blocks[from] = _document.Blocks[to];
		_document.Blocks[to] = block;
		_picked = to;
	}

	// The corner handle: sizes the window by what the mouse moved; the inspector's sliders follow when it is let go
	void Sized( float dx, float dy, bool done )
	{
		if ( _document is null ) return;
		if ( !_sizing )
		{
			_sizing = true;
			_sizeFrom = new Vector2( (float)_document.Width, (float)_document.Height );
		}

		_document.Width = (int)Math.Clamp( _sizeFrom.x + dx, (float)SuperuserMotdDocument.LeastWidth, (float)SuperuserMotdDocument.MostWidth );
		_document.Height = (int)Math.Clamp( _sizeFrom.y + dy, (float)SuperuserMotdDocument.LeastHeight, (float)SuperuserMotdDocument.MostHeight );
		if ( done ) _sizing = false;
		Edited( "size" );
		if ( done ) _inspector.Show( _document, Block() );
	}

	void Answered( SuperuserMotdNet net )
	{
		if ( net.Answers == _answers ) return;
		_answers = net.Answers;
		_status.Text = net.AnswerText;
		if ( !net.AnswerOk || _sending == "" ) return;
		_loaded = _sending;
		_sending = "";
		_dirty = _last != _loaded;
	}

	void Save()
	{
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is null || _document is null ) return;
		var problem = _document.Problem() ?? SuperuserMotdSheet.Problem( _document.Css );
		if ( problem is not null )
		{
			_status.Text = problem;
			return;
		}

		_sending = _document.Write();
		_status.Text = "Saving...";
		net.AskSave( _sending );
	}

	void Revert()
	{
		var net = SuperuserMotdNet.Find( Game.ActiveScene );
		if ( net is null || (net.Document ?? "") == "" ) return;
		_dirty = false;
		_loaded = null;
		Load( net.Document );
		_status.Text = "Back to the saved message.";
	}

	void Preview()
	{
		var scene = Game.ActiveScene;
		if ( scene is null || (scene.IsEditor && !Game.IsPlaying) )
		{
			_status.Text = "Start play to preview it.";
			return;
		}

		if ( _mode == "url" )
		{
			var url = (_url.Text ?? "").Trim();
			if ( !url.StartsWith( "https://", StringComparison.OrdinalIgnoreCase ) )
			{
				_status.Text = "The address has to start with https://";
				return;
			}

			SuperuserMotdScreen.OpenUrl( scene, url );
			_status.Text = "Showing the page. Close is at the top of it.";
			return;
		}

		if ( _mode == "html" )
		{
			var html = _html.Text ?? "";
			if ( html.Trim() == "" )
			{
				_status.Text = "Write some HTML first.";
				return;
			}

			SuperuserMotdScreen.OpenHtml( scene, html );
			_status.Text = "Showing the page. Close is at the top of it.";
			return;
		}

		if ( _document is null ) return;
		SuperuserMotdScreen.OpenIn( scene, _document.Copy() );
	}

	void ShowEveryone()
	{
		if ( _dirty )
		{
			_status.Text = "Save first: players get the saved message.";
			return;
		}

		SuperuserMenuSections.Run( _body, "motdshow" );
		_status.Text = "Shown to everyone.";
	}

	// ---- Pop-out windows: the preview, the Sass. Closing one docks its pane again.

	SuperuserWindow Window( string title, string place, System.Action close )
	{
		var window = new SuperuserWindow( title, "superuser/windows/" + place + ".json", 360f, 240f, 760f, 600f, true );
		window.AddClose( close );
		window.Body.Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		window.Body.Style.Set( "padding", "10px" );
		SuperuserMenuSections.Adopt( _body, window );
		return window;
	}

	void PopPreview()
	{
		if ( _previewWindow is not null && _previewWindow.IsValid() )
		{
			_previewWindow.Delete( true );
			_previewWindow = null;
			_poppedCanvas = null;
			Arrange();
			return;
		}

		System.Action close = PopPreview;
		_previewWindow = Window( "MOTD preview", "motd-preview", close );
		System.Action<int> picked = Picked;
		_poppedCanvas = _previewWindow.Body.AddChild( new SuperuserMotdCanvas( picked ) );
		System.Action<float, float, bool> sized = Sized;
		_poppedCanvas.Sized = sized;
		Arrange();
		if ( _document is not null ) Render( false );
	}

	void PopCode()
	{
		if ( _codeWindow is not null && _codeWindow.IsValid() )
		{
			_codeWindow.Delete( true );
			_codeWindow = null;
			_poppedCode = null;
			Arrange();
			return;
		}

		System.Action close = PopCode;
		_codeWindow = Window( "MOTD Sass", "motd-sass", close );
		_poppedCode = MakeCode( _codeWindow.Body );
		_poppedCode.PopOut = close;
		_sassMode = true;
		Arrange();
		if ( _document is not null ) _poppedCode.Show( _document );
	}
}

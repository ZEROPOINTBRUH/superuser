/// <summary>
/// The effect code editor for one part of the prefix being edited ("tag" or "name"), in its own window over the menu:
/// the kit's code editor with the effect language's colours and checks, a picker to start from a template or copy a
/// preset, and a footer that says what the preview runs. Each edit (once typing pauses) goes to the editor's draft, so
/// the live preview follows; a script with a mistake keeps the last good preview. Ctrl+S or Save saves the prefix.
/// </summary>
public sealed class SuperuserPrefixesCodeWindow
{
	SuperuserPrefixesEditor _editor;
	SuperuserCodeEditor _code;
	string _part;

	public SuperuserWindow Window { get; private set; }

	public SuperuserPrefixesCodeWindow( SuperuserPrefixesEditor editor, string part )
	{
		_editor = editor;
		_part = part;
		Window = new SuperuserWindow( SuperuserLocale.Text( part == "tag" ? "Tag effect" : "Name effect" ), "prefixes/code", 420f, 320f, 640f, 460f, true );
		System.Action close = Close;
		Window.AddClose( close );
		var start = Window.Tools.AddChild( new SuperuserDropdown() );
		start.AddClass( "prefixes-code-start" );
		start.Add( "", "Start from…" );
		start.AddGroup( "Templates" );
		foreach ( var template in SuperuserPrefixEffectPresets.Templates() ) start.AddWithHint( "t:" + template.Id, template.Title, template.Description );
		start.AddGroup( "Copy a preset" );
		foreach ( var preset in SuperuserPrefixEffectPresets.All() ) start.AddWithHint( "p:" + preset.Id, preset.Title, preset.Description );
		start.Set( "", false );
		System.Action<string> picked = value => { Start( start, value ); };
		start.Changed = picked;
		Window.Body.AddClass( "flush" );
		_code = Window.Body.AddChild( new SuperuserCodeEditor( SuperuserPrefixEffectProgram.MaximumSourceLength ) );
		System.Func<string, int[]> highlight = source => SuperuserPrefixesCode.Highlight( source );
		_code.Highlight = highlight;
		System.Func<string, SuperuserCodeProblem> check = source => SuperuserPrefixesCode.Check( source );
		_code.Check = check;
		System.Action<string> changed = Changed;
		_code.Changed = changed;
		System.Action<string> saved = Saved;
		_code.Saved = saved;
		_code.Load( editor.Source( part ) );
	}

	public bool IsValid() => Window is not null && Window.IsValid() && !Window.IsDeleting;

	void Start( SuperuserDropdown start, string value )
	{
		if ( value == "" ) return;
		var id = value.Substring( 2 );
		var list = value.StartsWith( "t:" ) ? SuperuserPrefixEffectPresets.Templates() : SuperuserPrefixEffectPresets.All();
		foreach ( var preset in list )
		{
			if ( preset.Id != id ) continue;
			_code.Code.Rewrite( preset.Source );
			break;
		}

		start.Set( "", false );
	}

	// A script that compiles becomes the part's style; a mistake keeps the last good one in the preview
	void Changed( string text )
	{
		if ( SuperuserPrefixesCode.Check( text ) is not null ) return;
		_editor.SetStyle( _part, text );
	}

	void Saved( string text )
	{
		if ( SuperuserPrefixesCode.Check( text ) is not null )
		{
			_code.Print( "Fix the mistake first" );
			return;
		}

		_editor.SetStyle( _part, text );
		_editor.SaveNow();
	}

	public void Close()
	{
		if ( Window is not null && Window.IsValid() ) Window.Delete( true );
		Window = null;
	}
}

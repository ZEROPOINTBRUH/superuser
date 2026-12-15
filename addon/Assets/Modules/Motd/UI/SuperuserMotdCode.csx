/// <summary>
/// The MOTD editor's Sass pane: the admin's own Sass (SCSS, as s&amp;box's .scss files), typed in a code field and applied to the preview as it is typed
/// (it comes after what the controls set, so it can change anything), a line saying what is wrong with it (unclosed
/// braces, brackets or quotes, with the line), and, folded away, the SCSS the controls make, read-only, with a button to
/// copy it into the field as a starting point. <see cref="Changed"/> gets the field's text when it changed.
/// </summary>
public sealed class SuperuserMotdCode : Sandbox.UI.Panel
{
	SuperuserTextField _field;
	Sandbox.UI.Label _problem;
	Sandbox.UI.Label _generated;
	Sandbox.UI.Panel _generatedBox;
	string _shown = "";
	bool _generatedOpen;

	public System.Action<string> Changed { get; set; }

	/// <summary>Pops the pane out into a window of its own, or back.</summary>
	public System.Action PopOut { get; set; }

	public SuperuserMotdCode()
	{
		Style.FlexDirection = Sandbox.UI.FlexDirection.Column;
		Style.FlexGrow = 1;
		Style.Set( "gap", "8px" );
		var head = AddChild<Sandbox.UI.Panel>();
		head.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		head.Style.AlignItems = Sandbox.UI.Align.Center;
		head.Style.Set( "gap", "6px" );
		var title = head.AddChild( new Sandbox.UI.Label( "Custom Sass" ) );
		title.Style.FontWeight = 700;
		_problem = head.AddChild( new Sandbox.UI.Label( "" ) );
		_problem.AddClass( "row-hint" );
		_problem.Style.FlexGrow = 1;
		System.Action pop = () => { if ( PopOut is not null ) PopOut.Invoke(); };
		head.AddChild( new SuperuserIconButton( "pop-out", "Pop out", "", pop ) );
		_field = AddChild( new SuperuserTextField() );
		_field.AddClass( "superuser-field" );
		_field.Multiline = true;
		_field.MaxLength = SuperuserMotdDocument.MostCss;
		_field.Placeholder = ".motd-title {\n\tcolor: #ffcc00;\n}";
		_field.Style.FlexGrow = 1;
		_field.Style.MinHeight = Sandbox.UI.Length.Pixels( 160f );
		_field.Style.FontFamily = "Roboto Mono";
		_field.Style.FontSize = Sandbox.UI.Length.Pixels( 13f );
		_field.Style.Set( "align-items", "flex-start" );
		var hint = AddChild( new Sandbox.UI.Label( "Classes: " + SuperuserMotdSheet.Classes + ", and a block's own class." ) );
		hint.AddClass( "row-hint" );
		BuildGenerated();
	}

	void BuildGenerated()
	{
		var row = AddChild<Sandbox.UI.Panel>();
		row.Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		row.Style.Set( "gap", "6px" );
		System.Action toggle = ToggleGenerated;
		row.AddChild( new SuperuserButton( "What the controls make", "ghost", toggle ) );
		System.Action copy = CopyGenerated;
		row.AddChild( new SuperuserButton( "Copy it in", "ghost", copy ) );
		_generatedBox = AddChild<Sandbox.UI.Panel>();
		_generatedBox.Style.Display = Sandbox.UI.DisplayMode.None;
		_generatedBox.Style.MaxHeight = Sandbox.UI.Length.Pixels( 240f );
		_generatedBox.Style.Set( "overflow-y", "scroll" );
		_generatedBox.Style.Set( "background-color", "rgba( 0, 0, 0, 0.3 )" );
		_generatedBox.Style.Set( "padding", "8px" );
		_generated = _generatedBox.AddChild( new Sandbox.UI.Label( "" ) );
		_generated.Style.FontFamily = "Roboto Mono";
		_generated.Style.FontSize = Sandbox.UI.Length.Pixels( 12f );
		_generated.Style.Set( "white-space", "pre" );
	}

	void ToggleGenerated()
	{
		_generatedOpen = !_generatedOpen;
		_generatedBox.Style.Display = _generatedOpen ? Sandbox.UI.DisplayMode.Flex : Sandbox.UI.DisplayMode.None;
	}

	/// <summary>Shows <paramref name="document"/>'s custom SCSS (when it isn't what is typed already) and what its controls make.</summary>
	public void Show( SuperuserMotdDocument document )
	{
		_generated.Text = SuperuserMotdSheet.Generated( document );
		if ( (_field.Text ?? "") != document.Css )
		{
			_field.Text = document.Css;
			_shown = document.Css;
		}

		Check( document.Css );
	}

	// The controls' SCSS goes after what is typed: a copy to change
	void CopyGenerated()
	{
		var text = _field.Text ?? "";
		var added = (text.Trim() == "" ? "" : text.TrimEnd() + "\n\n") + _generated.Text;
		if ( added.Length > SuperuserMotdDocument.MostCss ) return;
		_field.Text = added;
	}

	public override void Tick()
	{
		base.Tick();
		var text = _field.Text ?? "";
		if ( text == _shown ) return;
		_shown = text;
		Check( text );
		if ( Changed is not null ) Changed.Invoke( text );
	}

	void Check( string text )
	{
		var problem = SuperuserMotdSheet.Problem( text );
		_problem.Text = problem ?? (text.Trim() == "" ? "" : "Looks fine.");
		_problem.SetClass( "error", problem is not null );
	}
}

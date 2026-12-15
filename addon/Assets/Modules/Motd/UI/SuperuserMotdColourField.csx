/// <summary>
/// A colour for the MOTD editor: a swatch that opens the colour picker and the colour as text (#rrggbb, with two more
/// digits for see-through: #16171be6). The picker keeps the see-through part. <see cref="Changed"/> gets each valid
/// colour as it is picked or typed; "" when <see cref="AllowEmpty"/> and the text was cleared.
/// </summary>
public sealed class SuperuserMotdColourField : Sandbox.UI.Panel
{
	SuperuserColourSwatch _swatch;
	SuperuserTextField _text;
	string _shown = "";

	public System.Action<string> Changed { get; set; }

	/// <summary>An empty colour is allowed (a block then uses the window's text colour).</summary>
	public bool AllowEmpty { get; set; }

	public SuperuserMotdColourField()
	{
		Style.FlexDirection = Sandbox.UI.FlexDirection.Row;
		Style.AlignItems = Sandbox.UI.Align.Center;
		Style.Set( "gap", "6px" );
		_swatch = AddChild( new SuperuserColourSwatch() );
		System.Action pick = Pick;
		_swatch.Clicked = pick;
		_text = AddChild( new SuperuserTextField() );
		_text.AddClass( "superuser-field" );
		_text.MaxLength = 9;
		_text.Style.Width = Sandbox.UI.Length.Pixels( 96f );
		_swatch.Watch( _text );
	}

	public void Set( string hex )
	{
		_shown = hex ?? "";
		_text.Text = _shown;
	}

	void Pick()
	{
		var was = _text.Text ?? "";
		System.Action<string> picked = hex => { Take( Keep( hex, was ) ); };
		SuperuserColourPanel.OpenBelow( _swatch, was.Length >= 7 ? was.Substring( 0, 7 ) : "#ffffff", picked, picked );
	}

	// The picker's #RRGGBB with the see-through digits the colour had
	static string Keep( string hex, string was ) => (hex ?? "").ToLowerInvariant() + (was.Length == 9 ? was.Substring( 7, 2 ) : "");

	void Take( string hex )
	{
		_text.Text = hex;
		Report( hex );
	}

	public override void Tick()
	{
		base.Tick();
		var text = (_text.Text ?? "").Trim();
		if ( text != _shown ) Report( text );
	}

	void Report( string text )
	{
		_shown = text;
		var ok = (text == "" && AllowEmpty) || SuperuserMotdDocument.IsColour( text );
		_text.SetClass( "invalid", !ok );
		if ( ok && Changed is not null ) Changed.Invoke( text );
	}
}

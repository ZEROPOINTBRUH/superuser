/// <summary>A one-line text for the MOTD editor's inspector (a title, the close button's words): <see cref="Changed"/> gets the text as it is typed.</summary>
public sealed class SuperuserMotdTextRow : Sandbox.UI.Panel
{
	SuperuserTextField _field;
	string _shown;

	public System.Action<string> Changed { get; set; }

	public SuperuserMotdTextRow( string value, int most )
	{
		_field = AddChild( new SuperuserTextField() );
		_field.AddClass( "superuser-field" );
		_field.MaxLength = most;
		_field.Style.Width = Sandbox.UI.Length.Pixels( 180f );
		_shown = value ?? "";
		_field.Text = _shown;
	}

	public override void Tick()
	{
		base.Tick();
		var text = _field.Text ?? "";
		if ( text == _shown ) return;
		_shown = text;
		if ( Changed is not null ) Changed.Invoke( text );
	}
}

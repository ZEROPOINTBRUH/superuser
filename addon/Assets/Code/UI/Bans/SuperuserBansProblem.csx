/// <summary>
/// A line under a list that couldn't be shown (the server refused the page, or hasn't answered): what went wrong in
/// amber words, and Retry. Hidden until <see cref="Show"/>.
/// </summary>
public sealed class SuperuserBansProblem : Sandbox.UI.Panel
{
	Sandbox.UI.Label _text;

	/// <summary>Told when Retry is pressed.</summary>
	public System.Action Retry { get; set; }

	public SuperuserBansProblem()
	{
		AddClass( "list-problem" );
		AddClass( "hidden" );
		_text = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_text.AddClass( "list-problem-text" );
		System.Action retry = () =>
		{
			var told = Retry;
			if ( told is not null ) told();
		};
		AddChild( new SuperuserButton( SuperuserLocale.Text( "Retry" ), "secondary", retry ) );
	}

	public void Show( string text )
	{
		if ( _text.Text != text ) _text.Text = text;
		RemoveClass( "hidden" );
	}

	public void Hide()
	{
		AddClass( "hidden" );
	}
}

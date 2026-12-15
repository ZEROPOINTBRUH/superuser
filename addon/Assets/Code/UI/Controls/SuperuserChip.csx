/// <summary>
/// A small status word for a notice or an action's state: the words themselves carry the colour, nothing beside them
/// (no dot, pill or stripe). "pending" is amber and breathes until the result comes; "ok" is green, "warn" amber and
/// "error" red (outcomes only), and the new words fade in once. "" is neutral.
/// </summary>
public sealed class SuperuserChip : Sandbox.UI.Panel
{
	Sandbox.UI.Label _text;
	string _state = "";

	public SuperuserChip( string text, string state )
	{
		AddClass( "superuser-chip" );
		_text = AddChild( new Sandbox.UI.Label( "" ) );
		Set( text, state );
	}

	/// <summary>Shows <paramref name="text"/> in <paramref name="state"/> ("", "pending", "ok", "warn", "error"); nothing changes when both are the same.</summary>
	public void Set( string text, string state )
	{
		text = text ?? "";
		state = state ?? "";
		if ( text == _text.Text && state == _state ) return;
		var wasPending = _state == "pending";
		_text.Text = text;
		if ( _state != "" ) RemoveClass( _state );
		_state = state;
		if ( state != "" ) AddClass( state );
		// A pending chip turning into its result fades its new words in once
		SetClass( "result", wasPending && state != "pending" );
	}
}

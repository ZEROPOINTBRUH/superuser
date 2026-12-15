/// <summary>
/// A text field that offers its keys to its owner first (<see cref="Keys"/>): a search field steering the list under
/// it with ↑ ↓ Enter, which a plain TextEntry keeps for its caret.
/// </summary>
public sealed class SuperuserTextField : Sandbox.UI.TextEntry
{
	/// <summary>Offered each key's name (lower case) first; returns true when it used it.</summary>
	public System.Func<string, bool> Keys { get; set; }

	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		var keys = Keys;
		if ( keys is not null && keys.Invoke( e.Button.ToLowerInvariant() ) )
		{
			e.StopPropagation = true;
			return;
		}
		base.OnButtonTyped( e );
	}
}

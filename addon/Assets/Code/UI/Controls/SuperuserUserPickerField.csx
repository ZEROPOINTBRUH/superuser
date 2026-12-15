/// <summary>
/// The text field of <see cref="SuperuserUserPicker"/>: offers its keys (↑ ↓ Enter Tab, and Escape as "escape") to the
/// picker first. A plain TextEntry blurs and swallows Escape; here Escape closes the suggestions when they are open
/// and otherwise goes on up (the menu's Go back).
/// </summary>
public sealed class SuperuserUserPickerField : Sandbox.UI.TextEntry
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

	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		var keys = Keys;
		if ( keys is null || !keys.Invoke( "escape" ) ) return;
		e.StopPropagation();
		SuperuserEscape.Take();
	}
}

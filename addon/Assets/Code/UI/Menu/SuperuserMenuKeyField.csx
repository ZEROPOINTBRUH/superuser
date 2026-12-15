/// <summary>
/// The menu key's field: shows the key ("Insert"); clicked, it waits for one ("Press a key"): Escape gives up, a
/// function key or other key that can't open the menu is refused with the reason, any other becomes the menu key. A
/// text field, so the key pressed goes to it and never to the game.
/// </summary>
public sealed class SuperuserMenuKeyField : Sandbox.UI.TextEntry
{
	const string Waiting = "Press a key";

	bool _waiting;
	bool _customized;
	string _shown = "";

	public SuperuserMenuKeyField()
	{
		AddClass( "superuser-field" );
		AddClass( "menu-key-field" );
		TooltipClass = "superuser-tooltip";
		Tooltip = SuperuserLocale.Text( "Click, then press a key. Escape cancels." );
		ShowKey();
	}

	public bool IsCustomized() => _customized;

	public void ResetKey()
	{
		var refused = SuperuserMenuKey.Set( SuperuserMenuKey.Default );
		if ( refused != "" ) SuperuserToasts.Show( this, refused, "warn", "", null );
		ShowKey();
	}

	public override void Tick()
	{
		base.Tick();
		if ( HasFocus == _waiting ) return;
		_waiting = HasFocus;
		SetClass( "waiting", _waiting );
		ShowKey();
	}

	void ShowKey()
	{
		var key = SuperuserMenuKey.Key();
		_customized = key != SuperuserMenuKey.Default;
		var text = _waiting ? SuperuserLocale.Text( Waiting ) : SuperuserMenuKey.Label( key );
		if ( text == _shown ) return;
		_shown = text;
		Text = text;
	}

	// Every key is the answer, none of them text
	public override void OnButtonTyped( Sandbox.UI.ButtonEvent e )
	{
		e.StopPropagation = true;
		if ( !_waiting ) return;
		var button = SuperuserMenuKey.Normalize( e.Button );
		if ( button == "escape" )
		{
			Blur();
			return;
		}
		var refused = SuperuserMenuKey.Set( button );
		if ( refused != "" )
		{
			SuperuserToasts.Show( this, refused + " Pick another key.", "warn", "", null );
			return;
		}
		Blur();
		SuperuserToasts.Show( this, "The menu now opens with " + SuperuserMenuKey.Label( button ) + ".", "ok", "", null );
	}

	// Escape gives up waiting here, without closing the menu around it
	protected override void OnEscape( Sandbox.UI.PanelEvent e )
	{
		e.StopPropagation();
		SuperuserEscape.Take();
		Blur();
	}

	public override void OnKeyTyped( char k )
	{
	}

	public override void OnPaste( string text )
	{
	}
}

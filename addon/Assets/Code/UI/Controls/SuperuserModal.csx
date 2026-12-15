/// <summary>
/// A modal (or a sheet) over the root:
/// - sizes: "m" 560 wide, "l" 880×600 (each kept inside the screen), or "sheet", a 480px panel down the right edge;
/// - header: the title and subtitle, and the close icon at its top right (Escape does the same);
/// - a scrolling body, then a footer with the actions on the right: <see cref="AddAction"/> Cancel first, then the
///   primary;
/// - the scrim fades in, then the box: opacity and 6px up, 150ms; out in 150ms.
/// A press on the scrim closes it only when <see cref="SuperuserLayer.ScrimCloses"/> (set it false when work would be
/// lost). One modal at a time. Undo is preferred to confirming: <see cref="Confirm"/> only for what can't be undone
/// (kick, permanent ban).
/// </summary>
public sealed class SuperuserModal : Sandbox.UI.Panel
{
	/// <summary>The layer (and scrim) it lives in.</summary>
	public SuperuserLayer Layer { get; private set; }

	/// <summary>Fill this: it scrolls.</summary>
	public Sandbox.UI.Panel Body { get; private set; }

	/// <summary>The footer's actions, right-aligned.</summary>
	public Sandbox.UI.Panel Footer { get; private set; }

	/// <summary>The header's tools, left of the close icon (icon buttons).</summary>
	public Sandbox.UI.Panel Tools { get; private set; }

	/// <summary>Opens an empty modal over the menu that <paramref name="anyPanel"/> is in.</summary>
	/// <param name="size">"m", "l" or "sheet".</param>
	public static SuperuserModal Open( Sandbox.UI.Panel anyPanel, string size, string title, string subtitle )
	{
		var layer = SuperuserLayer.Open( anyPanel, true );
		var modal = layer.AddChild( new SuperuserModal( size, title, subtitle ) );
		modal.Layer = layer;
		return modal;
	}

	public SuperuserModal( string size, string title, string subtitle )
	{
		AddClass( "superuser-modal" );
		AddClass( "size-" + size );

		var header = AddChild<Sandbox.UI.Panel>( "modal-header" );
		var titles = header.AddChild<Sandbox.UI.Panel>( "modal-titles" );
		titles.AddChild( new Sandbox.UI.Label( title ) ).AddClass( "modal-title" );
		if ( subtitle != "" ) titles.AddChild( new Sandbox.UI.Label( subtitle ) ).AddClass( "modal-subtitle" );
		Tools = header.AddChild<Sandbox.UI.Panel>( "modal-tools" );
		System.Action back = Close;
		header.AddChild( new SuperuserIconButton( "close", SuperuserLocale.Text( "Close" ), "Esc", back ) ).AddClass( "modal-close" );

		Body = AddChild<Sandbox.UI.Panel>( "modal-body superuser-scroll" );
		Footer = AddChild<Sandbox.UI.Panel>( "modal-footer" );
	}

	/// <summary>Adds a footer action; <paramref name="kind"/> as <see cref="SuperuserButton"/>.</summary>
	public SuperuserButton AddAction( string label, string kind, System.Action action )
	{
		return Footer.AddChild( new SuperuserButton( label, kind, action ) );
	}

	public void Close()
	{
		if ( Layer is not null && Layer.IsValid() ) Layer.Close();
	}

	/// <summary>Asks a yes/no question that can't be undone: Cancel, and a red confirm button.</summary>
	public static SuperuserModal Confirm( Sandbox.UI.Panel anyPanel, string title, string text, string confirmLabel, System.Action confirmed )
	{
		var modal = Open( anyPanel, "m", title, "" );
		modal.AddClass( "confirm" );
		modal.Body.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "modal-text" );
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action yes = () =>
		{
			modal.Close();
			confirmed();
		};
		modal.AddAction( confirmLabel, "destructive danger", yes );
		return modal;
	}
}

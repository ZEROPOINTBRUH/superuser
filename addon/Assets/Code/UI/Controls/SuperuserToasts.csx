/// <summary>
/// Quiet command and UI status feedback: inside the admin menu, routes directly into the main window's integrated
/// bottom status strip (never floating popup cards); outside the menu (e.g. the command bar while playing), shows a
/// single flat one-line status strip at the bottom centre that replaces any prior line and fades away quietly.
/// </summary>
public sealed class SuperuserToasts : Sandbox.UI.Panel
{
	const float Seconds = 3.5f;
	const float ErrorSeconds = 6f;
	const float ExitSeconds = 0.2f;

	List<Sandbox.UI.Panel> _toasts = new List<Sandbox.UI.Panel>();
	List<float> _until = new List<float>();

	/// <summary>
	/// Shows a status message for <paramref name="anyPanel"/>: in the menu's integrated status strip when inside a
	/// menu, else in a single quiet status strip on its layer root.
	/// </summary>
	/// <param name="kind">"info" (neutral), "ok" (green), "warn" (amber) or "error" (red): picks the icon colour.</param>
	/// <param name="actionLabel">Optional non-Undo action label (e.g. "Evidence"), or "" for none.</param>
	public static void Show( Sandbox.UI.Panel anyPanel, string text, string kind, string actionLabel, System.Action action )
	{
		ShowReplacing( anyPanel, "", text, kind, actionLabel, action );
	}

	/// <summary>As <see cref="Show"/>, replacing any previous status message cleanly.</summary>
	public static void ShowReplacing( Sandbox.UI.Panel anyPanel, string slot, string text, string kind, string actionLabel, System.Action action )
	{
		if ( anyPanel is null || !anyPanel.IsValid() ) return;
		var label = action is null ? "" : actionLabel ?? "";
		if ( label == "Undo" || label == SuperuserLocale.Text( "Undo" ) )
		{
			label = "";
			action = null;
		}
		var menuRoot = SuperuserMenuSections.Root( anyPanel );
		if ( menuRoot is not null && menuRoot.IsValid() && menuRoot.ShowStatus( text ?? "", kind ?? "info", label, action ) ) return;

		var root = SuperuserLayer.Host( anyPanel );
		if ( root is null || !root.IsValid() ) return;
		SuperuserToasts host = null;
		foreach ( var child in root.Children )
		{
			if ( child is SuperuserToasts found ) host = found;
		}
		if ( host is null ) host = root.AddChild( new SuperuserToasts() );
		host.ReplaceAll();
		host.Add( text ?? "", kind ?? "info", label, action );
	}

	void ReplaceAll()
	{
		for ( int i = 0; i < _toasts.Count; i++ ) Leave( _toasts[i] );
	}

	public SuperuserToasts()
	{
		AddClass( "superuser-toasts" );
	}

	static string IconFor( string kind )
	{
		if ( kind == "ok" ) return "check";
		if ( kind == "warn" || kind == "error" ) return "warning";
		return "superuser-mark";
	}

	Sandbox.UI.Panel Add( string text, string kind, string actionLabel, System.Action action )
	{
		var toast = AddChild<Sandbox.UI.Panel>( "superuser-toast" );
		toast.AddClass( kind );
		SuperuserIcons.Add( toast, IconFor( kind ) ).AddClass( "toast-icon" );
		toast.AddChild( new Sandbox.UI.Label( text ) ).AddClass( "toast-text" );
		if ( actionLabel != "" && action is not null )
		{
			System.Action run = () =>
			{
				action();
				Leave( toast );
			};
			var button = toast.AddChild( new SuperuserButton( actionLabel, "ghost", run ) );
			button.AddClass( "toast-action" );
		}

		_toasts.Add( toast );
		var duration = kind == "error" || kind == "warn" ? ErrorSeconds : Seconds;
		_until.Add( RealTime.Now + duration );
		return toast;
	}

	void Leave( Sandbox.UI.Panel toast )
	{
		var i = _toasts.IndexOf( toast );
		if ( i < 0 || toast.HasClass( "leaving" ) ) return;
		toast.AddClass( "leaving" );
		_until[i] = RealTime.Now + ExitSeconds;
	}

	public override void Tick()
	{
		base.Tick();
		for ( int i = _toasts.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now < _until[i] ) continue;
			if ( _toasts[i].HasClass( "leaving" ) )
			{
				_toasts[i].Delete( false );
				_toasts.RemoveAt( i );
				_until.RemoveAt( i );
			}
			else Leave( _toasts[i] );
		}
	}
}

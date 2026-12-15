/// <summary>
/// CAnticheat's options beyond the top bar: strikes and ban length, alerts, the exemptions every check honours (advanced
/// tuning folded), and export or import of the whole configuration as a named copy kept in the server's data folder.
/// </summary>
public sealed class CAnticheatOptionsPanel : Sandbox.UI.Panel
{
	SuperuserWindow _window;
	List<CAnticheatSettingGroup> _groups = new List<CAnticheatSettingGroup>();
	SuperuserTextField _name;
	Sandbox.UI.Label _hint;
	int _version = -1;

	public static CAnticheatOptionsPanel Open( Sandbox.UI.Panel anyPanel )
	{
		var window = new SuperuserWindow( SuperuserLocale.Text( "CAnticheat options" ), "superuser/windows/canticheat-options.json", 420, 360, 560, 600, true );
		window.StyleSheet.Load( CAnticheatUi.StyleSheet );
		window.AddClass( "canticheat" );
		var panel = window.Body.AddChild( new CAnticheatOptionsPanel( window ) );
		System.Action close = () => { window.Delete( true ); };
		window.AddClose( close );
		SuperuserMenuSections.Adopt( anyPanel, window );
		return panel;
	}

	CAnticheatOptionsPanel( SuperuserWindow window )
	{
		_window = window;
		AddClass( "ac-options" );
		var scroll = AddChild<Sandbox.UI.Panel>( "ac-scroll" );
		Group( scroll, "Strikes", true, "Each flag adds strikes; enough of them kick or ban whatever the check's action.",
			"canticheat.strikes.kick,canticheat.strikes.ban,canticheat.strikes.decay,canticheat.ban.minutes" );
		Group( scroll, "Alerts", true, "Staff holding canticheat.alerts get a chat line for each flag.", "canticheat.alerts" );
		Group( scroll, "Screenshots", true, "Ask the flagged player's machine for a screenshot when a flag is raised (off in dry run).", "canticheat.screenshot" );
		Group( scroll, "Exemptions", true, "No check looks at anyone listed here. Owners and holders of canticheat.exempt are always exempt.",
			"canticheat.exempt.groups,canticheat.exempt.players" );
		Group( scroll, "Advanced", false, "", "canticheat.alerts.seconds,canticheat.cooldown,canticheat.screenshot.seconds" );
		BuildCopies( scroll );
	}

	void Group( Sandbox.UI.Panel parent, string title, bool open, string tip, string keys )
	{
		var group = new CAnticheatSettingGroup( parent, title, open, tip );
		group.SetKeys( keys.Split( ',' ).ToList() );
		_groups.Add( group );
	}

	void BuildCopies( Sandbox.UI.Panel parent )
	{
		parent.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Export and import" ) ) ).AddClass( "ac-heading" );
		var row = parent.AddChild<Sandbox.UI.Panel>( "ac-copies" );
		_name = row.AddChild( new SuperuserTextField() );
		_name.AddClass( "superuser-field" );
		_name.Placeholder = SuperuserLocale.Text( "Name, e.g. weekend" );
		_name.MaxLength = 32;
		System.Action save = () => { Copy( "save" ); };
		System.Action load = () => { Copy( "load" ); };
		row.AddChild( new SuperuserButton( SuperuserLocale.Text( "Export" ), "secondary", save ) ).Tooltip = SuperuserLocale.Text( "Saves every CAnticheat setting under this name in the server's data folder." );
		row.AddChild( new SuperuserButton( SuperuserLocale.Text( "Import" ), "secondary", load ) ).Tooltip = SuperuserLocale.Text( "Puts back every CAnticheat setting saved under this name (Undo restores the current ones)." );
		_hint = parent.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Copies stay on the server; they never travel with the addon." ) ) );
		_hint.AddClass( "ac-blind" );
	}

	void Copy( string verb )
	{
		var name = (_name.Text ?? "").Trim().ToLowerInvariant();
		if ( !SuperuserKey.IsValid( name ) || name.Contains( "." ) )
		{
			_hint.Text = "A name is one word of letters, digits, - or _, starting with a letter.";
			_hint.AddClass( "warn" );
			return;
		}

		_hint.RemoveClass( "warn" );
		_hint.Text = "Copies stay on the server; they never travel with the addon.";
		var undo = verb == "load" ? "preset load canticheat previous" : "";
		var done = verb == "load" ? "CAnticheat settings imported from " + name : "CAnticheat settings exported as " + name;
		SuperuserMenuSections.Change( this, $"preset {verb} canticheat {name}", done, undo );
	}

	public void Front()
	{
		var parent = _window.Parent;
		if ( parent is not null ) parent.SetChildIndex( _window, parent.ChildrenCount - 1 );
	}

	public override void Tick()
	{
		base.Tick();
		var data = SuperuserMenuSections.Data( this );
		if ( data.Version() == _version ) return;
		_version = data.Version();
		for ( int i = 0; i < _groups.Count; i++ ) _groups[i].Refresh( data );
	}
}

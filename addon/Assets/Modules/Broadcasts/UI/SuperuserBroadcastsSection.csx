/// <summary>Edit the rotating lines kept in the module file, and say what they do.</summary>
public sealed class SuperuserBroadcastsSection : SuperuserMenuSection
{
	SuperuserTextField _lines;
	Sandbox.UI.Label _timing;
	Sandbox.UI.Label _status;
	string _seen = "";
	int _settingsVersion = -1;

	public override string Id() => "broadcasts";
	public override string Title() => SuperuserLocale.Text( "Broadcasts" );
	public override string Icon() => "megaphone";
	public override int Order() => 74;
	public override string Permission() => SuperuserBroadcastsModule.Manage;
	public override string Module() => "broadcasts";

	public override void Build( Sandbox.UI.Panel body )
	{
		var section = body.AddChild( new SuperuserPropertySection( "Rotating lines", true ) );
		section.SetTip( SuperuserLocale.Text( "A line from this list is sent in chat on a timer. The join welcome is a separate line in Settings." ) );
		section.Content.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "Each row is one message. The server sends the next row to everyone, then starts again at the top. An empty list sends nothing." ) ) ).AddClass( "menu-note" );
		section.Content.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "In a line, {player} or {name} is that player's name, {map} is the map, and {hostname} is the server name. The join welcome in Settings uses the same tokens." ) ) ).AddClass( "menu-note" );
		_timing = section.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_timing.AddClass( "menu-note" );
		_lines = section.Content.AddChild( new SuperuserTextField() );
		_lines.Multiline = true;
		_lines.MaxLength = 4000;
		_lines.Placeholder = SuperuserLocale.Text( "Welcome to {hostname}.\nYou are on {map}." );
		_lines.Style.MinHeight = Sandbox.UI.Length.Pixels( 160f );
		System.Action save = Save;
		section.Content.AddChild( new SuperuserButton( SuperuserLocale.Text( "Save lines" ), "primary", save ) );
		_status = section.Content.AddChild( new Sandbox.UI.Label( "" ) );
		_status.AddClass( "row-hint" );
	}

	public override void Update()
	{
		var data = SuperuserMenuSections.Data( _lines );
		if ( data.SettingsVersion != _settingsVersion )
		{
			_settingsVersion = data.SettingsVersion;
			var interval = Setting( data, "broadcasts.interval" );
			var center = Setting( data, "broadcasts.center" );
			_timing.Text = SuperuserLocale.Text( "Seconds between lines" ) + ": " + (interval == "" ? "120" : interval)
				+ ". " + SuperuserLocale.Text( "Center-screen seconds" ) + ": " + (center == "" ? "0" : center)
				+ ". " + SuperuserLocale.Text( "0 keeps the line in chat only. Change both under Settings, group Broadcasts." );
		}

		var net = SuperuserBroadcastsNet.Find( Game.ActiveScene );
		if ( net is null ) return;
		var body = net.Body ?? "";
		if ( body != _seen && (_lines.Text ?? "") == _seen )
		{
			_seen = body;
			_lines.Text = body;
		}
	}

	static string Setting( SuperuserMenuData data, string key )
	{
		foreach ( var setting in data.Settings() )
			if ( setting.Key == key ) return setting.Value ?? "";
		return "";
	}

	void Save()
	{
		var rows = (_lines.Text ?? "").Replace( "\r", "" ).Split( '\n' );
		var items = new JsonArray();
		for ( int i = 0; i < rows.Length && i < 32; i++ )
			if ( rows[i].Trim() != "" ) items.Add( JsonValue.Create( rows[i].Trim() ) );
		var root = new JsonObject();
		root["lines"] = items;
		var net = SuperuserBroadcastsNet.Find( Game.ActiveScene );
		if ( net is null )
		{
			_status.Text = SuperuserLocale.Text( "Broadcasts isn't running." );
			return;
		}

		net.AskSave( root.ToJsonString() );
		_seen = _lines.Text ?? "";
		_status.Text = SuperuserLocale.Text( "Saved. The next line goes out on the timer." );
	}
}

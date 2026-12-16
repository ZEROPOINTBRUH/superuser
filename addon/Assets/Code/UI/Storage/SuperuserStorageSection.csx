/// <summary>Server storage for owners. Only a conversion in progress needs another status request.</summary>
public sealed class SuperuserStorageSection : SuperuserMenuSection
{
	const string StatusCommand = "storage status";
	const string ConvertCommand = "storage convert";
	const string FlushCommand = "storage flush";
	const string CrashRisk = "A crash can lose up to 45 seconds of changes. A clean shutdown saves all pending changes.";
	const float PollSeconds = 1f;
	const float ReplySeconds = 15f;
	const float WriteSeconds = 120f;

	Sandbox.UI.Panel _body;
	Sandbox.UI.Label _title;
	Sandbox.UI.Label _description;
	Sandbox.UI.Label _message;
	Sandbox.UI.Panel _details;
	Sandbox.UI.Label _actionTitle;
	Sandbox.UI.Label _filesTitle;
	SuperuserButton _refresh;
	SuperuserButton _action;
	SuperuserModal _dialog;
	SuperuserMenuResult _pending;
	string _mode = "";
	float _nextPoll;

	public override string Id() => "storage";
	public override string Title() => SuperuserLocale.Text( "Storage" );
	public override string Icon() => "save";
	public override int Order() => 55;
	public override string Permission() => SuperuserPermissions.StorageManage;
	public override float PopWidth() => 600f;
	public override float PopHeight() => 440f;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		body.StyleSheet.Load( "/Code/UI/Storage/SuperuserStorage.scss" );
		body.AddClass( "superuser-scroll" );
		var header = body.AddChild<Sandbox.UI.Panel>( "storage-line" );
		_title = Label( header, "Server storage", "storage-title" );
		System.Action refresh = Refresh;
		_refresh = header.AddChild( new SuperuserButton( SuperuserLocale.Text( "Refresh" ), "ghost", refresh ) );
		_message = Label( body, "", "storage-message" );
		_description = Label( body, "", "storage-copy" );

		_details = body.AddChild<Sandbox.UI.Panel>( "storage-details" );
		var summary = _details.AddChild<Sandbox.UI.Panel>( "storage-summary" );
		var actions = summary.AddChild<Sandbox.UI.Panel>( "storage-line" );
		_actionTitle = Label( actions, "", "storage-title" );
		System.Action act = Act;
		_action = actions.AddChild( new SuperuserButton( "", "primary", act ) );
		Label( summary, "Sharded storage keeps changes in RAM. Every 45 seconds it saves only the files that changed, reducing disk writes on busy servers.", "storage-copy" );
		Label( summary, CrashRisk, "storage-risk" );

		_filesTitle = Label( _details, "", "storage-title" );
		FileRow( "Server settings", "superuser/config.json" );
		FileRow( "Player records", "superuser/players/" ).AddClass( "alt" );
		FileRow( "Audit logs", "superuser/logs/" );
	}

	static Sandbox.UI.Label Label( Sandbox.UI.Panel parent, string text, string style )
	{
		var label = parent.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( text ) ) );
		label.AddClass( style );
		return label;
	}

	Sandbox.UI.Panel FileRow( string title, string path )
	{
		var row = _details.AddChild<Sandbox.UI.Panel>( "storage-file" );
		Label( row, title, "storage-name" );
		row.AddChild( new Sandbox.UI.Label( path ) ).AddClass( "storage-path" );
		return row;
	}

	public override void Shown()
	{
		if ( _pending is null ) Refresh();
	}

	public override void Hidden()
	{
		// The confirmation lives on the menu root, outside the section withdrawn on loss of ownership.
		if ( _dialog is not null ) _dialog.Close();
	}

	void Refresh()
	{
		Run( StatusCommand, "Checking server storage..." );
	}

	void Act()
	{
		if ( _mode == "sharded" )
		{
			Run( FlushCommand, "Saving pending changes..." );
			return;
		}
		if ( _mode != "legacy" || _dialog is not null ) return;
		var modal = SuperuserModal.Open( _body, "m", SuperuserLocale.Text( "Convert to sharded storage?" ), "" );
		_dialog = modal;
		System.Action closed = () => { _dialog = null; };
		modal.Layer.Closed = closed;
		Label( modal.Body, "The server switches to the new files without a restart. Large histories may take some time to copy.", "modal-text" );
		Label( modal.Body, "The legacy files stay on disk for offline recovery. They won't include changes made after conversion.", "modal-text" );
		Label( modal.Body, CrashRisk, "modal-text" );
		System.Action cancel = modal.Close;
		modal.AddAction( SuperuserLocale.Text( "Cancel" ), "secondary", cancel );
		System.Action convert = () =>
		{
			modal.Close();
			Run( ConvertCommand, "Converting server data..." );
		};
		modal.AddAction( SuperuserLocale.Text( "Convert" ), "primary", convert ).Tooltip = "/" + ConvertCommand;
	}

	void Run( string command, string progress )
	{
		var data = SuperuserMenuSections.Data( _body );
		if ( _pending is not null || !data.IsOwner() ) return;
		var id = data.Run( command );
		_pending = data.Result( id );
		if ( _pending is null ) Show( "", SuperuserLocale.Text( "Couldn't send request." ), "error" );
		else if ( _mode != "converting" ) Show( _mode, SuperuserLocale.Text( progress ), "pending" );
	}

	public override void Update()
	{
		if ( _pending is null )
		{
			if ( _mode == "converting" && RealTime.Now >= _nextPoll ) Refresh();
			return;
		}
		var result = _pending;
		if ( result.State == "pending" )
		{
			var timeout = result.Command == StatusCommand ? ReplySeconds : WriteSeconds;
			if ( RealTime.Now - result.AskedAt < timeout ) return;
			_pending = null;
			Show( "", SuperuserLocale.Text( "No reply from the server. Refresh to check the current storage mode." ), "error" );
			return;
		}
		_pending = null;
		Answer( result );
	}

	void Answer( SuperuserMenuResult result )
	{
		var text = result.Text;
		var status = result.Command == StatusCommand;
		if ( result.State != "ok" )
		{
			var mode = status ? "" : _mode;
			if ( status && text.StartsWith( "Conversion failed: " ) ) mode = "legacy";
			Show( mode, text != "" ? text : SuperuserLocale.Text( "The server refused it." ), "error" );
			return;
		}
		if ( text == "converting" )
		{
			_nextPoll = RealTime.Now + PollSeconds;
			if ( _mode != "converting" ) Show( "converting", SuperuserLocale.Text( "Copying server data. Large histories may take some time." ), "pending" );
			return;
		}
		if ( !status )
		{
			Show( "sharded", text, "ok" );
			return;
		}
		if ( text != "legacy" && text != "sharded" && text != "custom" && text != "session" )
		{
			Show( "", SuperuserLocale.Text( "The server returned an unknown storage mode." ), "error" );
			return;
		}
		var converted = _mode == "converting" && text == "sharded";
		Show( text, converted ? SuperuserLocale.Text( "Conversion complete." ) : "", "ok" );
	}

	void Show( string mode, string message, string tone )
	{
		_mode = mode;
		var busy = tone == "pending";
		_refresh.SetEnabled( !busy, message );
		if ( !busy ) _refresh.Tooltip = "/" + StatusCommand;
		_message.Text = message;
		_message.SetClass( "hidden", message == "" );
		_message.SetClass( "pending", busy );
		_message.SetClass( "error", tone == "error" );
		_title.Text = SuperuserLocale.Text( ModeTitle( mode ) );
		_description.Text = SuperuserLocale.Text( Description( mode ) );
		_description.SetClass( "hidden", _description.Text == "" );

		var sharded = mode == "sharded";
		_details.SetClass( "hidden", !sharded && mode != "legacy" && mode != "converting" );
		_actionTitle.Text = SuperuserLocale.Text( sharded ? "Save pending changes now" : "Switch to sharded storage" );
		_action.Text = SuperuserLocale.Text( sharded ? "Flush" : "Convert" );
		_action.SetEnabled( !busy, message );
		if ( !busy ) _action.Tooltip = "/" + (sharded ? FlushCommand : ConvertCommand);
		_filesTitle.Text = SuperuserLocale.Text( sharded ? "Server files" : "Server files after conversion" );
	}

	static string ModeTitle( string mode )
	{
		if ( mode == "legacy" ) return "Legacy storage";
		if ( mode == "sharded" ) return "Sharded storage";
		if ( mode == "converting" ) return "Converting to sharded storage";
		if ( mode == "custom" ) return "Custom storage";
		if ( mode == "session" ) return "Session storage";
		return "Server storage";
	}

	static string Description( string mode )
	{
		if ( mode == "legacy" ) return "The server saves each change to disk immediately. You can keep using this format.";
		if ( mode == "custom" ) return "A custom provider manages this server's data. Conversion and manual saves are unavailable here.";
		if ( mode == "session" ) return "Data stays in memory for this session only. The server won't write to the new host's disk.";
		return "";
	}
}

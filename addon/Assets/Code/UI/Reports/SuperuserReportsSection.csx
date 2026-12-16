/// <summary>Open reports, the same queue Home shows, on its own rail entry.</summary>
public sealed class SuperuserReportsSection : SuperuserMenuSection
{
	Sandbox.UI.Panel _body;
	SuperuserHomeReports _queue;
	Sandbox.UI.Label _empty;
	int _version = -1;

	public override string Id() => "reports";
	public override string Title() => SuperuserLocale.Text( "Reports" );
	public override string Icon() => "flag";
	public override int Order() => 18;
	public override string Permission() => SuperuserPermissions.ReportsRead;

	public override void Build( Sandbox.UI.Panel body )
	{
		_body = body;
		var section = body.AddChild( new SuperuserPropertySection( "Open reports", true ) );
		_empty = section.Content.AddChild( new Sandbox.UI.Label( SuperuserLocale.Text( "No open reports." ) ) );
		_empty.AddClass( "menu-note" );
		_queue = section.Content.AddChild( new SuperuserHomeReports() );
	}

	public override void Update()
	{
		if ( _body is null || _queue is null ) return;
		var data = SuperuserMenuSections.Data( _body );
		if ( data.Version() != _version )
		{
			_version = data.Version();
			_queue.Refresh( data );
		}
		_queue.TickTimes();
		_empty.SetClass( "hidden", !_queue.HasClass( "hidden" ) );
	}
}

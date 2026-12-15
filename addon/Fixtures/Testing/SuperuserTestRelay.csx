/// <summary>
/// Dev-only (outside Assets/, never shipped): lets a test on the host make a joined player's own machine run a
/// Superuser command through the real network path, and report what that machine heard back.
/// </summary>
public sealed class SuperuserTestRelay : Component
{
	/// <summary>The host asks the player named <c>name</c> to run <c>line</c> as themself.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Do( string name, string line )
	{
		if ( Networking.IsHost || Connection.Local is null || Connection.Local.DisplayName != name ) return;
		Superuser.Run( Connection.Local, line );
	}

	/// <summary>The host asks the player named <c>name</c> what they heard; they answer with <see cref="Report"/>.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Ask( string name, string question )
	{
		if ( Networking.IsHost || Connection.Local is null || Connection.Local.DisplayName != name ) return;
		var host = SuperuserHost.Find( Scene );
		var answers = host is null ? "no host" : string.Join( " | ", host.Client.Answers() );
		var muted = new List<string>();
		foreach ( var connection in Connection.All )
			if ( SandboxVoice.IsMuted( connection.SteamId ) ) muted.Add( connection.DisplayName );
		var catalog = host is null ? "" : host.Client.Catalog;
		Report( $"{question}: answers=[{answers}] muted=[{string.Join( ",", muted )}] catalog={catalog.Length} ranks={host?.Ranks} gagged={host?.Gagged}" );
	}

	/// <summary>
	/// The host asks the player named <c>name</c> to use their screenshot client: "take" (arg: Steam ID), "fetch" /
	/// "delete" (arg: id), "list" (arg: Steam ID or ""), "view" (arg: Steam ID, opens the viewer) or "state" (arg: id);
	/// they answer with <see cref="Report"/>, with what their last capture cost.
	/// </summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Shots( string name, string action, string arg )
	{
		if ( Networking.IsHost || Connection.Local is null || Connection.Local.DisplayName != name ) return;
		var host = SuperuserHost.Find( Scene );
		var shots = host.Shots;
		if ( action == "take" ) shots.Take( host, arg, "relay" );
		else if ( action == "fetch" ) shots.Fetch( host, arg );
		else if ( action == "delete" ) shots.Delete( arg );
		else if ( action == "list" ) shots.Browse( host, arg, 1 );
		else if ( action == "view" ) SuperuserScreenshotScreen.Show( Scene, arg, "" );
		var record = shots.Record( arg );
		var picture = shots.Picture( arg );
		Report( $"shots {action} {arg}: record={(record is null ? "none" : record.Status)} image={(picture is null ? "none" : picture.Width + "x" + picture.Height)}"
			+ $" problem='{shots.Problem( arg )}' refused='{shots.Refused( arg )}' pending='{shots.Pending( arg )}' listed={shots.Listed( arg ).Count}/{shots.ListedTotal( arg )}"
			+ $" version={shots.Version} capture='{shots.CaptureTimings}'" );
	}

	[Rpc.Host]
	public void Report( string text )
	{
		Log.Info( $"[relay {Rpc.Caller?.DisplayName}] {text}" );
	}
}

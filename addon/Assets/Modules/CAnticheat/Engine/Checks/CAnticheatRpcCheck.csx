/// <summary>Host requests from one player faster than the configured budget.</summary>
public sealed class CAnticheatRpcCheck : CAnticheatCheck
{
	const double Window = 10;
	CAnticheatRate _rate = new CAnticheatRate();

	public override string Id() => "rpc";
	public override string Title() => "Request flood";
	public override string Description() => "Too many Superuser requests from one player in a short time.";
	public override string DefaultAction() => "log";

	public override void Define()
	{
		Setting( "limit", "integer", "Requests per 10 s", "Host requests from one player in 10 seconds before a flag.", 5, 400, "80", "40", "20", false );
	}

	public override void OnRequest( Connection player )
	{
		if ( player is null || !Watching( player ) ) return;
		var count = _rate.Hit( player.Id.ToString(), RealTime.Now, Window );
		var limit = (int)Number( "limit" );
		if ( count > limit ) Flag( player, $"{count} requests in {Window} s (limit {limit})" );
	}

	public override void OnLeave( Connection player )
	{
		if ( player is not null ) _rate.Forget( player.Id.ToString() );
	}
}

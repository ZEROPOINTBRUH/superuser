/// <summary>
/// Floods: one player sending commands, spawning or using tools faster than anyone plays, counted per connection over
/// the last 10 seconds. Blocking stops the spawn or tool use and keeps stopping that kind for a while.
/// </summary>
public sealed class CAnticheatFloodsCheck : CAnticheatCheck
{
	const double Window = 10;

	CAnticheatRate _rate = new CAnticheatRate();
	Dictionary<string, double> _blockedUntil = new Dictionary<string, double>();

	public override string Id() => "floods";
	public override string Title() => "Floods";
	public override string Description() => "Too many commands, spawns or tool uses from one player in a short time: spam that lags the server or buries everyone else's work.";

	public override void Define()
	{
		Setting( "requests", "integer", "Commands per 10 s", "Superuser commands from one player in 10 seconds before a flag.", 2, 200, "40", "25", "15", false );
		Setting( "spawns", "integer", "Spawns per 10 s", "Things one player spawns in 10 seconds before a flag.", 2, 200, "60", "40", "25", false );
		Setting( "tools", "integer", "Tool uses per 10 s", "Tool actions by one player in 10 seconds before a flag.", 2, 400, "100", "60", "40", false );
		Setting( "hold", "integer", "Seconds a block holds", "After a blocking flag, that kind stays blocked for the player this long.", 1, 120, "5", "10", "20", true );
	}

	public override void OnRequest( Connection player )
	{
		Count( player, "request", "requests", "commands" );
	}

	public override void OnSpawn( Connection player )
	{
		if ( Count( player, "spawn", "spawns", "spawns" ) ) Superuser.Cancel();
	}

	public override void OnTool( Connection player, GameObject tool )
	{
		if ( Count( player, "tool", "tools", "tool uses" ) ) Superuser.Cancel();
	}

	// Counts one event; true when it is to be stopped (over the limit with a blocking action, or still held)
	bool Count( Connection player, string kind, string setting, string words )
	{
		if ( player is null || !Watching( player ) ) return false;
		var key = player.Id.ToString() + "|" + kind;
		var now = RealTime.Now;
		var count = _rate.Hit( key, now, Window );
		var held = _blockedUntil.ContainsKey( key ) && now < _blockedUntil[key];
		var limit = (int)Number( setting );
		if ( count <= limit ) return held;
		var block = Flag( player, $"{count} {words} in {Window} s (limit {limit})" );
		if ( block ) _blockedUntil[key] = now + Number( "hold" );
		return block || held;
	}

	public override void OnLeave( Connection player )
	{
		var id = player.Id.ToString();
		foreach ( var kind in new List<string> { "request", "spawn", "tool" } )
		{
			_rate.Forget( id + "|" + kind );
			_blockedUntil.Remove( id + "|" + kind );
		}
	}
}

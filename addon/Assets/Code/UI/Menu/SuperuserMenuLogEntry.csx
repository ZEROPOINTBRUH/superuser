/// <summary>
/// One line of a log the Logs section shows: an audit entry (a command someone ran and how it ended) or a server event
/// (a connection, a kill, a spawn, a tool use). Plain data, filled by the menu's data provider.
/// </summary>
public sealed class SuperuserMenuLogEntry
{
	/// <summary>Unique within its log (an audit entry's request id).</summary>
	public string Id { get; set; } = "";

	/// <summary>When it happened (UTC ticks).</summary>
	public long AtTicks { get; set; }

	/// <summary>Who did it: Steam ID ("" for the server console) and name.</summary>
	public string ActorSteamId { get; set; } = "";
	public string ActorName { get; set; } = "";

	/// <summary>Who or what it was done to: a player's Steam ID and name, or only a name for a thing ("models/crate.vmdl").</summary>
	public string TargetSteamId { get; set; } = "";
	public string TargetName { get; set; } = "";

	/// <summary>Audit: the command's key ("ban"); events: "".</summary>
	public string Command { get; set; } = "";

	/// <summary>Audit: the command's arguments as logged ("1d ban evasion"); events: what happened ("killed with the pistol").</summary>
	public string Text { get; set; } = "";

	/// <summary>
	/// Audit: how it ended, one of success, nochange, invalid, denied, notfound, unsupported, cancelled, failed,
	/// conflict, storage; "" while unknown (only the intent was written: it may or may not have happened). Events: "".
	/// </summary>
	public string Outcome { get; set; } = "";

	/// <summary>Audit: the reply its caller got; may be "".</summary>
	public string Message { get; set; } = "";
}

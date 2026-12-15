/// <summary>One staff action or server event, as the menu lists it. Plain data, kept in <see cref="SuperuserMenuData"/> by its feed.</summary>
public sealed class SuperuserMenuActivity
{
	/// <summary>When it happened (UTC ticks).</summary>
	public long AtTicks { get; set; }

	/// <summary>Who did it ("Hoar", or "Server").</summary>
	public string Actor { get; set; } = "";

	/// <summary>Their SteamID (for the avatar); "" for the server.</summary>
	public string ActorSteamId { get; set; } = "";

	/// <summary>What happened, one line ("kicked Ralph: afk").</summary>
	public string Text { get; set; } = "";

	/// <summary>The command it ran ("/kick Ralph afk"); "" for an event.</summary>
	public string Command { get; set; } = "";

	/// <summary>"ok", "failed" or "" (an event).</summary>
	public string Outcome { get; set; } = "";
}

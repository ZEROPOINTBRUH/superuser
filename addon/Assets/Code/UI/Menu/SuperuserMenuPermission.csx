/// <summary>
/// One permission key the server knows (Superuser's own and every running module's), from the "permissions" list;
/// asked for one rank, with what that rank does with it. Plain data, answered in <see cref="SuperuserMenuPage"/>s.
/// </summary>
public sealed class SuperuserMenuPermission
{
	/// <summary>The exact key ("admin.players.ban").</summary>
	public string Key { get; set; } = "";

	/// <summary>One sentence: what it lets a player do.</summary>
	public string Description { get; set; } = "";

	/// <summary>The module that registered it; "" for Superuser's own.</summary>
	public string Module { get; set; } = "";

	/// <summary>Group label from the host ("Players", "Chat").</summary>
	public string Category { get; set; } = "";

	/// <summary>Short title from the host, when it has one.</summary>
	public string Title { get; set; } = "";

	/// <summary>
	/// For the rank asked about: "allow" or "deny" set on the rank itself, "allow:&lt;rank&gt;" or "deny:&lt;rank&gt;"
	/// through a rank it inherits (a deny anywhere wins), "" when nothing grants it.
	/// </summary>
	public string Effect { get; set; } = "";
}

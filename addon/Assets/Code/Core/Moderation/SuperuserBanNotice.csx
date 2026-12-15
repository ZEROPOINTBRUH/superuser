/// <summary>
/// The text a banned player is turned away with (the ban screen): how long and why, the punishment ID to quote, and
/// how to appeal (the server's appeal setting: a link or a sentence; empty for none). A player kept out by an IP ban
/// made against another account is told only that the address is banned: never whose ban it is, nor its reason
/// (reasons often name people).
/// </summary>
public static class SuperuserBanNotice
{
	public static string Text( SuperuserModerationRecord ban, string appeal, bool byAddress )
	{
		var until = ban.Expires == 0 ? "permanently" : "until " + SuperuserUtc.Text( ban.Expires );
		var head = byAddress ? $"Your network address is banned {until}." : $"You are banned {until}: {ban.Reason}";
		var how = (appeal ?? "").Trim();
		var tail = how == "" ? "Quote it if you contact staff." : $"Appeal: {how} (quote the ID).";
		return $"{head}\nPunishment ID: {ban.ShortId}\n{tail}";
	}
}

/// <summary>
/// The text a banned player is turned away with (the ban screen): how long and why, the punishment ID to quote, and
/// how to appeal (the server's appeal setting: a link or a sentence; empty for none). A player kept out by an IP ban
/// made against another account is told only that the address is banned: never whose ban it is, nor its reason
/// (reasons often name people).
/// </summary>
public static class SuperuserBanNotice
{
	public static string Text( SuperuserModerationRecord ban, string appeal, bool byAddress ) => Text( ban, appeal, byAddress, "" );

	/// <summary>
	/// <paramref name="template"/> may use {reason} {until} {id} {appeal}. Empty keeps the built-in sentences.
	/// An address ban never includes the other account's reason.
	/// </summary>
	public static string Text( SuperuserModerationRecord ban, string appeal, bool byAddress, string template )
	{
		var until = ban.Expires == 0 ? "permanently" : "until " + SuperuserUtc.Text( ban.Expires );
		var how = (appeal ?? "").Trim();
		var custom = (template ?? "").Trim();
		if ( custom != "" && !byAddress )
			return custom.Replace( "{reason}", ban.Reason ?? "" ).Replace( "{until}", until ).Replace( "{id}", ban.ShortId ?? "" ).Replace( "{appeal}", how );
		var head = byAddress ? $"Your network address is banned {until}." : $"You are banned {until}: {ban.Reason}";
		var tail = how == "" ? "Quote it if you contact staff." : $"Appeal: {how} (quote the ID).";
		return $"{head}\nPunishment ID: {ban.ShortId}\n{tail}";
	}
}

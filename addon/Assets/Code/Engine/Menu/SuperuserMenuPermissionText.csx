/// <summary>One sentence for each of Superuser's own permission keys, for picking one to grant; modules' keys have none.</summary>
public static class SuperuserMenuPermissionText
{
	public static string Describe( string key )
	{
		string name = key ?? "";
		switch ( name )
		{
			case "admin.help": return "List your commands and read their help.";
			case "admin.results.own": return "See the results of your own commands.";
			case "admin.players.kick": return "Remove a player from the server.";
			case "admin.players.warn": return "Warn a player; warnings add up to the escalation rules.";
			case "admin.players.note": return "Leave staff notes on players.";
			case "admin.players.gag": return "Stop a player's voice and drop their public chat.";
			case "admin.players.ungag": return "Lift a player's gag.";
			case "admin.players.ban": return "Ban players, online or not.";
			case "admin.players.unban": return "Lift bans.";
			case "admin.players.history": return "Read players' moderation history and notes.";
			case "admin.players.ip": return "See the addresses players connect from.";
			case "admin.players.report": return "Report a player to staff.";
			case "admin.reports.read": return "Read player reports.";
			case "admin.reports.handle": return "Claim and resolve player reports.";
			case "admin.limits.bypass": return "Give bans and gags longer than the rank's limits.";
			case "admin.evasion.review": return "Review ban evasion alerts.";
			case "admin.evasion.bypass": return "Never be scored for ban evasion.";
			case "admin.chat.read": return "Read the chat log.";
			case "admin.audit.read": return "Read every staff action in the audit log, and staff notices.";
			case "admin.permissions.explain": return "See ranks and explain why a player has a permission.";
			case "admin.security.manage": return "Change security settings.";
			case "admin.settings.edit": return "Change every server setting.";
			case "admin.prefixes.manage": return "Manage name prefixes.";
			case "admin.ranks.manage": return "Give and take ranks below your own.";
			case "admin.modules.manage": return "Turn modules on and off.";
		}

		return name.StartsWith( "admin.settings." ) ? "Change the server setting " + name.Substring( "admin.settings.".Length ) + "." : "";
	}
}

/// <summary>
/// Every permission key Superuser itself uses, in one place: commands, the menu and the host checks name these
/// constants, never string literals. Modules register their own keys under their module id.
/// </summary>
public static class SuperuserPermissions
{
	public const string Help = "admin.help";
	public const string ResultsOwn = "admin.results.own";

	public const string Kick = "admin.players.kick";
	public const string Warn = "admin.players.warn";

	/// <summary>Remove a warning (its points stop counting); the record stays in the player's history.</summary>
	public const string Unwarn = "admin.players.unwarn";
	public const string Note = "admin.players.note";
	public const string Gag = "admin.players.gag";
	public const string Ungag = "admin.players.ungag";
	public const string Ban = "admin.players.ban";
	public const string Unban = "admin.players.unban";

	/// <summary>Lift only bans the caller made themself (<see cref="Unban"/> lifts any).</summary>
	public const string UnbanOwn = "admin.players.unban.own";

	/// <summary>Ban the player's network address too (IP ban, dedicated servers); <see cref="Ban"/> is needed as well.</summary>
	public const string BanIp = "admin.players.banip";

	/// <summary>Change any punishment's length or reason (the kind's own key, e.g. ban, is needed too).</summary>
	public const string Amend = "admin.players.amend";

	/// <summary>Change the length or reason of punishments the caller made themself.</summary>
	public const string AmendOwn = "admin.players.amend.own";

	public const string History = "admin.players.history";

	/// <summary>Undo every moderation action of one staff member over a period; owners only (no group has it by default).</summary>
	public const string Rollback = "admin.staff.rollback";

	/// <summary>Apply a punishment template (its next ladder step); the step's own key (kick, warn, ban, gag) is needed too.</summary>
	public const string Punish = "admin.players.punish";

	/// <summary>Change the punishment rules: rank limits, warning-points expiry and escalation; owners only (no group has it by default).</summary>
	public const string PunishmentManage = "admin.punishment.manage";

	/// <summary>Ask a player's machine for a screenshot of their view, and see and save the kept ones; moderators by default.</summary>
	public const string Screenshot = "admin.players.screenshot";

	/// <summary>
	/// Vanish (hidden from players who don't hold it), and see staff who vanished; moderators by default.
	/// </summary>
	public const string Vanish = "admin.vanish";
	/// <summary>See players' IP addresses (dedicated servers) in their profile.</summary>
	public const string Ip = "admin.players.ip";

	/// <summary>See the players lists and profiles (who is online, recently left, a player's profile); moderators by default.</summary>
	public const string PlayersView = "admin.players.view";

	/// <summary>A player files a report about another player.</summary>
	public const string Report = "admin.players.report";
	public const string ReportsRead = "admin.reports.read";
	public const string ReportsHandle = "admin.reports.handle";

	/// <summary>Use punishment lengths past the caller's rank limits.</summary>
	public const string LimitsBypass = "admin.limits.bypass";
	public const string EvasionReview = "admin.evasion.review";

	/// <summary>Never scored for ban evasion (shared households, staff test accounts); no group has it by default.</summary>
	public const string EvasionBypass = "admin.evasion.bypass";

	public const string ChatRead = "admin.chat.read";
	public const string AuditRead = "admin.audit.read";
	public const string PermissionsExplain = "admin.permissions.explain";
	public const string SecurityManage = "admin.security.manage";

	/// <summary>Change every setting (the game's and the modules'); one setting alone is <see cref="Setting"/>.</summary>
	public const string SettingsEdit = "admin.settings.edit";

	/// <summary>Save, load and delete modules' setting presets; owners only (no group has it by default).</summary>
	public const string SettingsPresets = "admin.settings.presets";

	const string SettingPrefix = "admin.settings.";

	/// <summary>Set a player's rank (groups); admins by default.</summary>
	public const string RanksManage = "admin.ranks.manage";

	/// <summary>Turn modules on and off; owners only (no group has it by default).</summary>
	public const string ModulesManage = "admin.modules.manage";

	/// <summary>See the installed modules and why any isn't running; admins by default.</summary>
	public const string ModulesView = "admin.modules.view";

	/// <summary>Create, change and delete ranks and direct entries; owners only (no group has it by default).</summary>
	public const string RanksDefine = "admin.ranks.define";

	/// <summary>Set how long the audit log is kept and export it; owners only (no group has it by default).</summary>
	public const string AuditManage = "admin.audit.manage";
	public const string StorageManage = "admin.storage.manage";

	/// <summary>All of the above, for registering them with the resolver.</summary>
	public static List<string> All() => new List<string>
	{
		Help, ResultsOwn, Kick, Warn, Unwarn, Note, Gag, Ungag, Ban, Unban, UnbanOwn, BanIp, Amend, AmendOwn, History, Screenshot, Ip, PlayersView, Punish, PunishmentManage,
		Rollback, Report, ReportsRead, ReportsHandle,
		LimitsBypass, EvasionReview, EvasionBypass, ChatRead, AuditRead, PermissionsExplain, SecurityManage, SettingsEdit, SettingsPresets,
		RanksManage, ModulesManage, ModulesView, Vanish, RanksDefine, AuditManage, StorageManage,
	};

	/// <summary>
	/// The keys that make a player staff (the admin menu is built and fed for them): every key above except what every
	/// player may hold (help, their own results, reporting, the evasion bypass). Module keys count only when a module
	/// uses one for a menu list.
	/// </summary>
	public static List<string> Staff() => new List<string>
	{
		Kick, Warn, Unwarn, Note, Gag, Ungag, Ban, Unban, UnbanOwn, BanIp, Amend, AmendOwn, History, Screenshot, Ip, PlayersView,
		Punish, PunishmentManage, Rollback, ReportsRead, ReportsHandle, LimitsBypass, EvasionReview, ChatRead, AuditRead,
		PermissionsExplain, SecurityManage, SettingsEdit, SettingsPresets, RanksManage, ModulesManage, ModulesView, Vanish,
		RanksDefine, AuditManage, StorageManage,
	};

	/// <summary>The keys that open the players lists and profiles: viewing, or any player action.</summary>
	public static List<string> PlayerViewers() => new List<string> { PlayersView, Kick, Warn, Unwarn, Note, Gag, Ungag, Ban, Unban, History, Screenshot };

	/// <summary>
	/// The key to change one setting: admin.settings.&lt;setting key&gt; (e.g. admin.settings.sbox.noclip,
	/// admin.settings.canticheat.floods.spawns). Null when the name can't make a key (not a lowercase key, or "edit" or
	/// "presets", which are <see cref="SettingsEdit"/> and <see cref="SettingsPresets"/>). Register one per setting,
	/// alongside <see cref="All"/>.
	/// </summary>
	public static string Setting( string convar )
	{
		if ( convar is null || convar == "edit" || convar == "presets" ) return null;
		var key = SettingPrefix + convar;
		return SuperuserKey.IsValid( key ) ? key : null;
	}

	/// <summary>The keys for these settings (one per name that makes a key), for registering them with the resolver.</summary>
	public static List<string> Settings( List<string> convars )
	{
		var keys = new List<string>();
		foreach ( var convar in convars )
		{
			var key = Setting( convar );
			if ( key is not null && !keys.Contains( key ) ) keys.Add( key );
		}

		return keys;
	}
}

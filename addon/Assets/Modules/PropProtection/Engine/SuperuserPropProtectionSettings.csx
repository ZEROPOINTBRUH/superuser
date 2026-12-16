/// <summary>
/// The module's settings: declared in its Start, cached here whenever one changes (the host reads them every frame).
/// The block-lists are read per player, since a rank can have its own, and parsed once per distinct value.
/// </summary>
public sealed class SuperuserPropProtectionSettings
{
	public const string Physgun = "propprotection.physgun";
	public const string Toolgun = "propprotection.toolgun";
	public const string Carry = "propprotection.carry";
	public const string Damage = "propprotection.damage";
	public const string CleanupMinutes = "propprotection.cleanup_minutes";
	public const string AfterLeaveKey = "propprotection.after_leave";
	public const string PropKill = "propprotection.prop_kill";
	public const string PropKillSeconds = "propprotection.prop_kill_seconds";
	public const string Ghosting = "propprotection.ghosting";
	public const string BuddiesKey = "propprotection.buddies_on";
	public const string BlockedModels = "propprotection.blocked_models";
	public const string BlockedEntities = "propprotection.blocked_entities";
	public const string BlockedTools = "propprotection.blocked_tools";

	public const string PropKillOff = "off";
	public const string PropKillNoDamage = "no_damage";
	public const string PropKillPassThrough = "pass_through";

	public const string AfterLeaveRemove = "remove";
	public const string AfterLeaveUnlock = "unlock";

	const int MaximumParsed = 64;

	Dictionary<string, List<string>> _parsed = new Dictionary<string, List<string>>();

	public bool GuardPhysgun { get; private set; } = true;
	public bool GuardToolgun { get; private set; } = true;
	public bool GuardCarry { get; private set; } = true;
	public bool GuardDamage { get; private set; } = true;
	public long CleanupSeconds { get; private set; } = 600;
	public string AfterLeave { get; private set; } = AfterLeaveRemove;
	public string PropKillMode { get; private set; } = PropKillNoDamage;
	public float PropKillWindow { get; private set; } = 5f;
	public bool GhostSpawns { get; private set; } = true;
	/// <summary>Buddies may touch each other's props; off, the lists are kept but give nobody access and can't grow.</summary>
	public bool BuddiesOn { get; private set; } = true;

	/// <summary>all, physgun, tool or use. all shares every action; otherwise buddies only get that one.</summary>
	public string BuddyShare { get; private set; } = "all";

	/// <summary>Reads every setting again (at start, and when staff change one).</summary>
	public void Read()
	{
		GuardPhysgun = Superuser.SettingBool( Physgun );
		GuardToolgun = Superuser.SettingBool( Toolgun );
		GuardCarry = Superuser.SettingBool( Carry );
		GuardDamage = Superuser.SettingBool( Damage );
		CleanupSeconds = (long)Superuser.SettingNumber( CleanupMinutes ) * 60;
		AfterLeave = Superuser.SettingValue( AfterLeaveKey );
		PropKillMode = Superuser.SettingValue( PropKill );
		PropKillWindow = (float)Superuser.SettingNumber( PropKillSeconds );
		GhostSpawns = Superuser.SettingBool( Ghosting );
		BuddiesOn = Superuser.SettingBool( BuddiesKey );
		BuddyShare = Superuser.SettingValue( "propprotection.buddy_share" );
		if ( BuddyShare != "physgun" && BuddyShare != "tool" && BuddyShare != "use" ) BuddyShare = "all";
	}

	/// <summary>A block-list as it applies to this player's rank.</summary>
	public List<string> Blocked( string key, Connection player )
	{
		var text = Superuser.SettingFor( key, player ) ?? "";
		if ( _parsed.ContainsKey( text ) ) return _parsed[text];
		if ( _parsed.Count >= MaximumParsed ) _parsed.Clear();
		var entries = SuperuserPropProtectionBlocklist.Parse( text );
		_parsed[text] = entries;
		return entries;
	}

	/// <summary>Declares the settings and the built-in presets (in the module's Start).</summary>
	public static void Declare()
	{
		Superuser.Setting( "propprotection.buddy_share", "choice", "all", 0, 0, "all,physgun,tool,use", "Protection", "settings", "Buddy share",
			"all: a buddy may physgun, tool and use. Otherwise they only get that one action.", false );
		Superuser.Setting( BuddiesKey, "bool", "true", 0, 0, "", "Protection", "", "Buddies",
			"Players may let buddies touch their props (/buddy). Off: buddies get no access and nobody can add one; the lists are kept for when it is on again.", false );
		Superuser.Setting( Physgun, "bool", "true", 0, 0, "", "Protection", "", "Physgun", "Only the owner, their buddies and higher ranks may move a prop with the physgun.", false );
		Superuser.Setting( Toolgun, "bool", "true", 0, 0, "", "Protection", "", "Toolgun and inspector",
			"Only the owner, their buddies and higher ranks may use tools (the remover too) or the inspector on a prop. Enable Sandbox's Prop Protection setting to enforce owner-only tool and inspector checks on the host.", false );
		Superuser.Setting( Carry, "bool", "true", 0, 0, "", "Protection", "", "Pick up", "Only the owner, their buddies and higher ranks may pick a prop up by hand.", false );
		Superuser.Setting( Damage, "bool", "true", 0, 0, "", "Protection", "", "Damage",
			"Nobody else can damage, break, ignite or explode a prop; the owner, buddies and higher ranks damage it as usual when they aim at it, and a fire lit "
			+ "from the inspector burns it down. Saves keep real health.", false );
		Superuser.Setting( CleanupMinutes, "integer", "10", 0, 1440, "", "Players who leave", "", "Grace period (minutes)",
			"Props of a player who left stay protected this long and are theirs again if they come back in time. 0 keeps them protected.", false );
		Superuser.Setting( AfterLeaveKey, "choice", AfterLeaveRemove, 0, 0, AfterLeaveRemove + "," + AfterLeaveUnlock, "Players who leave", "", "After the grace period",
			"remove: their props are removed. unlock: their props stay and anyone may use them.", false );
		Superuser.Setting( PropKill, "choice", PropKillNoDamage, 0, 0, PropKillOff + "," + PropKillNoDamage + "," + PropKillPassThrough, "Prop kills", "", "Prop kills",
			"no_damage: props a player holds or threw recently can't hurt players. pass_through: they also pass through players. off: Sandbox decides.", false );
		Superuser.Setting( PropKillSeconds, "number", "5", 0, 60, "", "Prop kills", "", "Seconds after letting go",
			"How long a dropped or thrown prop still counts as held.", true );
		Superuser.Setting( Ghosting, "bool", "true", 0, 0, "", "Spawning", "", "Ghost props spawned inside players",
			"A prop spawned inside a player passes through players until nobody is inside it.", false );
		Superuser.Setting( BlockedModels, "list", "", 0, 0, "", "Block-lists", "", "Blocked models",
			"Models nobody of this rank may spawn: a path (models/props/oildrum.vmdl), a file name in any folder (oildrum.vmdl), a folder (models/props/*) or a cloud ident (facepunch.oildrum).", false );
		Superuser.Setting( BlockedEntities, "list", "", 0, 0, "", "Block-lists", "", "Blocked entities",
			"Entities nobody of this rank may spawn or paste, matched like models (entities/sents/dynamite.sent, dynamite.sent); a pasted entity is matched by its prefab, "
			+ "or the .sent of the same name.", false );
		Superuser.Setting( BlockedTools, "list", "", 0, 0, "", "Block-lists", "", "Blocked tools",
			"Tools nobody of this rank may use (remover, balloon, weld, ...). duplicator blocks pasting; copying can't be blocked.", false );
		Presets();
	}

	// lenient: owners keep what they move and tool, nothing else; standard: the defaults; strict: everything, short grace
	static void Presets()
	{
		Preset( "lenient", "true", "true", "false", "false", "30", AfterLeaveUnlock, PropKillOff );
		Preset( "standard", "true", "true", "true", "true", "10", AfterLeaveRemove, PropKillNoDamage );
		Preset( "strict", "true", "true", "true", "true", "5", AfterLeaveRemove, PropKillPassThrough );
	}

	static void Preset( string name, string physgun, string toolgun, string carry, string damage, string minutes, string afterLeave, string propKill )
	{
		Superuser.SettingPreset( name, Physgun, physgun );
		Superuser.SettingPreset( name, Toolgun, toolgun );
		Superuser.SettingPreset( name, Carry, carry );
		Superuser.SettingPreset( name, Damage, damage );
		Superuser.SettingPreset( name, CleanupMinutes, minutes );
		Superuser.SettingPreset( name, AfterLeaveKey, afterLeave );
		Superuser.SettingPreset( name, PropKill, propKill );
	}
}

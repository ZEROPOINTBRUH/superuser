/// <summary>What a moderation record is. Ban and VoiceGag are restrictions that stay active until they expire or are lifted.</summary>
public enum SuperuserModerationKind
{
	/// <summary>Can't join.</summary>
	Ban,
	/// <summary>Can't use voice chat, and public chat from them is dropped.</summary>
	VoiceGag,
	/// <summary>A warning shown to the player and kept in their history.</summary>
	Warn,
	/// <summary>A staff note, never shown to the player.</summary>
	Note,
	/// <summary>Removed from the server once.</summary>
	Kick,
}

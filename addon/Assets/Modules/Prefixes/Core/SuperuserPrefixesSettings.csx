/// <summary>Where prefixes show, as the host's settings say: the body tag, its distance and avatar, the scoreboard, and nameplates. Plain data.</summary>
public sealed class SuperuserPrefixesSettings
{
	public const long LeastDistance = 50;
	public const long MostDistance = 2000;
	public const long DefaultDistance = 300;

	/// <summary>The role and name on other players' chests, up close.</summary>
	public bool BodyTag { get; set; } = true;

	/// <summary>Shows the player's Steam avatar to the left of their name on the body tag.</summary>
	public bool BodyTagAvatar { get; set; } = true;

	/// <summary>Shows the rank (OWNER, PLAYER) in small letters above the name on the body tag.</summary>
	public bool BodyTagRole { get; set; } = true;

	/// <summary>Marks, to the right of a player's name on the body tag, the players this player made their buddies (Prop Protection).</summary>
	public bool BodyTagBuddy { get; set; } = true;

	/// <summary>Shows the prefix before the name on the body tag; off, the name shows plain.</summary>
	public bool BodyTagPrefix { get; set; } = true;

	/// <summary>How near (world units) a player must be for their body tag to show.</summary>
	public long Distance { get; set; } = DefaultDistance;

	public bool Scoreboard { get; set; } = true;
	public bool Nameplates { get; set; } = true;

	/// <summary>Hides Sandbox's default overhead nameplates above players' heads.</summary>
	public bool HideNameplates { get; set; } = true;
}

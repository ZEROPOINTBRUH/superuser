/// <summary>The shape a command argument's text must have.</summary>
public enum SuperuserArgumentKind
{
	/// <summary>Any token; the last argument may take the rest of the line.</summary>
	Text,
	/// <summary>A whole number.</summary>
	Integer,
	/// <summary>A decimal number such as 2.5.</summary>
	Number,
	/// <summary>true or false.</summary>
	Boolean,
	/// <summary>One of the argument's declared choices.</summary>
	Choice,
	/// <summary>A length of time (30m, 2h, 7d) or perm.</summary>
	Duration,
	/// <summary>A Steam ID or an exact online player name.</summary>
	Player,
}

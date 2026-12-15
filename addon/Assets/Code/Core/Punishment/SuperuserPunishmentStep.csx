/// <summary>One punishment: a ban or gag for a length, a warning worth some points, or a kick.</summary>
public sealed class SuperuserPunishmentStep
{
	public SuperuserModerationKind Kind { get; private set; }

	/// <summary>The length of a ban or gag; null for warnings and kicks.</summary>
	public SuperuserDuration Duration { get; private set; }

	/// <summary>A warning's points; 0 otherwise.</summary>
	public int Points { get; private set; }

	SuperuserPunishmentStep( SuperuserModerationKind kind, SuperuserDuration duration, int points )
	{
		Kind = kind;
		Duration = duration;
		Points = points;
	}

	public static SuperuserPunishmentStep Restrict( SuperuserModerationKind kind, SuperuserDuration duration )
	{
		if ( !SuperuserModerationRecord.IsRestrictionKind( kind ) || duration is null ) throw new Exception( "A ban or gag needs a length." );
		return new SuperuserPunishmentStep( kind, duration, 0 );
	}

	public static SuperuserPunishmentStep Warn( int points )
	{
		if ( points < 1 || points > SuperuserModerationRecord.MaximumPoints ) throw new Exception( $"A warning is worth 1-{SuperuserModerationRecord.MaximumPoints} points." );
		return new SuperuserPunishmentStep( SuperuserModerationKind.Warn, null, points );
	}

	public static SuperuserPunishmentStep Kick() => new SuperuserPunishmentStep( SuperuserModerationKind.Kick, null, 0 );

	/// <summary>For people: "ban for 7d", "permanent ban", "warning (2 points)", "kick".</summary>
	public string Text()
	{
		if ( Kind == SuperuserModerationKind.Warn ) return Points == 1 ? "warning (1 point)" : $"warning ({Points} points)";
		if ( Kind == SuperuserModerationKind.Kick ) return "kick";
		var noun = Noun( Kind );
		return Duration.IsPermanent ? "permanent " + noun : noun + " for " + Duration.Text();
	}

	/// <summary>"ban" or "gag".</summary>
	public static string Noun( SuperuserModerationKind kind )
	{
		if ( kind == SuperuserModerationKind.Ban ) return "ban";
		return "gag";
	}
}

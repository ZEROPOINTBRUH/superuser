/// <summary>A warning-points threshold and the punishment it triggers when a player's active points reach it.</summary>
public sealed class SuperuserEscalationStep
{
	public int Threshold { get; private set; }
	public SuperuserPunishmentStep Punishment { get; private set; }

	public SuperuserEscalationStep( int threshold, SuperuserPunishmentStep punishment )
	{
		if ( threshold < 1 || threshold > SuperuserWarningPolicy.MaximumThreshold ) throw new Exception( $"A threshold is 1-{SuperuserWarningPolicy.MaximumThreshold} points." );
		if ( punishment is null || punishment.Kind == SuperuserModerationKind.Warn ) throw new Exception( "An escalation step bans, gags or kicks." );
		Threshold = threshold;
		Punishment = punishment;
	}
}

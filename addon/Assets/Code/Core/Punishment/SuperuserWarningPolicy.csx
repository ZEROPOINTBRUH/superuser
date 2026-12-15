/// <summary>
/// Warning points: each warning adds its points, points expire after <see cref="ExpireAfterDays"/>, and reaching a
/// step's threshold triggers its punishment (only when crossed, so it isn't repeated while points stay high).
/// </summary>
public sealed class SuperuserWarningPolicy
{
	public const int MaximumSteps = 10;
	public const int MaximumThreshold = 1000;
	public const int MaximumExpireDays = 3650;

	public int ExpireAfterDays { get; private set; }

	List<SuperuserEscalationStep> _steps = new List<SuperuserEscalationStep>();

	public SuperuserWarningPolicy( int expireAfterDays )
	{
		if ( expireAfterDays < 1 || expireAfterDays > MaximumExpireDays ) throw new Exception( $"Warning points expire after 1-{MaximumExpireDays} days." );
		ExpireAfterDays = expireAfterDays;
	}

	/// <summary>Adds an escalation step; thresholds must be unique.</summary>
	public SuperuserWarningPolicy At( SuperuserEscalationStep step )
	{
		if ( step is null || _steps.Count >= MaximumSteps ) throw new Exception( $"At most {MaximumSteps} escalation steps." );
		if ( _steps.Any( existing => existing.Threshold == step.Threshold ) ) throw new Exception( $"Two escalation steps at {step.Threshold} points." );
		_steps.Add( step );
		_steps.Sort( ( a, b ) => a.Threshold - b.Threshold );
		return this;
	}

	/// <summary>The steps by threshold (a copy).</summary>
	public List<SuperuserEscalationStep> Steps() => _steps.ToList();

	/// <summary>The player's points from warnings that haven't expired at <c>now</c>.</summary>
	public int ActivePoints( SuperuserModerationLedger ledger, string target, long now )
		=> ledger.WarningPoints( target, now - ExpireAfterDays * SuperuserDuration.Day );

	/// <summary>The highest step whose threshold lies in (before, after]: the one a new warning just reached; null for none.</summary>
	public SuperuserEscalationStep Crossed( int before, int after )
	{
		SuperuserEscalationStep reached = null;
		foreach ( var step in _steps )
			if ( step.Threshold > before && step.Threshold <= after ) reached = step;
		return reached;
	}
}

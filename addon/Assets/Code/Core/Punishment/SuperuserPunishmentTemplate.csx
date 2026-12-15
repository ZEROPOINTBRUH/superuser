/// <summary>
/// A reason with its escalation ladder: the Nth offence (from this template, not lifted, within the forget window)
/// gets the Nth step, and every offence past the ladder gets its last step.
/// </summary>
public sealed class SuperuserPunishmentTemplate
{
	public const int MaximumSteps = 10;
	public const int MaximumForgetDays = 3650;

	public string Id { get; private set; }

	/// <summary>The reason recorded on the punishment and shown to the player.</summary>
	public string Reason { get; private set; }

	/// <summary>Offences older than this many days no longer count; 0 keeps them forever.</summary>
	public int ForgetAfterDays { get; private set; }

	List<SuperuserPunishmentStep> _steps = new List<SuperuserPunishmentStep>();

	public SuperuserPunishmentTemplate( string id, string reason, int forgetAfterDays )
	{
		if ( !SuperuserKey.IsValid( id ) ) throw new Exception( $"Template id '{id}' must be a lowercase key." );
		if ( !SuperuserModerationRecord.IsReason( reason ) ) throw new Exception( $"Template '{id}' needs a reason of 1-{SuperuserModerationRecord.MaximumReasonLength} printable characters." );
		if ( forgetAfterDays < 0 || forgetAfterDays > MaximumForgetDays ) throw new Exception( $"Template '{id}': forget after 0-{MaximumForgetDays} days." );
		Id = id;
		Reason = reason;
		ForgetAfterDays = forgetAfterDays;
	}

	/// <summary>Adds the next rung of the ladder.</summary>
	public SuperuserPunishmentTemplate Then( SuperuserPunishmentStep step )
	{
		if ( step is null ) throw new Exception( $"Template '{Id}': a step is missing." );
		if ( _steps.Count >= MaximumSteps ) throw new Exception( $"Template '{Id}' has more than {MaximumSteps} steps." );
		_steps.Add( step );
		return this;
	}

	public int StepCount => _steps.Count;

	/// <summary>The step for the Nth offence (1-based); past the ladder, its last step.</summary>
	public SuperuserPunishmentStep StepFor( int offence )
	{
		if ( _steps.Count == 0 ) throw new Exception( $"Template '{Id}' has no steps." );
		return _steps[Math.Clamp( offence, 1, _steps.Count ) - 1];
	}

	/// <summary>The ladder (a copy).</summary>
	public List<SuperuserPunishmentStep> Steps() => _steps.ToList();
}

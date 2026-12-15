/// <summary>Where a player's report stands.</summary>
public enum SuperuserReportState
{
	/// <summary>Waiting for staff.</summary>
	Open,
	/// <summary>Staff acted on it.</summary>
	Handled,
	/// <summary>Staff decided nothing was needed.</summary>
	Dismissed,
}

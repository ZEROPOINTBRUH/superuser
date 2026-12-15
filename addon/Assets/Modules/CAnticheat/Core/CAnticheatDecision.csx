/// <summary>What happens about one flag (<see cref="CAnticheatActions.Decide"/>): the action, why, and whether it is a dry run.</summary>
public sealed class CAnticheatDecision
{
	public CAnticheatDecision( string action, string why, bool dryRun )
	{
		Action = action;
		Why = why;
		DryRun = dryRun;
	}

	public string Action { get; private set; }
	public string Why { get; private set; }
	public bool DryRun { get; private set; }

	/// <summary>Whether something is done to the player now: not a dry run, and more than a log entry.</summary>
	public bool Enforced => !DryRun && CAnticheatActions.Rank( Action ) >= 1;

	/// <summary>"kicked", "would kick (dry run)", "logged".</summary>
	public string Outcome()
	{
		var done = Action == CAnticheatActions.Ban ? "banned" : Action == CAnticheatActions.Kick ? "kicked" : Action == CAnticheatActions.Block ? "blocked" : "logged";
		if ( !DryRun || Action == CAnticheatActions.Log ) return done;
		return "would " + Action + " (dry run)";
	}
}
